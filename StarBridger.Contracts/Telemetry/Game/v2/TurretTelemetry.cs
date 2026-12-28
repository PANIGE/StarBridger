using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record TurretTelemetry : ContractV2, ITurretTelemetry
{
  [JsonProperty("is_present")]
  public bool IsPresent { get; init; }

  [JsonProperty("light_amplification")]
  public bool LightAmplification { get; init; }
}
