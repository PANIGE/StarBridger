using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record LocationNameTelemetry : ContractV2, ICommonTelemetry
{
  [JsonProperty("id")]
  public string Id { get; init; } = string.Empty;

  [JsonProperty("display_name")]
  public string DisplayName { get; init; } = string.Empty;
}

public sealed record ActorLocationTelemetry : ContractV2, IActorTelemetry
{
  [JsonProperty("hierarchy")]
  public LocationNameTelemetry[] Hierarchy { get; init; } = [];

  [JsonProperty("jurisdiction")]
  public LocationNameTelemetry? Jurisdiction { get; init; }

  [JsonProperty("armistice_zone")]
  public bool ArmisticeZone { get; init; }
}

public sealed record ActorContractTelemetry : ContractV2, IActorTelemetry
{
  [JsonProperty("revision")]
  public uint Revision { get; init; }

  [JsonProperty("details")]
  public ActorContractDetailsTelemetry? Details { get; init; }
}

public sealed record ActorContractDetailsTelemetry : ContractV2, IActorTelemetry
{
  [JsonProperty("contract_id")]
  public string ContractId { get; init; } = string.Empty;

  [JsonProperty("title")]
  public string Title { get; init; } = string.Empty;

  [JsonProperty("giver_name")]
  public string GiverName { get; init; } = string.Empty;

  [JsonProperty("current_objective")]
  public ActorContractObjectiveTelemetry? CurrentObjective { get; init; }

  [JsonProperty("objectives_completed")]
  public uint ObjectivesCompleted { get; init; }

  [JsonProperty("objectives_total")]
  public uint ObjectivesTotal { get; init; }

  [JsonProperty("ends_at_unix_ms")]
  public long? EndsAtUnixMs { get; init; }
}

public sealed record ActorContractObjectiveTelemetry : ContractV2, IActorTelemetry
{
  [JsonProperty("text")]
  public string Text { get; init; } = string.Empty;
}
