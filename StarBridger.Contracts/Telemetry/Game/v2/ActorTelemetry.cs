using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;
using v1 = StarBridger.Contracts.Telemetry.Game.v1;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record ActorTelemetry : ContractV2<v1.ActorTelemetry>, IActorTelemetry
{
  [JsonProperty("is_present")]
  public bool IsPresent { get; init; }

  [JsonProperty("vitals")]
  public ActorVitalsTelemetry? Vitals { get; init; }

  [JsonProperty("state")]
  public ActorStateTelemetry? State { get; init; }

  [JsonProperty("environment")]
  public ActorEnvironmentTelemetry? Environment { get; init; }
}

public sealed record ActorVitalsTelemetry : ContractV2<v1.ActorVitalsTelemetry>, IActorTelemetry
{
  [JsonProperty("health")]
  public TelemetryGauge? Health { get; init; }

  [JsonProperty("oxygen")]
  public TelemetryGauge? Oxygen { get; init; }

  [JsonProperty("hunger")]
  public TelemetryGauge? Hunger { get; init; }

  [JsonProperty("thirst")]
  public TelemetryGauge? Thirst { get; init; }

  [JsonProperty("body_temperature")]
  public TelemetryGauge? BodyTemperature { get; init; }

  [JsonProperty("heart_rate")]
  public float HeartRate { get; init; }

  [JsonProperty("gravity")]
  public float Gravity { get; init; }

  [JsonProperty("pressure")]
  public float Pressure { get; init; }

  [JsonProperty("intoxication_level")]
  public int IntoxicationLevel { get; init; }
}

public sealed record ActorStateTelemetry : ContractV2<v1.ActorStateTelemetry>, IActorTelemetry
{
  [JsonProperty("locomotion")]
  public ActorLocomotionState Locomotion { get; init; }

  [JsonProperty("crew_role")]
  public ActorCrewRole CrewRole { get; init; }

  [JsonProperty("seat_name")]
  public string SeatName { get; init; } = string.Empty;

  [JsonProperty("uec_balance")]
  public long UecBalance { get; init; }

  [JsonProperty("operator_mode")]
  public ActorOperatorMode? OperatorMode { get; init; }

  [JsonProperty("location")]
  public ActorLocationTelemetry? Location { get; init; }

  [JsonProperty("tracked_contract")]
  public ActorContractTelemetry? TrackedContract { get; init; }

  [JsonProperty("crime_stat")]
  public uint CrimeStat { get; init; }

  [JsonProperty("player_name")]
  public string PlayerName { get; init; } = string.Empty;
}

public sealed record ActorEnvironmentTelemetry : ContractV2<v1.ActorEnvironmentTelemetry>, IActorTelemetry
{
  [JsonProperty("external_temperature")]
  public float ExternalTemperature { get; init; }

  [JsonProperty("ambient_radiation_rate")]
  public float AmbientRadiationRate { get; init; }

  [JsonProperty("breathable_atmosphere")]
  public bool BreathableAtmosphere { get; init; }
}
