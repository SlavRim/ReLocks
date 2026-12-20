using HarmonyLib;
using JetBrains.Annotations;

namespace Locks.HarmonyPatches;

/// <summary>Marks the pawns a right-click menu is built for as ordered. See <see cref="PlayerOrders" />.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
#if RW_1_6_OR_GREATER
[HarmonyPatch(typeof(FloatMenuMakerMap), nameof(FloatMenuMakerMap.GetOptions))]
#else
[HarmonyPatch(typeof(FloatMenuMakerMap), nameof(FloatMenuMakerMap.ChoicesAtFor))]
#endif
public static class Patch_FloatMenuIsPlayerOrder
{
#if RW_1_6_OR_GREATER
    private static void Prefix(List<Pawn> selectedPawns, out List<Pawn>? __state)
    {
        __state = PlayerOrders.BeginMenu(selectedPawns);
    }
#else
    private static void Prefix(Pawn pawn, out List<Pawn>? __state)
    {
        __state = PlayerOrders.BeginMenu([pawn]);
    }
#endif

    private static Exception? Finalizer(Exception? __exception, List<Pawn>? __state)
    {
        PlayerOrders.EndMenu(__state);
        return __exception;
    }
}

#if !RW_1_6_OR_GREATER
/// <summary>The menu for several selected pawns. See <see cref="PlayerOrders" />.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(FloatMenuMakerMap), nameof(FloatMenuMakerMap.ChoicesAtForMultiSelect))]
public static class Patch_FloatMenuMultiSelectIsPlayerOrder
{
    private static void Prefix(List<Pawn> pawns, out List<Pawn>? __state)
    {
        __state = PlayerOrders.BeginMenu(pawns);
    }

    private static Exception? Finalizer(Exception? __exception, List<Pawn>? __state)
    {
        PlayerOrders.EndMenu(__state);
        return __exception;
    }
}
#endif

/// <summary>Starting a job the player ordered changes where the pawn may go.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob))]
public static class Patch_StartJobClearsReachability
{
    private static void Prefix(Pawn_JobTracker __instance, Job? newJob)
    {
        if (newJob is { playerForced: true })
        {
            PlayerOrders.ClearReachability(__instance.pawn);
        }
    }
}

/// <summary>Ending a job the player ordered changes where the pawn may go.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Pawn_JobTracker), "CleanupCurrentJob")]
public static class Patch_CleanupJobClearsReachability
{
    private static void Prefix(Pawn_JobTracker __instance, out bool __state)
    {
        __state = __instance.curJob is { playerForced: true };
    }

    private static void Postfix(Pawn_JobTracker __instance, bool __state)
    {
        if (__state)
        {
            PlayerOrders.ClearReachability(__instance.pawn);
        }
    }
}
