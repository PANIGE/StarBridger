using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record ForceFeedbackTelemetry : ContractV2, IForceFeedbackTelemetry
{
  [JsonProperty("is_present")]
  public bool IsPresent { get; init; }

  [JsonProperty("angular")]
  public FeedbackAxesTelemetry? Angular { get; init; }

  [JsonProperty("linear")]
  public FeedbackAxesTelemetry? Linear { get; init; }

  [JsonProperty("gunfire")]
  public float Gunfire { get; init; }

  [JsonProperty("stick_shaker")]
  public float StickShaker { get; init; }
}

public sealed record FeedbackAxesTelemetry : ContractV2, IForceFeedbackTelemetry
{
  [JsonProperty("x")]
  public AxisFeedbackTelemetry? X { get; init; }

  [JsonProperty("y")]
  public AxisFeedbackTelemetry? Y { get; init; }

  [JsonProperty("z")]
  public AxisFeedbackTelemetry? Z { get; init; }
}

public sealed record AxisFeedbackTelemetry : ContractV2, IForceFeedbackTelemetry
{
  [JsonProperty("resistance")]
  public float Resistance { get; init; }

  [JsonProperty("damping")]
  public float Damping { get; init; }
}
