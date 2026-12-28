using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using Sc.Game.Telemetry.V2;
using StarBridger.Contracts.Core.Shell.Definitions;
using StarBridger.Contracts.Enums;
using StarBridger.Contracts.Telemetry;
using StarBridger.Contracts.Telemetry.Game.v2;
using StarBridger.Core.Managers;
using StarBridger.Core.Services;
using StarBridger.Core.Utils;
using StarBridger.Telemetry.Utils;
using System;
using System.Threading;
using System.Threading.Tasks;
using Proto = Sc.Game.Telemetry.V2;

namespace StarBridger.Telemetry;

public sealed class StarCitizenTelemetryService : BackgroundService
{
  private const string GRPC_ADDRESS = "http://127.0.0.1:2942";
  private const int RETRY_DELAY_MS = 3000;

  private readonly ILogger<StarCitizenTelemetryService> _logger;
  private readonly StarBridgerShell _shell;
  private readonly ConfigurationManager _configManager;
  private readonly Lock _extractLock = new();
  private VehicleFrame? _lastVehicleFrame;
  private ActorFrame? _lastActorFrame;
  private WeaponsFrame? _lastWeaponsFrame;
  private DateTimeOffset? _lastTelemetryAtUtc;

  private readonly Lock _reconnectLock = new();
  private CancellationTokenSource? _activeAttempt;

  private DateTimeOffset? _lastConnectedAtUtc;
  private DateTimeOffset _lastConnectionPublishAtUtc;

  public StateStore<VehicleTelemetry> Vehicle { get; }
  public StateStore<ActorTelemetry> Actor { get; }
  public StateStore<WeaponsTelemetry> Weapons { get; }
  public StateStore<StarCitizenConnectionInfo> Connection { get; }
  public StateStore<GameTelemetry> Game { get; }
  public StateStore<TurretTelemetry> Turret { get; }
  public StateStore<ForceFeedbackTelemetry> ForceFeedback { get; }
  public StateStore<FrameHeaderTelemetry> FrameHeader { get; }
  public EventManager<GameEventTelemetry> GameEvents { get; }

  public StarCitizenTelemetryService(ILogger<StarCitizenTelemetryService> logger, StarBridgerShell shell, ConfigurationManager configManager)
  {
    _logger = logger;
    _shell = shell;
    _configManager = configManager;
    Vehicle = new StateStore<VehicleTelemetry>(new VehicleTelemetry(), logger);
    Actor = new StateStore<ActorTelemetry>(new ActorTelemetry(), logger);
    Weapons = new StateStore<WeaponsTelemetry>(new WeaponsTelemetry(), logger);
    Game = new StateStore<GameTelemetry>(new GameTelemetry(), logger);
    Turret = new StateStore<TurretTelemetry>(new TurretTelemetry(), logger);
    ForceFeedback = new StateStore<ForceFeedbackTelemetry>(new ForceFeedbackTelemetry(), logger);
    FrameHeader = new StateStore<FrameHeaderTelemetry>(new FrameHeaderTelemetry(), logger);
    GameEvents = new GameEventManager(logger);
    Connection = new StateStore<StarCitizenConnectionInfo>(
      new StarCitizenConnectionInfo
      {
        Status = StarCitizenConnectionStatus.Disconnected,
        Endpoint = GRPC_ADDRESS
      },
      logger);
    AddShellCommands();
  }

