using HarmonyLib;
using JetBrains.Annotations;

namespace Locks.HarmonyPatches;

/// <summary>
///   Doors may let drafted pawns through (<see cref="LockState.DraftedIgnoreLock" />), so drafting or undrafting
///   changes where a pawn can go and the map's cached reachability goes stale.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted), MethodType.Setter)]
public static class Patch_DraftedClearsReachability
{
    private static void Prefix(Pawn_DraftController __instance, out bool __state)
    {
        __state = __instance.Drafted;
    }

    private static void Postfix(Pawn_DraftController __instance, bool __state)
    {
        var pawn = __instance.pawn;
        if (__state != __instance.Drafted && pawn is { Spawned: true, Map: { } map })
        {
            map.reachability.ClearCache();
        }
    }
}
