using V1 = StarBridger.Contracts.Telemetry.Game.v1;
using V2 = StarBridger.Contracts.Telemetry.Game.v2;
using StarBridger.Contracts.Telemetry.Game;

namespace StarBridger.Telemetry.Versionning;

internal static class ContractV2Downgrader
{
  public static VersionnableContract Downgrade(VersionnableContract contract)
  {
    return contract switch
    {
      V2.ActorTelemetry value => Map(value),
      V2.ActorVitalsTelemetry value => Map(value),
      V2.ActorStateTelemetry value => Map(value),
      V2.ActorEnvironmentTelemetry value => Map(value),
      V2.VehicleTelemetry value => Map(value),
      V2.VehicleDoorsTelemetry value => Map(value),
      V2.VehicleFlightTelemetry value => Map(value),
      V2.VehicleFlightStateTelemetry value => Map(value),
      V2.VehicleFlightSettingsTelemetry value => Map(value),
      V2.VehicleFlightInstrumentsTelemetry value => Map(value),
      V2.VehicleThrusterBoostTelemetry value => Map(value),
      V2.VehiclePowerTelemetry value => Map(value),
      V2.VehicleAnnunciatorsTelemetry value => Map(value),
      V2.VehicleShieldsTelemetry value => Map(value),
      V2.VehicleMasterModeTelemetry value => Map(value),
      V2.WeaponsTelemetry value => Map(value),
      V2.WeaponsSettingsTelemetry value => Map(value),
      V2.WeaponTelemetry value => Map(value),
      V2.CountermeasureTelemetry value => Map(value),
      V2.TelemetryGauge value => Map(value),
      V2.TelemetryAvailability value => Map(value),
      _ => throw new InvalidOperationException($"No V2 to V1 conversion for {contract.GetType().FullName}.")
    };
  }

  // Unknown enum values cannot be serialized as an unknown V1 string.
  private static TEnum Known<TEnum>(TEnum value) where TEnum : struct, Enum
  {
    return Enum.IsDefined(value) ? value : default;
  }

  private static V1.ActorTelemetry Map(V2.ActorTelemetry source)
  {
    return new()
    {
      Vitals = source.Vitals is { } vitals ? Map(vitals) : null,
      State = source.State is { } state ? Map(state) : null,
      Environment = source.Environment is { } environment ? Map(environment) : null
    };
  }

  private static V1.ActorVitalsTelemetry Map(V2.ActorVitalsTelemetry source)
  {
    return new()
    {
      Health = source.Health is { } health ? Map(health) : null,
      Oxygen = source.Oxygen is { } oxygen ? Map(oxygen) : null,
      Hunger = source.Hunger is { } hunger ? Map(hunger) : null,
      Thirst = source.Thirst is { } thirst ? Map(thirst) : null,
      BodyTemperature = source.BodyTemperature is { } bodyTemperature ? Map(bodyTemperature) : null,
      HeartRate = source.HeartRate,
      Gravity = source.Gravity,
      Pressure = source.Pressure,
      IntoxicationLevel = source.IntoxicationLevel
    };
  }

  private static V1.ActorStateTelemetry Map(V2.ActorStateTelemetry source)
  {
    return new()
    {
      Locomotion = Known((V1.ActorLocomotionState) source.Locomotion),
      CrewRole = Known((V1.ActorCrewRole) source.CrewRole),
      SeatName = source.SeatName,
      UecBalance = source.UecBalance
    };
  }

  private static V1.ActorEnvironmentTelemetry Map(V2.ActorEnvironmentTelemetry source)
  {
    return new()
    {
      ExternalTemperature = source.ExternalTemperature,
      AmbientRadiationRate = source.AmbientRadiationRate,
      BreathableAtmosphere = source.BreathableAtmosphere
    };
  }

  private static V1.VehicleTelemetry Map(V2.VehicleTelemetry source)
  {
    return new()
    {
      Name = source.Name,
      ClassName = source.ClassName,
      Manufacturer = source.Manufacturer,
      Type = Known((V1.VehicleType) source.Type),
      LightsEnabled = source.LightsEnabled,
      Doors = source.Doors is { } doors ? Map(doors) : null,
      Annunciators = source.Annunciators is { } annunciators ? Map(annunciators) : null,
      Flight = source.Flight is { } flight ? Map(flight) : null,
      Power = source.Power is { } power ? Map(power) : null,
      Shields = source.Shields is { } shields ? Map(shields) : null,
      Health = source.Health ?? 0f,
      MasterMode = source.MasterMode is { } masterMode ? Map(masterMode) : null
    };
  }

