
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using StarBridger.Contracts.Enums;
using StarBridger.Contracts.Telemetry.Game;
using StarBridger.Core.Managers;
using StarBridger.Core.Services;
using StarBridger.Host;
using StarBridger.Host.Utils;
using StarBridger.IPC.Services;
using StarBridger.Telemetry;
using StarBridger.Telemetry.Versionning;

internal class Program
{
  private static async Task Main(string[] args)
  {
    LogUtils.ConfigureLogging();

    try
    {
      HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

      builder.Services.AddSerilog();

      ConfigureServices(builder.Services);

      using IHost host = builder.Build();

      RegisterShellCommands(host);

      Microsoft.Extensions.Logging.ILogger logger = host.Services
          .GetRequiredService<ILoggerFactory>()
          .CreateLogger("StarBridger.Host");

      logger.LogInformation("StarBridger starting");

      ConfigureIpcConnections(host);

      await host.RunAsync();
    }
    catch (Exception ex)
    {
      Log.Fatal(ex, "StarBridger terminated unexpectedly");
    }
    finally
    {
      Log.CloseAndFlush();
    }
  }

  private static void RegisterShellCommands(IHost host)
  {
    IHostApplicationLifetime lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
    StarBridgerShell shell = host.Services.GetRequiredService<StarBridgerShell>();
    ConfigurationManager configurationManager = host.Services.GetRequiredService<ConfigurationManager>();
    ShellReceiver.SetupShell(lifetime, shell, configurationManager);
  }

  private static void ConfigureServices(IServiceCollection services)
  {
    services.AddSingletonHostedService<StarBridgerShell>();
    services.AddSingletonHostedService<MainIpcBusService>();
    services.AddSingletonHostedService<ShellIpcService>();
    services.AddSingletonHostedService<StarCitizenTelemetryService>();
    services.AddSingletonHostedService<ConfigurationManager>();
  }

  private static void ConfigureIpcConnections(IHost host)
  {
    MainIpcBusService ipc = host.Services.GetRequiredService<MainIpcBusService>();
    StarCitizenTelemetryService telemetry = host.Services.GetRequiredService<StarCitizenTelemetryService>();
    ipc.AddEventListener(telemetry.Connection, Intents.GameConnection, ContractDowngrader.Downgrade);
    ipc.AddEventListener(telemetry.Vehicle, Intents.Vehicle, ContractDowngrader.Downgrade);
    ipc.AddEventListener(telemetry.Actor, Intents.Actor, ContractDowngrader.Downgrade);
    ipc.AddEventListener(telemetry.Weapons, Intents.Weapons, ContractDowngrader.Downgrade);
    ipc.AddEventListener(telemetry.FrameHeader, Intents.FrameHeader, minimumVersion: Constants.Version2);
    ipc.AddEventListener(telemetry.ForceFeedback, Intents.ForceFeedback, minimumVersion: Constants.Version2);
    ipc.AddEventListener(telemetry.Turret, Intents.Turret, minimumVersion: Constants.Version2);
    ipc.AddEventListener(telemetry.GameEvents, Intents.GameEvents, minimumVersion: Constants.Version2);
    ipc.AddEventListener(telemetry.Game, Intents.Game, minimumVersion: Constants.Version2);
  }
}
