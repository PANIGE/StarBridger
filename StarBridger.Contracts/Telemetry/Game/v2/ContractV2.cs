using Newtonsoft.Json;

namespace StarBridger.Contracts.Telemetry.Game.v2;

/// <summary>A contract introduced in V2, with no V1 representation.</summary>
public abstract record ContractV2 : VersionnableContract
{
  [JsonIgnore]
  public override Version CurrentVersion => Constants.Version2;
}

/// <summary>A V2 contract with an explicit predecessor.</summary>
public abstract record ContractV2<TPrevious> : VersionnableContract<TPrevious>
  where TPrevious : VersionnableContract
{
  [JsonIgnore]
  public override Version CurrentVersion => Constants.Version2;
}
