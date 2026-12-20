using HarmonyLib;
using JetBrains.Annotations;

namespace Locks.HarmonyPatches;

/// <summary>
///   Doors may let pawns through by the work they do: wardens (<see cref="DoorAllowed.Wardens" />) and the workers of
///   ordered work (<see cref="DesignatedWork" />). Changing a pawn's work priorities changes where it may go, so its
///   cached reachability goes stale.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.SetPriority))]
public static class Patch_WorkPrioritiesClearReachability
{
    private static void Postfix(Pawn ___pawn)
    {
        PlayerOrders.ClearReachability(___pawn);
    }
}