  #region Service Execution

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    while (!stoppingToken.IsCancellationRequested)
    {
      using CancellationTokenSource attempt = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

      lock (_reconnectLock)
      {
        _activeAttempt = attempt;
      }

      try
      {
        PublishConnectionStatus(StarCitizenConnectionStatus.Connecting);

        try
        {
          await StreamTelemetryAsync(attempt.Token);

          if (!attempt.IsCancellationRequested)
          {
            PublishConnectionStatus(StarCitizenConnectionStatus.Disconnected, "Telemetry stream ended.");
          }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
          // Normal host shutdown.
        }
        catch (RpcException) when (stoppingToken.IsCancellationRequested)
        {
          // Normal host shutdown.
        }
        catch (OperationCanceledException) when (attempt.IsCancellationRequested)
        {
          PublishConnectionStatus(StarCitizenConnectionStatus.Reconnecting);
        }
        catch (RpcException) when (attempt.IsCancellationRequested)
        {
          PublishConnectionStatus(StarCitizenConnectionStatus.Reconnecting);
        }
        catch (RpcException exception)
        {
          _logger.LogWarning("Star Citizen telemetry unavailable ({StatusCode}): {Detail}", exception.StatusCode, exception.Status.Detail);

          PublishConnectionStatus(StarCitizenConnectionStatus.Disconnected, exception.Status.Detail);
        }
        catch (Exception exception)
        {
          _logger.LogError(exception, "Star Citizen telemetry stream failed");

          PublishConnectionStatus(StarCitizenConnectionStatus.Disconnected, exception.Message);
        }
        finally
        {
          ClearTelemetry();
        }

        if (!attempt.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
          try
          {
            await Task.Delay(RETRY_DELAY_MS, attempt.Token);
          }
          catch (OperationCanceledException) when (attempt.IsCancellationRequested)
          {
            if (!stoppingToken.IsCancellationRequested)
            {
              PublishConnectionStatus(StarCitizenConnectionStatus.Reconnecting);
            }
          }
        }
      }
      finally
      {
        lock (_reconnectLock)
        {
          if (ReferenceEquals(_activeAttempt, attempt))
          {
            _activeAttempt = null;
          }
        }
      }
    }

