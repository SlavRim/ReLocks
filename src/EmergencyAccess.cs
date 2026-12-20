using System.Text;

namespace Locks;

/// <summary>
///   Opens a locked door to the colony's own people while a room next to it has an emergency: a fire, or someone
///   downed outside a bed who needs to be rescued. Each door has a setting for it, <see cref="LockState.EmergencyAccess" />
///   (on by default).
///   The emergency is worked out in door ticks on the main thread, so every Multiplayer client gets the same result.
///   Path finding reads <see cref="Active" />, possibly off the main thread; it is a single field, so that is safe.
/// </summary>
public class EmergencyAccess
{
    private const int RefreshInterval = 60;

    /// <summary>Whether a room next to the door has an emergency, as of the last refresh.</summary>
    public bool Active { get; private set; }

    internal void Tick(ThingWithComps door)
    {
        if (!door.Spawned || door.Map is not { } map)
        {
            return;
        }

        var data = LockUtility.GetData(door);
        var enabled = data is not null && (data.WantedState.EmergencyAccess || data.CurrentState.EmergencyAccess);

        // Switching the setting off ends it right away; anything else waits for the next refresh.
        if (enabled && !door.IsHashIntervalTick(RefreshInterval))
        {
            return;
        }

        var active = enabled && AnyEmergencyNextTo(door, map);
        if (active == Active)
        {
            return;
        }

        Active = active;

        // Who may pass changed, so cached paths through the door are stale.
        map.reachability.ClearCache();
    }

    /// <summary>
    ///   Whether <paramref name="pawn" /> may answer an emergency behind the door: a colonist or slave of the door's
    ///   faction that is in control of itself. The child lock of its group still applies.
    /// </summary>
    internal static bool IsResponder(ThingWithComps door, Pawn pawn, LockState respectedState,
        StringBuilder? builder)
    {
        if (pawn.Faction is null || pawn.Faction != door.Faction || !(pawn.RaceProps?.Humanlike ?? false) ||
            pawn.IsPrisoner || pawn.InMentalState || !(pawn.IsFreeNonSlaveColonist || pawn.IsSlave))
        {
            return false;
        }

        return !LockUtility.IsChildLocked(respectedState.RulesForMember(pawn), pawn, builder);
    }

    private static bool AnyEmergencyNextTo(ThingWithComps door, Map map)
    {
        var rooms = AdjacentRooms(door, map);
        if (rooms.Count == 0)
        {
            return false;
        }

        foreach (var fire in map.listerThings.ThingsOfDef(ThingDefOf.Fire))
        {
            if (fire.Spawned && fire.Position.InBounds(map) && fire.Position.GetRoom(map) is { } room &&
                rooms.Contains(room))
            {
                return true;
            }
        }

        foreach (var pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (NeedsRescue(door, pawn) && pawn.GetRoom() is { } room && rooms.Contains(room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A downed person lying outside a bed who isn't hostile and isn't a prisoner.</summary>
    private static bool NeedsRescue(ThingWithComps door, Pawn pawn)
    {
        return pawn.Downed && !pawn.Dead && (pawn.RaceProps?.Humanlike ?? false) && !pawn.InBed() &&
               !pawn.IsPrisoner && !pawn.HostileTo(door);
    }

    /// <summary>The rooms the door leads to. Outdoors is no room anyone is locked out of.</summary>
    internal static List<Room> AdjacentRooms(ThingWithComps door, Map map)
    {
        var doorRoom = door.GetRoom();
        var rooms = new List<Room>();
        foreach (var cell in GenAdj.CellsAdjacentCardinal(door))
        {
            if (cell.InBounds(map) && cell.GetRoom(map) is { TouchesMapEdge: false, IsDoorway: false } room &&
                room != doorRoom && !room.IsHuge && !rooms.Contains(room))
            {
                rooms.Add(room);
            }
        }

        return rooms;
    }
}
