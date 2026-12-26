namespace Locks;

/// <summary>
///   A door that was destroyed and is being rebuilt, with the link group and settings it had. The game places a
///   blueprint for a broken player door in the home area (auto rebuild); the new door built from it is a new thing
///   and would start from the defaults, so the old settings wait here, keyed by the door's cell, until the door is
///   built there again.
/// </summary>
public class RebuiltDoor : IExposable
{
    public int MapId;
    public IntVec3 Position;
    public ThingDef? Def;
    public int LinkGroup;
    public LockData? Data;
    public int Tick;

    public void ExposeData()
    {
        Scribe_Values.Look(ref MapId, ScribePrefix.Locks + "RebuildMap");
        Scribe_Values.Look(ref Position, ScribePrefix.Locks + "RebuildPosition");
        Scribe_Defs.Look(ref Def, ScribePrefix.Locks + "RebuildDef");
        Scribe_Values.Look(ref LinkGroup, ScribePrefix.Locks + "RebuildLinkGroup", LockLinks.None);
        Scribe_Deep.Look(ref Data, ScribePrefix.Locks + "RebuildData");
        Scribe_Values.Look(ref Tick, ScribePrefix.Locks + "RebuildTick");
    }
}

public static class RebuiltDoors
{
    private static List<RebuiltDoor>? Pending => Current.Game?.GetComponent<LocksGameComponent>()?.rebuilt;

    /// <summary>Remembers a destroyed door so the door built in its place gets its link and settings back.</summary>
    public static void Remember(ThingWithComps door, CompLock comp, Map map)
    {
        var pending = Pending;
        if (pending is null)
        {
            return;
        }

        pending.RemoveAll(entry => entry.MapId == map.uniqueID && entry.Position == door.Position);
        pending.Add(new RebuiltDoor
        {
            MapId = map.uniqueID,
            Position = door.Position,
            Def = door.def,
            LinkGroup = comp.LinkGroup,
            Data = comp.LockData,
            Tick = Find.TickManager.TicksGame
        });
    }

    /// <summary>Takes the remembered door for the cell the new door stands in, if any.</summary>
    public static RebuiltDoor? Take(ThingWithComps door)
    {
        var pending = Pending;
        if (pending is null || !door.Spawned)
        {
            return null;
        }

        var index = pending.FindIndex(entry =>
            entry.MapId == door.Map.uniqueID && entry.Position == door.Position && entry.Def == door.def &&
            entry.Data is not null);
        if (index < 0)
        {
            return null;
        }

        var found = pending[index];
        pending.RemoveAt(index);
        return found;
    }

    /// <summary>Forgets the doors whose blueprint or frame is gone, and unlinks groups left with one door.</summary>
    public static void Cleanup()
    {
        var pending = Pending;
        if (pending is null || pending.Count == 0)
        {
            return;
        }

        var now = Find.TickManager.TicksGame;
        var dropped = new List<RebuiltDoor>();
        pending.RemoveAll(entry =>
        {
            // The blueprint is placed right after the door is destroyed.
            if (entry.Tick >= now)
            {
                return false;
            }

            var map = Find.Maps.Find(candidate => candidate.uniqueID == entry.MapId);
            if (map is not null && entry.Def is not null && HasConstruction(map, entry))
            {
                return false;
            }

            dropped.Add(entry);
            return true;
        });

        foreach (var entry in dropped)
        {
            var map = Find.Maps.Find(candidate => candidate.uniqueID == entry.MapId);
            if (entry.LinkGroup == LockLinks.None || map is null)
            {
                continue;
            }

            var members = LockLinks.MembersOf(map, entry.LinkGroup).ToList();
            if (members.Count == 1 && !pending.Any(other => other.LinkGroup == entry.LinkGroup))
            {
                members[0].GetComp<CompLock>().LinkGroup = LockLinks.None;
            }
        }
    }

    private static bool HasConstruction(Map map, RebuiltDoor entry)
    {
        foreach (var thing in entry.Position.GetThingList(map))
        {
            if (thing.def.entityDefToBuild == entry.Def && thing is IConstructible)
            {
                return true;
            }
        }

        return false;
    }
}