    PublishConnectionStatus(StarCitizenConnectionStatus.Disconnected);
  }

  public override async Task StopAsync(CancellationToken cancellationToken)
  {
    await base.StopAsync(cancellationToken);
    await Task.WhenAll(
      Vehicle.StopAsync(),
      Actor.StopAsync(),
      Weapons.StopAsync(),
      Game.StopAsync(),
      Turret.StopAsync(),
      ForceFeedback.StopAsync(),
      FrameHeader.StopAsync(),
      GameEvents.StopAsync(),
      Connection.StopAsync());
  }

  #endregion

  #region Telemetry Streaming
  private async Task StreamTelemetryAsync(CancellationToken cancellationToken)
  {
    using GrpcChannel channel = GrpcChannel.ForAddress(GRPC_ADDRESS);

    Proto.GameTelemetryService.GameTelemetryServiceClient client = new(channel);

    string? passphrase = _configManager.CurrentConfiguration.AuthenticationKey;

    Metadata headers = new()
    {
      { "authorization", $"Bearer {passphrase ?? string.Empty}" }
    };

    using AsyncServerStreamingCall<Proto.TelemetryStreamResponse> call = client.TelemetryStream(
      new Proto.TelemetryStreamRequest(),
      headers: headers,
      cancellationToken: cancellationToken);

    bool connected = false;
    ulong? lastSequence = null;
    Proto.GameFrame? previousGame = null;
    Proto.TurretFrame? previousTurret = null;
    Proto.ForceFeedbackFrame? previousForceFeedback = null;
    Proto.ActorFrame? previousActor = null;
    Proto.VehicleFrame? previousVehicle = null;
    Proto.WeaponsFrame? previousWeapons = null;

    while (await call.ResponseStream.MoveNext(cancellationToken))
    {
      Proto.TelemetryStreamResponse frame = call.ResponseStream.Current;

      DateTimeOffset now = DateTimeOffset.UtcNow;
      bool firstFrame = !connected;
      if (firstFrame)
      {
        connected = true;
        _lastConnectedAtUtc = now;
        _logger.LogInformation("Star Citizen telemetry connected");
      }

      // Duplicate sequence numbers must not replay transient events.
      bool duplicate = frame.Header is { } header && lastSequence == header.Sequence;

      if (!duplicate)
      {
        Proto.ActorFrame? actor = ActorContractCache.Merge(previousActor, frame.Actor);
        Proto.VehicleFrame? vehicle = frame.Vehicle;
        Proto.WeaponsFrame? weapons = frame.Weapons;

        lock (_extractLock)
        {
          _lastVehicleFrame = vehicle?.Clone();
          _lastActorFrame = actor?.Clone();
          _lastWeaponsFrame = weapons?.Clone();
          _lastTelemetryAtUtc = now;
        }

        if (firstFrame || TelemetryComparer.HasVehicleChanged(previousVehicle, vehicle))
          Vehicle.Publish(vehicle?.State is { } state ? StarCitizenTelemetryMapper.MapVehicle(state) : new VehicleTelemetry());

        if (firstFrame || TelemetryComparer.HasChanged(previousActor, actor))
          Actor.Publish(actor is not null ? StarCitizenTelemetryMapper.MapActor(actor) : new ActorTelemetry());

        if (firstFrame || TelemetryComparer.HasChanged(previousWeapons, weapons))
          Weapons.Publish(weapons is not null ? StarCitizenTelemetryMapper.MapWeapons(weapons) : new WeaponsTelemetry());

        if (firstFrame || TelemetryComparer.HasChanged(previousGame, frame.Game))
          Game.Publish(StarCitizenTelemetryMapper.MapGame(frame.Game));

        if (firstFrame || TelemetryComparer.HasChanged(previousTurret, frame.Turret))
          Turret.Publish(StarCitizenTelemetryMapper.MapTurret(frame.Turret));

        if (firstFrame || TelemetryComparer.HasChanged(previousForceFeedback, frame.ForceFeedback))
          ForceFeedback.Publish(StarCitizenTelemetryMapper.MapForceFeedback(frame.ForceFeedback));

        if (frame.Header is { } currentHeader)
        {
          lastSequence = currentHeader.Sequence;
          FrameHeader.Publish(StarCitizenTelemetryMapper.MapHeader(currentHeader));
        }
        else
        {
          lastSequence = null;
        }

        if (frame.Events is { } events)
          foreach (GameEvent? gameEvent in events.Events)
            GameEvents.Publish(StarCitizenTelemetryMapper.MapEvent(gameEvent));

        previousVehicle = vehicle?.Clone();
        previousActor = actor;
        previousWeapons = weapons?.Clone();
        previousGame = frame.Game?.Clone();
        previousTurret = frame.Turret?.Clone();
        previousForceFeedback = frame.ForceFeedback?.Clone();
      }

      if (firstFrame || now - _lastConnectionPublishAtUtc >= TimeSpan.FromSeconds(5))
      {
        _lastConnectionPublishAtUtc = now;
        PublishConnectionStatus(StarCitizenConnectionStatus.Connected);
      }
    }
  }

  private void ClearTelemetry()
  {
    lock (_extractLock)
    {
      _lastVehicleFrame = null;
      _lastActorFrame = null;
      _lastWeaponsFrame = null;
    }

    // Clear session data, but retain last-frame timestamp for connection diagnostics.
    if (Vehicle.State.IsPresent)
      Vehicle.Publish(new VehicleTelemetry());
    if (Actor.State.IsPresent)
      Actor.Publish(new ActorTelemetry());
    if (Weapons.State.IsPresent)
      Weapons.Publish(new WeaponsTelemetry());
    if (Game.State != new GameTelemetry())
      Game.Publish(new GameTelemetry());
    if (Turret.State.IsPresent)
      Turret.Publish(new TurretTelemetry());
    if (ForceFeedback.State.IsPresent)
      ForceFeedback.Publish(new ForceFeedbackTelemetry());
    if (FrameHeader.State != new FrameHeaderTelemetry())
      FrameHeader.Publish(new FrameHeaderTelemetry());
  }

  private sealed class GameEventManager(ILogger logger) : EventManager<GameEventTelemetry>(logger)
  {
  }

  private void PublishConnectionStatus(StarCitizenConnectionStatus status, string? error = null)
  {
    DateTimeOffset? lastFrame;

    lock (_extractLock)
    {
      lastFrame = _lastTelemetryAtUtc;
    }

    Connection.Publish(new StarCitizenConnectionInfo
    {
      Status = status,
      Endpoint = GRPC_ADDRESS,
      LastConnectedAtUtc = _lastConnectedAtUtc,
      LastFrameAtUtc = lastFrame,
      LastError = error
    });
  }

  #endregion

  #region Telemetry Extract
  private string? CreateExtractJson()
  {
    VehicleFrame? vehicle;
    ActorFrame? actor;
    WeaponsFrame? weapons;
    DateTimeOffset? lastReceived;

    lock (_extractLock)
    {
      vehicle = _lastVehicleFrame;
      actor = _lastActorFrame;
      weapons = _lastWeaponsFrame;
      lastReceived = _lastTelemetryAtUtc;
    }

    if (vehicle is null && actor is null && weapons is null)
    {
      return null;
    }

    return IOUtils.WriteExtract(vehicle, actor, weapons, lastReceived);
  }

  private void AddShellCommands()
  {
    CommandDefinition extractCommand = new()
    {
      Name = "extract",
      Service = "telemetry", // won't use nameof because hell of a name it is
      Description = "Extract the latest telemetry data to a JSON file",
    };

    _shell.RegisterCommand(extractCommand, (command, output, data, cancellationToken) =>
    {
      bool raw = command.Arguments.HasRawFlag();
      cancellationToken.ThrowIfCancellationRequested();
      string? filePath = CreateExtractJson();
      if (filePath is null)
      {
        if (raw)
          data?.Invoke(null);
        else
          output?.Invoke("No telemetry data available to extract.");
        throw new InvalidOperationException("No telemetry data available to extract.");
      }

      if (raw)
        data?.Invoke(filePath);
      else
        output?.Invoke($"Writing telemetry extract to : {filePath}");
      return Task.CompletedTask;
    });

    CommandDefinition reconnectCommand = new()
    {
      Service = "telemetry",
      Name = "reconnect",
      Description = "Reconnects the Star Citizen telemetry stream."
    };

    _shell.RegisterCommand(reconnectCommand, (_, output, _, cancellationToken) =>
      {
        cancellationToken.ThrowIfCancellationRequested();

        bool requested = RequestReconnect();

        output?.Invoke(requested ? "Star Citizen telemetry reconnection requested." : "No active attempt to restart, or reconnection already requested.");

        return Task.CompletedTask;
      });

    CommandDefinition statusCommand = new()
    {
      Service = "telemetry",
      Name = "status",
      Description = "Get the status of the Star Citizen telemetry connection."
    };

    _shell.RegisterCommand(statusCommand, (_, output, _, cancellationToken) =>
      {
        cancellationToken.ThrowIfCancellationRequested();

        StarCitizenConnectionInfo info = Connection.State;

        output?.Invoke($"Status: {info.Status}");
        output?.Invoke($"Endpoint: {info.Endpoint}");
        output?.Invoke($"Last Connected At: {info.LastConnectedAtUtc?.ToString("o") ?? "N/A"}");
        output?.Invoke($"Last Frame Received At: {info.LastFrameAtUtc?.ToString("o") ?? "N/A"}");
        output?.Invoke($"Last Error: {info.LastError ?? "N/A"}");

        return Task.CompletedTask;
      });

  }

  private bool RequestReconnect()
  {
    lock (_reconnectLock)
    {
      if (_activeAttempt is null ||
          _activeAttempt.IsCancellationRequested)
      {
        return false;
      }

      _activeAttempt.Cancel();

      return true;
    }
  }

  #endregion
}
