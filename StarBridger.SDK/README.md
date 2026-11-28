# StarBridger.SDK

**A typed .NET client for Star Citizen telemetry, through StarBridger Host.**

[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/PANIGE/StarBridger/blob/main/LICENSE)

StarBridger.SDK lets .NET applications consume telemetry events, read the latest telemetry state, and issue commands to a running [StarBridger](https://github.com/PANIGE/StarBridger) Host. It handles the local IPC protocol so your application doesn't have to.

> **Project status:** Experimental. Star Citizen's telemetry interface and StarBridger's SDK are still evolving. This is an unofficial community project, not affiliated with Cloud Imperium Games or Roberts Space Industries.

## Requirements

- **.NET 11** or a compatible target framework (the SDK currently targets `net11.0`).
- **Windows** for the currently implemented local named-pipe transport.
- A **running StarBridger Host**. The SDK does not launch the Host or connect directly to Star Citizen.
- Star Citizen must provide telemetry for live game events to appear.

The desktop UI is optional: SDK consumers communicate with the Host, not with the UI.

## Quick start: receive telemetry

Start the **StarBridger Host** first, then run a .NET console application:

```csharp
using StarBridger.Contracts.Enums;
using StarBridger.SDK;
using StarBridger.SDK.Enums;

using CancellationTokenSource shutdown = new();

Console.CancelKeyPress += (_, eventArgs) =>
{
  eventArgs.Cancel = true;
  shutdown.Cancel();
};

await using StarBridgerClient client = new(new StarBridgerClientOptions
{
  Mode = ConnectionMode.Local,
  Intents = Intents.Vehicle | Intents.GameConnection
});

client.Context.VehicleUpdated += vehicle =>
{
  Console.WriteLine("Vehicle telemetry updated.");
  // Read the strongly typed properties on `vehicle` here.
};

client.Context.GameConnectionUpdated += connection =>
{
  Console.WriteLine("Game connection state updated.");
};

Console.WriteLine("Connecting to StarBridger Host. Press Ctrl+C to stop.");
await client.RunAsync(shutdown.Token);
```

**Important:** `RunAsync()` is the long-running receive loop. It does **not** return immediately after the connection is established. Await it for as long as you want to receive telemetry, and cancel it when shutting down. There is no need to create your own receive loop.

The SDK currently exposes the following last-known states and update events:

| State | Update event | Required intent |
| --- | --- | --- |
| `client.Context.Actor` | `ActorUpdated` | `Intents.Actor` |
| `client.Context.Vehicle` | `VehicleUpdated` | `Intents.Vehicle` |
| `client.Context.Weapons` | `WeaponsUpdated` | `Intents.Weapons` |
| `client.Context.GameConnection` | `GameConnectionUpdated` | `Intents.GameConnection` |

A state property may be `null` until the corresponding data arrives. Accessing a state whose intent is disabled raises `IntentException`.

### Intents

`StarBridgerClientOptions.Intents` defaults to `Intents.All`. To receive only selected telemetry families, combine `Intents` flags:

```csharp
Intents requested = Intents.Vehicle | Intents.Actor;
```

You can also change the selection on an existing client:

```csharp
await client.SetIntentsAsync(Intents.Vehicle, cancellationToken);
```

When connected, the SDK negotiates the new intent selection with the Host. It also negotiates its supported contract version when the MainBus session is established.

## Host commands (no telemetry connection required)

`StarBridgerClient.Shell` communicates through a separate command pipe. You can use it without calling `RunAsync()`:

```csharp
using StarBridger.SDK;

await using StarBridgerClient client = new();

var status = await client.Shell.GetHostStatusAsync();
Console.WriteLine($"Host PID: {status.ProcessID}");
Console.WriteLine($"Uptime: {status.UpTime}");
```

Available convenience methods:

| Method | Purpose |
| --- | --- |
| `GetHostStatusAsync()` | Retrieve Host process status. |
| `ReconnectTelemetryAsync()` | Ask the Host to reconnect to Star Citizen's telemetry stream. |
| `ExtractTelemetryFrameAsync()` | Ask the Host to write a telemetry snapshot and return the resulting file path. |
| `ShutdownHostAsync()` | Request a graceful Host shutdown. |
| `ExecuteAsync(Command)` | Execute a lower-level Host command and access its result or responses. |

These methods require a reachable Host. Convenience methods throw `ShellCommandException` when a command completes unsuccessfully.

### Raw commands and streamed responses

```csharp
using StarBridger.Contracts.Core.Shell;
using StarBridger.Contracts.IPC.Shell;
using StarBridger.SDK;
using StarBridger.SDK.Controllers.Shell;

await using StarBridgerClient client = new();

Command command = new()
{
  CommandText = "telemetry.status"
};

ShellCommandExecution execution = client.Shell.ExecuteAsync(command);

await foreach (ShellResponse response in execution.Result.Responses)
{
  Console.WriteLine(response.GetType().Name);
}

ShellCommandResult result = await execution.Completion;
Console.WriteLine($"Success: {result.Success}");
Console.WriteLine($"Error: {result.Error}");
```

`ShellCommandExecution` is also awaitable directly (`ShellCommandResult result = await client.Shell.ExecuteAsync(command);`). `ShellCommandResult.GetData<T>()` extracts accumulated data responses; `FlushDataResult()` clears them when they are no longer needed.

**Streaming note:** response delivery uses an **unbounded channel**. For a command that may run for a long time or generate many responses, consume `Result.Responses` promptly, and clear retained data as appropriate. Don't leave an infinite stream accumulating unread responses.

## Connection modes and lifecycle

- **Local (implemented):** named-pipe connection to a Host on the same machine.
- **Remote (planned):** not implemented; selecting `ConnectionMode.Remote` currently throws `NotImplementedException`.
- `RunAsync(token)` opens and processes the MainBus telemetry stream until it ends or is cancelled.
- `DisconnectAsync()` requests disconnection of an active MainBus session.
- `IsConnected` reports whether a local session is connected and has received its identity.
- `IAsyncDisposable` is supported; prefer `await using` for client lifetime management.

The Shell transport is separate from the MainBus receive connection. Calling a Shell method does not automatically start the Host.

## Compatibility and versioning

Telemetry data is represented by contracts in **StarBridger.Contracts**. The SDK and Host negotiate a supported contract version for an IPC session. NuGet package versions and telemetry contract versions are separate concerns.

Compatibility is still evolving. Avoid relying on undocumented internal IPC formats when the typed SDK can provide the same data.

## Privacy and project philosophy

The current SDK uses **local named pipes**; it does not expose a network listener or upload telemetry to a StarBridger cloud service. A Web/LAN transport is planned for the broader project, but is not part of this SDK's current `Remote` mode.

## Contributing and license

Issues and contributions are welcome in the [StarBridger repository](https://github.com/PANIGE/StarBridger). Please include the SDK version, Host version, and a minimal reproduction when reporting a bug.

Released under the [MIT License](https://github.com/PANIGE/StarBridger/blob/main/LICENSE). Star Citizen and related trademarks belong to their respective owners.