  private static V1.VehicleDoorsTelemetry Map(V2.VehicleDoorsTelemetry source)
  {
    return new()
    {
      OpenState = Known((V1.VehicleDoorOpenState) source.OpenState),
      LockState = Known((V1.VehicleDoorLockState) source.LockState)
    };
  }

  private static V1.VehicleFlightTelemetry Map(V2.VehicleFlightTelemetry source)
  {
    return new()
    {
      State = source.State is { } state ? Map(state) : null,
      Settings = source.Settings is { } settings ? Map(settings) : null,
      Instruments = source.Instruments is { } instruments ? Map(instruments) : null
    };
  }

  private static V1.VehicleFlightStateTelemetry Map(V2.VehicleFlightStateTelemetry source)
  {
    return new()
    {
      IsLanded = source.IsLanded,
      Gear = source.Gear is { } gear ? Known((V1.VehicleComponentDeploymentState) gear) : null,
      Vtol = source.Vtol is { } vtol ? Known((V1.VehicleComponentDeploymentState) vtol) : null,
      Transformation = source.Transformation is { } transformation ? Known((V1.VehicleComponentDeploymentState) transformation) : null
    };
  }

  private static V1.VehicleFlightSettingsTelemetry Map(V2.VehicleFlightSettingsTelemetry source)
  {
    return new()
    {
      IfcsCoupled = source.IfcsCoupled is { } ifcsCoupled ? Map(ifcsCoupled) : null,
      IfcsEsp = source.IfcsEsp is { } ifcsEsp ? Map(ifcsEsp) : null,
      IfcsGravityCompensation = source.IfcsGravityCompensation is { } ifcsGravityCompensation ? Map(ifcsGravityCompensation) : null,
      IfcsGSafe = source.IfcsGSafe is { } ifcsGSafe ? Map(ifcsGSafe) : null,
      IfcsCruiseMode = source.IfcsCruiseMode is { } ifcsCruiseMode ? Map(ifcsCruiseMode) : null,
      IfcsSpacebreakEnablesBoost = source.IfcsSpacebreakEnablesBoost,
      IfcsSpeedLimiter = source.IfcsSpeedLimiter is { } ifcsSpeedLimiter ? Map(ifcsSpeedLimiter) : null,
      IfcsProximityAssist = source.IfcsProximityAssist is { } ifcsProximityAssist ? Map(ifcsProximityAssist) : null,
      IfcsProximityAssistLanding = source.IfcsProximityAssistLanding is { } ifcsProximityAssistLanding ? Map(ifcsProximityAssistLanding) : null,
      IfcsStability = source.IfcsStability is { } ifcsStability ? Map(ifcsStability) : null,
      IfcsCore = source.IfcsCore is { } ifcsCore ? Map(ifcsCore) : null,
      AdvancedHudEnabledScm = source.AdvancedHudEnabledScm,
      AdvancedHudEnabledNav = source.AdvancedHudEnabledNav,
      AdvancedHudLabels = source.AdvancedHudLabels,
      CoursePrediction = source.CoursePrediction,
      IfcsWindCompensation = source.IfcsWindCompensation is { } ifcsWindCompensation ? Map(ifcsWindCompensation) : null,
      IfcsGSafeDisabledByBoost = source.IfcsGSafeDisabledByBoost,
      IfcsCommandBehaviour = source.IfcsCommandBehaviour is { } ifcsCommandBehaviour ? Map(ifcsCommandBehaviour) : null,
      FlightLightAmplification = source.FlightLightAmplification
    };
  }

  private static V1.VehicleFlightInstrumentsTelemetry Map(V2.VehicleFlightInstrumentsTelemetry source)
  {
    return new()
    {
      Speed = source.Speed,
      HydrogenFuel = source.HydrogenFuel,
      QuantumFuel = source.QuantumFuel ?? 0f,
      GMeter = source.GMeter is { } gMeter ? Map(gMeter) : null,
      Boost = source.Boost is { } boost ? Map(boost) : null,
      Altitude = source.Altitude,
      RadarAltitude = source.RadarAltitude,
      VerticalSpeedIndicator = source.VerticalSpeedIndicator,
      AtmosphericDensity = source.AtmosphericDensity,
      Heading = source.Heading
    };
  }

