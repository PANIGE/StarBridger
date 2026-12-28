using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StarBridger.Contracts.Core.Shell;
using StarBridger.Contracts.Enums;
using StarBridger.Contracts.IPC;
using StarBridger.Contracts.IPC.MainBus;
using StarBridger.Contracts.Telemetry.Game;
using StarBridger.Core.Managers;
using StarBridger.Core.Services;
using StarBridger.IPC.Services;
using StarBridger.Telemetry.Versionning;
using System.IO.Pipes;
using V2 = StarBridger.Contracts.Telemetry.Game.v2;

namespace StarBridger.Tests;

public sealed class IpcVersioningTests
{
  [Fact]
  public async Task CachedAndLivePayloadsUseNegotiatedVersionAndNewIntentsAreGated()
  {
    using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
    CancellationToken token = timeout.Token;
    StarBridgerShell shell = new(NullLogger<StarBridgerShell>.Instance);
    MainIpcBusService bus = new(NullLogger<MainIpcBusService>.Instance, shell);
    StateStore<V2.VehicleTelemetry> store = new(new V2.VehicleTelemetry { Name = "initial" }, NullLogger.Instance);
    StateStore<V2.GameTelemetry> game = new(new V2.GameTelemetry { State = V2.GameState.InGame }, NullLogger.Instance);

    Assert.True(bus.AddEventListener(store, Intents.Vehicle, ContractDowngrader.Downgrade));
    Assert.True(bus.AddEventListener(game, Intents.Game, minimumVersion: Constants.Version2));
    try
    {
      while (!bus.States.ContainsKey(Intents.Vehicle) || !bus.States.ContainsKey(Intents.Game))
        await Task.Delay(10, token);

      await bus.StartAsync(token);

      using NamedPipeClientStream legacyPipe = new(".", PipeNames.Main, PipeDirection.In, PipeOptions.Asynchronous);
      using NamedPipeClientStream modernPipe = new(".", PipeNames.Main, PipeDirection.In, PipeOptions.Asynchronous);
      await legacyPipe.ConnectAsync(token);
      await modernPipe.ConnectAsync(token);
      using StreamReader legacy = new(legacyPipe);
      using StreamReader modern = new(modernPipe);
      Guid legacyId = await ReadIdentityAsync(legacy, token);
      Guid modernId = await ReadIdentityAsync(modern, token);

      await NegotiateAsync(shell, legacyId, Constants.Version1, token);
      await NegotiateAsync(shell, modernId, Constants.Version2, token);

      Packet v1 = await ReadAsync(legacy, token);
      Assert.Equal(Intents.Vehicle, v1.Type);
      Assert.Null(Assert.IsType<JObject>(v1.Payload)["quantum_travel"]);
      Assert.Equal(0f, Assert.IsType<JObject>(v1.Payload)["health"]!.Value<float>());

      Packet[] snapshots = [await ReadAsync(modern, token), await ReadAsync(modern, token)];
      Packet v2 = Assert.Single(snapshots, packet => packet.Type == Intents.Vehicle);
      Assert.Equal(JTokenType.Null, Assert.IsType<JObject>(v2.Payload)["health"]!.Type);
      Assert.Contains(snapshots, packet => packet.Type == Intents.Game);

      game.Publish(new V2.GameTelemetry { State = V2.GameState.Loading });
      store.Publish(new V2.VehicleTelemetry { Name = "live", IsPresent = true });
      Packet v1Live = await ReadAsync(legacy, token);
      Assert.Equal(Intents.Vehicle, v1Live.Type);
      Assert.Equal("live", Assert.IsType<JObject>(v1Live.Payload)["name"]!.Value<string>());
      Assert.Null(Assert.IsType<JObject>(v1Live.Payload)["is_present"]);

      Packet[] updates = [await ReadAsync(modern, token), await ReadAsync(modern, token)];
      Packet v2Live = Assert.Single(updates, packet => packet.Type == Intents.Vehicle);
      Assert.True(Assert.IsType<JObject>(v2Live.Payload)["is_present"]!.Value<bool>());
      Assert.Contains(updates, packet => packet.Type == Intents.Game);
    }
    finally
    {
      using CancellationTokenSource cleanup = new(TimeSpan.FromSeconds(5));
      await bus.StopAsync(cleanup.Token);
      await store.StopAsync();
      await game.StopAsync();
      await shell.StopAsync(cleanup.Token);
    }
  }

  private static async Task<Guid> ReadIdentityAsync(StreamReader reader, CancellationToken token)
  {
    Packet packet = await ReadAsync(reader, token);
    Assert.Equal(Intents.Identity, packet.Type);
    return Guid.Parse(packet.Payload!.ToString()!);
  }

  private static async Task<Packet> ReadAsync(StreamReader reader, CancellationToken token)
  {
    return JsonConvert.DeserializeObject<Packet>((await reader.ReadLineAsync(token))!)!;
  }

  private static async Task NegotiateAsync(StarBridgerShell shell, Guid id, Version version, CancellationToken token)
  {
    Assert.True(await shell.ExecuteCommand(new Command
    {
      CommandText = "ipc.version.set",
      Arguments = [new Argument("id", id.ToString()), new Argument("version", version.ToString())]
    }, null, null, token));

    Assert.True(await shell.ExecuteCommand(new Command
    {
      CommandText = "ipc.intents.set",
      Arguments = [new Argument("id", id.ToString()), new Argument("intents", ((ulong) Intents.All).ToString())]
    }, null, null, token));
  }
}
