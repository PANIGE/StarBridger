using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;
using v1 = StarBridger.Contracts.Telemetry.Game.v1;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record TelemetryGauge : ContractV2<v1.TelemetryGauge>, ICommonTelemetry
{
  [JsonProperty("current")]
  public float Current { get; init; }

  [JsonProperty("max")]
  public float Max { get; init; }
}

public sealed record TelemetryAvailability : ContractV2<v1.TelemetryAvailability>, ICommonTelemetry
{
  [JsonProperty("enabled")]
  public bool Enabled { get; init; }

  [JsonProperty("active")]
  public bool Active { get; init; }
}