  private static V1.VehicleThrusterBoostTelemetry Map(V2.VehicleThrusterBoostTelemetry source)
  {
    return new()
    {
      Engaged = source.Engaged,
      Output = source.Output,
      Reserves = source.Reserves,
      Critical = source.Critical
    };
  }

  private static V1.VehiclePowerTelemetry Map(V2.VehiclePowerTelemetry source)
  {
    return new()
    {
      Powerplants = source.Powerplants,
      Engines = source.Engines,
      Weapons = source.Weapons,
      Coolers = source.Coolers,
      LifeSupport = source.LifeSupport,
      GravityGenerators = source.GravityGenerators,
      Sensors = source.Sensors,
      ShieldGenerators = source.ShieldGenerators,
      ShieldEmitters = source.ShieldEmitters
    };
  }

  private static V1.VehicleAnnunciatorsTelemetry Map(V2.VehicleAnnunciatorsTelemetry source)
  {
    return new()
    {
      Pwr = Known((V1.VehicleAnnunciatorState) source.Pwr),
      Wpn = Known((V1.VehicleAnnunciatorState) source.Wpn),
      Thr = Known((V1.VehicleAnnunciatorState) source.Thr),
      Shld = Known((V1.VehicleAnnunciatorState) source.Shld),
      Cool = Known((V1.VehicleAnnunciatorState) source.Cool),
      Qdrv = Known((V1.VehicleAnnunciatorState) source.Qdrv),
      Radr = Known((V1.VehicleAnnunciatorState) source.Radr),
      Prox = Known((V1.VehicleAnnunciatorState) source.Prox),
      Hit = Known((V1.VehicleAnnunciatorState) source.Hit),
      Misl = Known((V1.VehicleAnnunciatorState) source.Misl)
    };
  }

  private static V1.VehicleShieldsTelemetry Map(V2.VehicleShieldsTelemetry source)
  {
    return new()
    {
      Level = source.Level,
      Faces = [.. source.Faces]
    };
  }

  private static V1.VehicleMasterModeTelemetry Map(V2.VehicleMasterModeTelemetry source)
  {
    return new()
    {
      Mode = Known((V1.VehicleMasterMode) source.Mode),
      Spooled = source.Spooled
    };
  }

  private static V1.WeaponsTelemetry Map(V2.WeaponsTelemetry source)
  {
    return new()
    {
      Settings = source.Settings is { } settings ? Map(settings) : null,
      PresetIndex = source.PresetIndex,
      PresetName = source.PresetName,
      Weapons = [.. source.Weapons.Select(Map)],
      Countermeasures = [.. source.Countermeasures.Select(Map)]
    };
  }

  private static V1.WeaponsSettingsTelemetry Map(V2.WeaponsSettingsTelemetry source)
  {
    return new()
    {
      FallbackConvergenceDistance = source.FallbackConvergenceDistance,
      MagnifiedUi = source.MagnifiedUi,
      PrecisionLines = source.PrecisionLines,
      StaggeredFire = source.StaggeredFire,
      UseLagPips = source.UseLagPips,
      UseSinglePips = source.UseSinglePips,
      UseFadingPips = source.UseFadingPips,
      GimbalsLocked = source.GimbalsLocked
    };
  }

  private static V1.WeaponTelemetry Map(V2.WeaponTelemetry source)
  {
    return new()
    {
      Name = source.Name,
      IsPowered = source.IsPowered,
      ReadyToFire = source.ReadyToFire,
      ContainedInPreset = source.ContainedInPreset
    };
  }

  private static V1.CountermeasureTelemetry Map(V2.CountermeasureTelemetry source)
  {
    return new()
    {
      Type = Known((V1.CountermeasureType) source.Type),
      Amount = source.Amount
    };
  }

  private static V1.TelemetryGauge Map(V2.TelemetryGauge source)
  {
    return new()
    {
      Current = source.Current,
      Max = source.Max
    };
  }

  private static V1.TelemetryAvailability Map(V2.TelemetryAvailability source)
  {
    return new()
    {
      Enabled = source.Enabled,
      Active = source.Active
    };
  }
}
