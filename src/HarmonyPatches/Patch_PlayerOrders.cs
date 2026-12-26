using HarmonyLib;
using System.Reflection;
using JetBrains.Annotations;

namespace Locks.HarmonyPatches;

/// <summary>Reachability checked for an order doesn't use the cache the simulation's checks filled.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(ReachabilityCache), nameof(ReachabilityCache.CachedResultFor))]
public static class Patch_OrderSkipsReachabilityCache
{
    private static bool Prefix(TraverseParms traverseParams, ref BoolUnknown __result)
    {
        if (!PlayerOrders.BypassReachabilityCache(traverseParams.pawn))
        {
            return true;
        }

        __result = BoolUnknown.Unknown;
        return false;
    }
}

/// <summary>Reachability checked for an order doesn't fill the cache the simulation uses.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(ReachabilityCache), nameof(ReachabilityCache.AddCachedResult))]
public static class Patch_OrderDoesNotFillReachabilityCache
{
    private static bool Prefix(TraverseParms traverseParams)
    {
        return !PlayerOrders.BypassReachabilityCache(traverseParams.pawn);
    }
}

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
        __state = PlayerOrders.BeginOrder(selectedPawns);
    }
#else
    private static void Prefix(Pawn pawn, out List<Pawn>? __state)
    {
        __state = PlayerOrders.BeginOrder([pawn]);
    }
#endif

    private static Exception? Finalizer(Exception? __exception, List<Pawn>? __state)
    {
        PlayerOrders.EndOrder(__state);
        return __exception;
    }
}

/// <summary>
///   Picking an option of the right-click menu. Some options look for their target only once picked, such as the
///   prison bed for capturing someone, so the selected pawns still count as ordered while the option runs.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(FloatMenuOption), nameof(FloatMenuOption.Chosen))]
public static class Patch_FloatMenuChoiceIsPlayerOrder
{
    private static void Prefix(bool colonistOrdering, FloatMenu? floatMenu, out MenuScope? __state)
    {
        __state = null;
        if (colonistOrdering && floatMenu is null or FloatMenuMap && Find.Selector is { } selector)
        {
            __state = new MenuScope(PlayerOrders.BeginOrder(selector.SelectedPawns));
        }
    }

    private static Exception? Finalizer(Exception? __exception, MenuScope? __state)
    {
        if (__state is not null)
        {
            PlayerOrders.EndOrder(__state.Previous);
        }

        return __exception;
    }

    public sealed class MenuScope(List<Pawn>? previous)
    {
        public List<Pawn>? Previous { get; } = previous;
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
        __state = PlayerOrders.BeginOrder(pawns);
    }

    private static Exception? Finalizer(Exception? __exception, List<Pawn>? __state)
    {
        PlayerOrders.EndOrder(__state);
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

/// <summary>
///   The slave tab's "Imprison" button only takes if the slave could walk to a prison bed. Choosing it is an order,
///   so the check runs with the slave ordered. See <see cref="PlayerOrders" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch]
public static class Patch_ImprisonSlaveIsPlayerOrder
{
    private static readonly MethodInfo FindBedFor = AccessTools.Method(typeof(RestUtility),
        nameof(RestUtility.FindBedFor),
        [typeof(Pawn), typeof(Pawn), typeof(bool), typeof(bool), typeof(GuestStatus?)]);

    internal static bool InTab;

    private static IEnumerable<MethodBase> TargetMethods()
    {
        // FillTab in older versions, DoSlaveTab in newer ones: whichever method of the tab looks for the bed.
        return AccessTools.GetDeclaredMethods(typeof(ITab_Pawn_Visitor)).Where(method =>
            !method.IsAbstract && method.GetMethodBody() is not null &&
            PatchProcessor.GetOriginalInstructions(method).Any(instruction => instruction.Calls(FindBedFor)));
    }

    private static void Prefix(out bool __state)
    {
        // Nested calls leave the outer scope alone.
        __state = !InTab;
        InTab = true;
    }

    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state)
        {
            InTab = false;
        }

        return __exception;
    }
}

/// <summary>The bed search of <see cref="Patch_ImprisonSlaveIsPlayerOrder" />, with the traveler ordered.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(RestUtility), nameof(RestUtility.FindBedFor),
    [typeof(Pawn), typeof(Pawn), typeof(bool), typeof(bool), typeof(GuestStatus?)])]
public static class Patch_ImprisonSlaveBedSearchIsPlayerOrder
{
    private static void Prefix(Pawn traveler, out List<Pawn>? __state)
    {
        __state = Patch_ImprisonSlaveIsPlayerOrder.InTab ? PlayerOrders.BeginOrder(traveler) : null;
    }

    private static Exception? Finalizer(Exception? __exception, List<Pawn>? __state)
    {
        if (Patch_ImprisonSlaveIsPlayerOrder.InTab)
        {
            PlayerOrders.EndOrder(__state);
        }

        return __exception;
    }
}
