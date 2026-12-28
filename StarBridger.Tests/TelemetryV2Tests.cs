using StarBridger.Contracts.Telemetry.Game.v2;
using StarBridger.Telemetry;
using StarBridger.Telemetry.Utils;
using Proto = Sc.Game.Telemetry.V2;

namespace StarBridger.Tests;

public sealed class TelemetryV2Tests
{
  [Fact]
  public void VehicleOptionalFieldsDistinguishAbsentAndZero()
  {
    Proto.VehicleState source = new()
    {
      Flight = new Proto.VehicleFlight { Instruments = new Proto.VehicleFlightInstruments() }
    };
    VehicleTelemetry absent = StarCitizenTelemetryMapper.MapVehicle(source);
    Assert.True(absent.IsPresent);
    Assert.Null(absent.Health);
    Assert.Null(absent.Flight!.Instruments!.QuantumFuel);
    Assert.Null(absent.Flight.Instruments.Altitude);
    source.Health = 0;
    source.Flight.Instruments.QuantumFuel = 0;
    source.Flight.Instruments.Altitude = 0;
    VehicleTelemetry zero = StarCitizenTelemetryMapper.MapVehicle(source);
    Assert.Equal<float?>(0, zero.Health);
    Assert.Equal<float?>(0, zero.Flight!.Instruments!.QuantumFuel);
    Assert.Equal<float?>(0, zero.Flight.Instruments.Altitude);
  }

  [Fact]
  public void QuantumTravelAndLocationsAreMapped()
  {
    Proto.VehicleState source = new()
    {
      QuantumTravel = new Proto.VehicleQuantumTravel
      {
        State = (Proto.QuantumTravelState) 4,
        SpoolRatio = 1,
        Destination = new Proto.LocationName { Id = "destination", DisplayName = "Destination" },
        EtaSeconds = 12,
        RemainingDistanceM = 1200
      }
    };
    VehicleQuantumTravelTelemetry mapped = StarCitizenTelemetryMapper.MapVehicle(source).QuantumTravel!;
    Assert.Equal(QuantumTravelState.Traveling, mapped.State);
    Assert.Equal("destination", mapped.Destination!.Id);
    Assert.Equal<float?>(12, mapped.EtaSeconds);
    Assert.Equal<double?>(1200, mapped.RemainingDistanceM);
  }

  [Fact]
  public void TrackedContractDetailsSurviveFramesUntilRevisionChanges()
  {
    Proto.ActorFrame first = WithRevision(7);
    first.State.TrackedContract.Details = new Proto.ContractDetails { Title = "Delivery" };
    Proto.ActorFrame sparse = WithRevision(7);
    Proto.ActorFrame merged = ActorContractCache.Merge(first, sparse)!;
    Assert.Equal("Delivery", merged.State.TrackedContract.Details.Title);
    Assert.Null(sparse.State.TrackedContract.Details);
    Assert.NotSame(first.State.TrackedContract.Details, merged.State.TrackedContract.Details);

    Sc.Game.Telemetry.V2.ActorFrame changed = ActorContractCache.Merge(merged, WithRevision(8))!;
    Assert.Null(changed.State.TrackedContract.Details);
    Assert.Null(ActorContractCache.Merge(merged, new Proto.ActorFrame())!.State);
    Assert.Null(ActorContractCache.Merge(merged, null));
  }

  [Fact]
  public void GameDebugAndEventsAreMapped()
  {
    Proto.GameFrame source = new()
    {
      State = (Proto.GameState) 3,
      Debug = new Proto.GameDebugInfo
      {
        Fps = 60,
        Vram = new Proto.VideoMemory { UsedMb = 512, BudgetMb = 1024 },
        ShardName = "Test shard"
      }
    };
    GameTelemetry mapped = StarCitizenTelemetryMapper.MapGame(source);
    Assert.Equal(GameState.InGame, mapped.State);
    Assert.Equal(60f, mapped.Debug!.Fps);
    Assert.Null(mapped.Debug.GpuMs);
    Assert.Equal(512u, mapped.Debug.Vram!.UsedMb);
    Assert.Equal("Test shard", mapped.Debug.ShardName);

    GameEventTelemetry gameEvent = StarCitizenTelemetryMapper.MapEvent(new Proto.GameEvent
    {
      Type = (Proto.GameEvent.Types.GameEventType) 4
    });
    Assert.Equal(GameEventType.ActorLeaveSeat, gameEvent.Type);
  }

  private static Proto.ActorFrame WithRevision(uint revision)
  {
    return new()
    {
      State = new Proto.ActorState { TrackedContract = new Proto.ActorContract { Revision = revision } }
    };
  }
}
