namespace Locks;

/// <summary>
///   A direct order from the player counts as ordered work (<see cref="LockState.AllowDesignatedWork" />): a colony
///   worker running a job the player gave it (<c>Job.playerForced</c>) may pass. The right-click menu checks paths
///   before that job exists ("No path"), so while the menu is built its pawns count as ordered too.
///   Reachability is cached per pawn, so it is cleared for the pawn whenever that changes.
/// </summary>
public static class PlayerOrders
{
    /// <summary>
    ///   The pawns a right-click menu is being built for. Per thread, so only the main thread building the menu sees
    ///   it, never path finding running elsewhere at the same time.
    /// </summary>
    [ThreadStatic] private static List<Pawn>? menuPawns;

    /// <summary>Whether <paramref name="pawn" /> is doing, or being offered, something the player ordered.</summary>
    internal static bool IsOrdered(Pawn pawn)
    {
        if (pawn.jobs?.curJob is { playerForced: true })
        {
            return true;
        }

        var pawns = menuPawns;
        return pawns is not null && pawns.Contains(pawn);
    }

    /// <summary>Starts building a right-click menu for <paramref name="pawns" />. Returns what to pass to <see cref="EndMenu" />.</summary>
    internal static List<Pawn>? BeginMenu(IEnumerable<Pawn?>? pawns)
    {
        var previous = menuPawns;
        var list = new List<Pawn>();
        if (pawns is not null)
        {
            foreach (var pawn in pawns)
            {
                if (pawn is not null)
                {
                    list.Add(pawn);
                }
            }
        }

        // Paths cached before the menu were worked out without the order.
        ClearReachability(list);
        menuPawns = list;
        return previous;
    }

    internal static void EndMenu(List<Pawn>? previous)
    {
        var list = menuPawns;
        menuPawns = previous;

        // Paths found for the menu must not outlive it.
        if (list is not null)
        {
            ClearReachability(list);
        }
    }

    internal static void ClearReachability(Pawn? pawn)
    {
        if (pawn is { Spawned: true, Map: { } map })
        {
            map.reachability.ClearCacheFor(pawn);
        }
    }

    private static void ClearReachability(List<Pawn> pawns)
    {
        foreach (var pawn in pawns)
        {
            ClearReachability(pawn);
        }
    }
}
