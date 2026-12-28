using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record GameEventTelemetry : ContractV2, IGameEventTelemetry
{
  [JsonProperty("type")]
  public GameEventType Type { get; init; }
}
