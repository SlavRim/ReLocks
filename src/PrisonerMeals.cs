using Locks.Options;

namespace Locks;

/// <summary>
///   Vanilla prisoners only use food, chairs and dispensers (anything the game calls "socially proper") that are in
///   the room they stand in, whatever the doors allow: wardens bring the food to their cell. With prison cells opening
///   onto a shared hall, the prisoners never left the cell to eat, although every door was open for them.
///   <para />
///   A prisoner now also counts the rooms on the other side of the doors of its room that it may pass. It is one step
///   only: a door open for prisoners is a deliberate choice, but the rooms behind that room are not. See
///   <see cref="HarmonyPatches.Patch_PrisonersEatBeyondDoors" />.
/// </summary>
internal static class PrisonerMeals
{
    // Food scans ask about every candidate item for one pawn in a row, so remember the last pawn's rooms for the tick.
    // Door settings change between ticks and reach here only through ticks or synced changes, like everything else.
    private static Pawn? cachedPawn;
    private static int cachedTick = -1;
    private static readonly List<Room> CachedRooms = [];

    /// <summary>
    ///   Whether <paramref name="foodRoom" /> is the room behind a door of the room <paramref name="prisoner" /> stands
    ///   in that the prisoner may pass. Main thread only (it reads rooms).
    /// </summary>
    internal static bool IsBehindOpenDoor(Pawn prisoner, Room foodRoom)
    {
        var tick = Find.TickManager.TicksGame;
        if (cachedPawn != prisoner || cachedTick != tick)
        {
            cachedPawn = prisoner;
            cachedTick = tick;
            CachedRooms.Clear();
            CollectRooms(prisoner, CachedRooms);
        }

        return CachedRooms.Contains(foodRoom);
    }

    private static void CollectRooms(Pawn prisoner, List<Room> rooms)
    {
        var map = prisoner.Map;
        var room = prisoner.GetRoom();

        // Outdoors and huge rooms are not a place a prisoner is kept in. Only the cell-like rooms count.
        if (map is null || room is null || room.TouchesMapEdge || room.IsHuge)
        {
            return;
        }

        // A door is a region of its own (and a room of its own), linked to the regions on both sides. Those links are
        // how the game itself tells which doors a room has: the room's things don't include them.
        foreach (var region in room.Regions)
        {
            foreach (var link in region.links)
            {
                var doorRegion = link.GetOtherRegion(region);
                if (doorRegion?.door is not { Spawned: true } door || !door.PawnCanOpen(prisoner))
                {
                    continue;
                }

                foreach (var doorLink in doorRegion.links)
                {
                    var other = doorLink.GetOtherRegion(doorRegion)?.Room;
                    if (other is not null && other != room && !other.TouchesMapEdge && !rooms.Contains(other))
                    {
                        rooms.Add(other);
                    }
                }
            }
        }
    }

    /// <summary>The room a food source counts in, as the game works it out: the room of its interaction cell, if any.</summary>
    internal static Room? RoomOf(Thing thing)
    {
        var map = thing.Map;
        if (map is null)
        {
            return null;
        }

        var cell = thing.def.hasInteractionCell ? thing.InteractionCell : thing.Position;
        return cell.InBounds(map) ? cell.GetRoom(map) : null;
    }

    internal static bool Enabled => LocksSettings.prisonersEatBeyondDoors;
}
