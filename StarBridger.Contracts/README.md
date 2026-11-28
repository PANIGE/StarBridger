# StarBridger.Contracts

**Shared, versioned .NET contracts for the StarBridger ecosystem.**

[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/PANIGE/StarBridger/blob/main/LICENSE)

`StarBridger.Contracts` defines the data models exchanged between the StarBridger Host, SDK, and compatible clients. It provides types, not a connection to Star Citizen.

> **Looking to receive live telemetry?** Use [`StarBridger.SDK`](https://github.com/PANIGE/StarBridger/tree/main/StarBridger.SDK) instead. The SDK depends on this package; most SDK consumers do **not** need to install Contracts separately.

## What's inside?

| Area | Includes |
| --- | --- |
| Telemetry (`Telemetry.Game.v1`) | `ActorTelemetry`, `VehicleTelemetry`, `WeaponsTelemetry`, nested telemetry records and enums |
| Connection telemetry | `StarCitizenConnectionInfo` |
| Intent selection | The `[Flags]` `Intents` enum |
| IPC | MainBus `Packet`, shell response types and related transport models |
| Shell | `Command`, `Argument`, and structured responses |
| Contract versioning | `VersionnableContract`, `ContractV1`, and telemetry-family marker interfaces |

The models are JSON-oriented and use **Newtonsoft.Json** attributes/converters. The package does not start the Host, open named pipes, connect to the game, or perform telemetry mapping.

## Installation

```powershell
dotnet add package StarBridger.Contracts --version 0.1.0-preview.1
```

**Current target framework:** `.NET 11` (`net11.0`).

## Example: work with a telemetry DTO

```csharp
using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.v1;

VehicleTelemetry vehicle = new()
{
  Name = "Example ship",
  Flight = new VehicleFlightTelemetry
  {
    Instruments = new VehicleFlightInstrumentsTelemetry
    {
      Speed = 120f
    }
  }
};

string json = JsonConvert.SerializeObject(vehicle);
VehicleTelemetry? restored = JsonConvert.DeserializeObject<VehicleTelemetry>(json);

Console.WriteLine(restored?.Flight?.Instruments?.Speed);
```

These DTOs describe the exchanged data; they do not produce live telemetry by themselves.

## Versioning

**NuGet package version** identifies a release of this library, including changes to its public .NET APIs.

**Telemetry contract version** describes the shape of the data exchanged with the Host. Current v1 telemetry records advertise version `1.0.0`.

These numbers are intentionally independent.

Contract compatibility and version negotiation are handled by other StarBridger components, **not** by this data-only library.

## Compatibility and status

- **Experimental:** the underlying Star Citizen telemetry and StarBridger contract shapes may evolve.
- **V1 models:** use `StarBridger.Contracts.Telemetry.Game.v1` for the currently defined telemetry records as of 4.10.3
- **Nullability:** some values may be absent, depending on game state and telemetry availability.
- **Serialization:** JSON property names are defined by the models.

## License and attribution

Released under the [MIT License](https://github.com/PANIGE/StarBridger/blob/main/LICENSE).

StarBridger is an unofficial community project, not affiliated with Cloud Imperium Games or Roberts Space Industries.