using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record FrameHeaderTelemetry : ContractV2, IFrameHeaderTelemetry
{
  [JsonProperty("sequence")]
  public ulong Sequence { get; init; }

  [JsonProperty("game_time_unix_ms")]
  public long GameTimeUnixMs { get; init; }
}
