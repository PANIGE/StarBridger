using Sc.Game.Telemetry.V2;
using Game = Sc.Game.Telemetry.V2;

namespace StarBridger.Telemetry.Utils;

/// <summary>Expand revision-based contract details into a full state per stream.</summary>
internal static class ActorContractCache
{
  internal static Game.ActorFrame? Merge(Game.ActorFrame? previous, Game.ActorFrame? incoming)
  {
    if (incoming is null)
      return null;

    Game.ActorFrame current = incoming.Clone();
    ActorContract? tracked = current.State?.TrackedContract;
    ActorContract? prior = previous?.State?.TrackedContract;

    // A changed revision never inherits stale details. Missing tracked_contract clears the cache.
    if (tracked is not null && tracked.Details is null &&
        prior is not null && prior.Revision == tracked.Revision &&
        prior.Details is not null)
    {
      tracked.Details = prior.Details.Clone();
    }

    return current;
  }
}
