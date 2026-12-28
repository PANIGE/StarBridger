using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StarBridger.Contracts.Telemetry.Game;
using StarBridger.Contracts.Telemetry.Game.v1;
using StarBridger.Telemetry.Versionning;
using V1 = StarBridger.Contracts.Telemetry.Game.v1;
using V2 = StarBridger.Contracts.Telemetry.Game.v2;

namespace StarBridger.Tests;

public sealed class ContractV2Tests
{
  [Fact]
  public void EveryV2PredecessorCanBeDowngraded()
  {
    IEnumerable<Type> types = typeof(V2.ContractV2).Assembly.GetTypes()
      .Where(type => !type.IsAbstract && type.Namespace == typeof(V2.ContractV2).Namespace &&
        typeof(VersionnableContract).IsAssignableFrom(type));

    int converted = 0;
    foreach (Type type in types)
    {
      VersionnableContract source = Assert.IsAssignableFrom<VersionnableContract>(Activator.CreateInstance(type));
      Assert.Equal(Constants.Version2, source.CurrentVersion);
      Assert.Same(source, ContractDowngrader.Downgrade(source, Constants.Version2));

      string json = JsonConvert.SerializeObject(source);
      Assert.DoesNotContain("CurrentVersion", json);
      Assert.DoesNotContain("PreviousVersion", json);

      if (source.PreviousVersion is { } predecessor)
      {
        VersionnableContract result = ContractDowngrader.Downgrade(source, Constants.Version1);
        Assert.Equal(predecessor, result.GetType());
        Assert.Equal(Constants.Version1, result.CurrentVersion);
        converted++;
      }
      else
      {
        Assert.Throws<InvalidOperationException>(() => ContractDowngrader.Downgrade(source, Constants.Version1));
      }
    }

    Assert.Equal(21, converted);
  }

  [Fact]
  public void VehicleDowngradeConvertsNestedRecordsAndPreservesLegacyDefaults()
  {
    V2.VehicleTelemetry source = new()
    {
      IsPresent = true,
      Name = "Test ship",
      Type = V2.VehicleType.Spaceship,
      Health = null,
      Flight = new V2.VehicleFlightTelemetry
      {
        State = new V2.VehicleFlightStateTelemetry { Gear = V2.VehicleComponentDeploymentState.Deployed },
        Instruments = new V2.VehicleFlightInstrumentsTelemetry
        {
          QuantumFuel = null,
          Altitude = null,
          GMeter = new V2.TelemetryGauge { Current = 2, Max = 5 }
        }
      },
      Shields = new V2.VehicleShieldsTelemetry { Faces = [0.5f, 0.75f] },
      QuantumTravel = new V2.VehicleQuantumTravelTelemetry { State = V2.QuantumTravelState.Traveling }
    };

    VehicleTelemetry legacy = Assert.IsType<V1.VehicleTelemetry>(ContractDowngrader.Downgrade(source, Constants.Version1));

    Assert.Equal("Test ship", legacy.Name);
    Assert.Equal(V1.VehicleType.Spaceship, legacy.Type);
    Assert.Equal(0f, legacy.Health);
    Assert.Equal(0f, legacy.Flight!.Instruments!.QuantumFuel);
    Assert.Null(legacy.Flight.Instruments.Altitude);
    Assert.IsType<V1.TelemetryGauge>(legacy.Flight.Instruments.GMeter);
    Assert.Equal(2f, legacy.Flight.Instruments.GMeter!.Current);
    Assert.Equal(V1.VehicleComponentDeploymentState.Deployed, legacy.Flight.State!.Gear);
    Assert.Equal(source.Shields!.Faces, legacy.Shields!.Faces);
    Assert.NotSame(source.Shields.Faces, legacy.Shields.Faces);

    JObject payload = JObject.FromObject(legacy);
    Assert.Null(payload["quantum_travel"]);
    Assert.Null(payload["is_present"]);
    Assert.Null(payload["CurrentVersion"]);
    Assert.NotNull(payload.ToObject<V1.VehicleTelemetry>());
  }

  [Fact]
  public void ActorDowngradeDropsV2FieldsButKeepsV1Information()
  {
    V2.ActorTelemetry source = new()
    {
      State = new V2.ActorStateTelemetry
      {
        CrewRole = V2.ActorCrewRole.Pilot,
        UecBalance = 1234,
        PlayerName = "Test",
        OperatorMode = V2.ActorOperatorMode.QuantumNavigation,
        Location = new V2.ActorLocationTelemetry
        {
          Hierarchy = [new V2.LocationNameTelemetry { Id = "system", DisplayName = "System" }]
        }
      }
    };
    ActorTelemetry legacy = Assert.IsType<V1.ActorTelemetry>(ContractDowngrader.Downgrade(source, Constants.Version1));
    Assert.Equal(1234L, legacy.State!.UecBalance);
    Assert.Equal(V1.ActorCrewRole.Pilot, legacy.State.CrewRole);
    JObject payload = JObject.FromObject(legacy);
    Assert.Null(payload["state"]!["location"]);
    Assert.Null(payload["state"]!["player_name"]);
    Assert.Null(payload["state"]!["operator_mode"]);
  }

  [Fact]
  public void WeaponsDowngradeCopiesArraysAndMapsUnknownEnumsToUnspecified()
  {
    V2.WeaponsTelemetry source = new()
    {
      Weapons = [new V2.WeaponTelemetry { Name = "Test" }],
      Countermeasures = [new V2.CountermeasureTelemetry { Type = (V2.CountermeasureType) 99, Amount = 2 }]
    };
    WeaponsTelemetry legacy = Assert.IsType<V1.WeaponsTelemetry>(ContractDowngrader.Downgrade(source, Constants.Version1));
    Assert.Equal("Test", legacy.Weapons[0].Name);
    Assert.NotSame(source.Weapons, legacy.Weapons);
    Assert.Equal(V1.CountermeasureType.Unspecified, legacy.Countermeasures[0].Type);
    Assert.Equal(2u, legacy.Countermeasures[0].Amount);
  }

  [Fact]
  public void ExistingV1ContractIsReturnedUnchanged()
  {
    V1.ActorTelemetry source = new();
    Assert.Same(source, ContractDowngrader.Downgrade(source, Constants.Version1));
    Assert.Same(source, ContractDowngrader.Downgrade(source, Constants.Version2));
  }
}
