using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;

namespace Locks.HarmonyPatches;

/// <summary>
///   The game checks work the player orders by calling work givers and their helpers with <c>forced: true</c> (the
///   right-click work options, ordered hauling, rescue and so on). While such a call runs, its pawn counts as ordered,
///   so the door check knows the intent. See <see cref="PlayerOrders" />.
///   Every method with a <c>bool forced</c> and a <see cref="Pawn" /> parameter is patched: the work givers of every
///   mod and the game's own helpers. The prefix reads the arguments by position, one prefix per layout, so a call with
///   <c>forced: false</c> costs no allocation.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal static class ForcedCallPatches
{
    /// <summary>
    ///   Methods where <c>forced</c> means something other than a player order: forcing a mental state, and a
    ///   revenant forced to pick a victim.
    /// </summary>
    private static readonly string[] NotOrders = ["MentalState", "ScanForTarget"];

    internal static void Init()
    {
        var finalizer = new HarmonyMethod(AccessTools.Method(typeof(ForcedCallPatches), nameof(Finalizer)));
        var patched = 0;
        var unsupported = new List<string>();
        foreach (var method in Targets())
        {
            var parameters = method.GetParameters();
            var forcedIndex = Array.FindIndex(parameters, IsForced);
            var pawnIndex = Array.FindIndex(parameters, parameter => parameter.ParameterType == typeof(Pawn));
            var prefix = AccessTools.Method(typeof(ForcedCallPatches), $"P{pawnIndex}F{forcedIndex}");
            if (prefix is null)
            {
                unsupported.Add(method.FullDescription());
                continue;
            }

            try
            {
                HarmonyPatcher.Harmony.Patch(method, new HarmonyMethod(prefix), finalizer: finalizer);
                patched++;
            }
            catch (Exception e)
            {
                Log.Warning($"Locks: couldn't patch {method.FullDescription()} for player orders: {e.Message}");
            }
        }

#if DEBUG
        Log.Message($"Locks: {patched} methods with a forced flag count as player orders. " +
                    $"Unsupported layouts: {(unsupported.Count == 0 ? "none" : string.Join(", ", unsupported))}");
#endif
    }

    private static bool IsForced(ParameterInfo parameter)
    {
        return parameter.Name == "forced" && parameter.ParameterType == typeof(bool);
    }

    private static IEnumerable<MethodBase> Targets()
    {
        var game = typeof(Pawn).Assembly;
        var own = typeof(ForcedCallPatches).Assembly;
        foreach (var type in AccessTools.AllTypes())
        {
            if (type.Assembly == own || type.ContainsGenericParameters ||
                (type.Assembly != game && !typeof(WorkGiver).IsAssignableFrom(type)))
            {
                continue;
            }

            foreach (var method in AccessTools.GetDeclaredMethods(type))
            {
                if (method.IsAbstract || method.IsSpecialName || method.ContainsGenericParameters ||
                    NotOrders.Any(name => method.Name.Contains(name)))
                {
                    continue;
                }

                var parameters = method.GetParameters();
                if (!parameters.Any(IsForced) || !parameters.Any(parameter => parameter.ParameterType == typeof(Pawn)))
                {
                    continue;
                }

                if (method.GetMethodBody() is null)
                {
                    continue;
                }

                yield return method;
            }
        }
    }

    private static List<Pawn>? Enter(Pawn? pawn, bool forced)
    {
        return PlayerOrders.BeginOrder(forced ? pawn : null);
    }

    private static Exception? Finalizer(Exception? __exception, List<Pawn>? __state)
    {
        PlayerOrders.EndOrder(__state);
        return __exception;
    }

    private static void P0F1(Pawn? __0, bool __1, out List<Pawn>? __state)
    {
        __state = Enter(__0, __1);
    }

    private static void P0F2(Pawn? __0, bool __2, out List<Pawn>? __state)
    {
        __state = Enter(__0, __2);
    }

    private static void P0F3(Pawn? __0, bool __3, out List<Pawn>? __state)
    {
        __state = Enter(__0, __3);
    }

    private static void P0F4(Pawn? __0, bool __4, out List<Pawn>? __state)
    {
        __state = Enter(__0, __4);
    }

    private static void P0F5(Pawn? __0, bool __5, out List<Pawn>? __state)
    {
        __state = Enter(__0, __5);
    }

    private static void P1F2(Pawn? __1, bool __2, out List<Pawn>? __state)
    {
        __state = Enter(__1, __2);
    }

    private static void P1F3(Pawn? __1, bool __3, out List<Pawn>? __state)
    {
        __state = Enter(__1, __3);
    }

    private static void P1F4(Pawn? __1, bool __4, out List<Pawn>? __state)
    {
        __state = Enter(__1, __4);
    }

    private static void P1F5(Pawn? __1, bool __5, out List<Pawn>? __state)
    {
        __state = Enter(__1, __5);
    }

    private static void P2F1(Pawn? __2, bool __1, out List<Pawn>? __state)
    {
        __state = Enter(__2, __1);
    }

    private static void P2F3(Pawn? __2, bool __3, out List<Pawn>? __state)
    {
        __state = Enter(__2, __3);
    }

    private static void P2F4(Pawn? __2, bool __4, out List<Pawn>? __state)
    {
        __state = Enter(__2, __4);
    }

    private static void P2F5(Pawn? __2, bool __5, out List<Pawn>? __state)
    {
        __state = Enter(__2, __5);
    }
}
