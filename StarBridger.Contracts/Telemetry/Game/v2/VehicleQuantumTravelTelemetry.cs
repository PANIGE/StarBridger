using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record VehicleQuantumTravelTelemetry : ContractV2, IVehicleTelemetry
{
  [JsonProperty("state")]
  public QuantumTravelState State { get; init; }

  [JsonProperty("spool_ratio")]
  public float SpoolRatio { get; init; }

  [JsonProperty("calibration_ratio")]
  public float CalibrationRatio { get; init; }

  [JsonProperty("destination")]
  public LocationNameTelemetry? Destination { get; init; }

  [JsonProperty("eta_seconds")]
  public float? EtaSeconds { get; init; }

  [JsonProperty("remaining_distance_m")]
  public double? RemainingDistanceM { get; init; }
}
