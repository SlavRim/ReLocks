namespace Locks;

/// <summary>
///   A direct order from the player counts as ordered work (<see cref="LockState.AllowDesignatedWork" />), so a colony
///   worker may pass. The door check (<c>Building_Door.PawnCanOpen</c>) is never told why a pawn goes somewhere, so
///   intent is passed down from the calls that know it, as a scope of ordered pawns:
///   <list type="bullet">
///     <item>a job the player gave (<c>Job.playerForced</c>), while the pawn runs it;</item>
///     <item>
///       any call with <c>forced: true</c>, which is how the game checks work the player orders (work givers and
///       their helpers, vanilla and modded). See <see cref="HarmonyPatches.ForcedCallPatches" />;
///     </item>
///     <item>
///       the few order checks that pass no such flag: the right-click menu and the option picked from it (the prison
///       bed for a capture), and the slave tab's "Imprison" button.
///     </item>
///   </list>
///   docs/DoorAccess.md lists every place the game checks door access.
///   Reachability is cached per pawn, so checks made for an order neither read nor fill that cache, and starting or
///   ending a job the player gave clears the pawn's cache.
/// </summary>
public static class PlayerOrders
{
    /// <summary>
    ///   The pawns an order is being checked for. Per thread, so only the thread checking the order sees it, never path
    ///   finding running elsewhere at the same time.
    /// </summary>
    [ThreadStatic] private static List<Pawn>? orderPawns;

    /// <summary>Whether <paramref name="pawn" /> is doing, or being checked for, something the player ordered.</summary>
    internal static bool IsOrdered(Pawn pawn)
    {
        if (pawn.jobs?.curJob is { playerForced: true })
        {
            return true;
        }

        var pawns = orderPawns;
        return pawns is not null && pawns.Contains(pawn);
    }

    /// <summary>Whether reachability for <paramref name="pawn" /> must skip the cache: it is checked for an order.</summary>
    internal static bool BypassReachabilityCache(Pawn? pawn)
    {
        var pawns = orderPawns;
        return pawn is not null && pawns is not null && pawns.Contains(pawn);
    }

    /// <summary>
    ///   Starts checking an order for <paramref name="pawns" />. Returns what to pass to <see cref="EndOrder" />.
    /// </summary>
    internal static List<Pawn>? BeginOrder(IEnumerable<Pawn?>? pawns)
    {
        var previous = orderPawns;
        var list = previous is null ? new List<Pawn>() : new List<Pawn>(previous);
        if (pawns is not null)
        {
            foreach (var pawn in pawns)
            {
                if (pawn is not null && !list.Contains(pawn))
                {
                    list.Add(pawn);
                }
            }
        }

        orderPawns = list;
        return previous;
    }

    /// <summary>
    ///   Starts checking an order for <paramref name="pawn" />. Returns what to pass to <see cref="EndOrder" />. Doesn't
    ///   allocate when the pawn is already ordered, as in nested calls.
    /// </summary>
    internal static List<Pawn>? BeginOrder(Pawn? pawn)
    {
        var previous = orderPawns;
        if (pawn is null || (previous is not null && previous.Contains(pawn)))
        {
            return previous;
        }

        var list = previous is null ? new List<Pawn>(1) : new List<Pawn>(previous);
        list.Add(pawn);
        orderPawns = list;
        return previous;
    }

    internal static void EndOrder(List<Pawn>? previous)
    {
        orderPawns = previous;
    }

    /// <summary><see cref="RestUtility.FindBedFor(Pawn, Pawn, bool, bool, GuestStatus?)" />, with the traveler ordered.</summary>
    public static Building_Bed? FindBedForOrder(Pawn sleeper, Pawn traveler, bool checkSocialProperness,
        bool ignoreOtherReservations, GuestStatus? guestStatus)
    {
        var previous = BeginOrder(traveler);
        try
        {
            return RestUtility.FindBedFor(sleeper, traveler, checkSocialProperness, ignoreOtherReservations,
                guestStatus);
        }
        finally
        {
            EndOrder(previous);
        }
    }

    internal static void ClearReachability(Pawn? pawn)
    {
        if (pawn is { Spawned: true, Map: { } map })
        {
            map.reachability.ClearCacheFor(pawn);
        }
    }
}
