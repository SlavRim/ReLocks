namespace Locks;

/// <summary>
///   Which of the door's "let trapped out" settings decides whether a pass is honoured. A
///   <see cref="Granted" /> pass is always honoured.
/// </summary>
public enum ExitPassKind
{
    None,
    Friendly,
    Hostile,

    /// <summary>
    ///   Let in by access that ends on its own (drafted, an emergency, ordered work). The door let the pawn in, so it
    ///   lets it back out once that access is over, say a doctor who fed the patient behind it.
    /// </summary>
    Granted
}

/// <summary>
///   Lets pawns out of rooms that a lock keeps them out of. A pawn gets in while the door is open for someone else,
///   and then the same lock keeps it from opening the door to get back out. A door gives a pawn an exit pass in two
///   cases:
///   <list type="bullet">
///     <item>
///       Slipped in: any pawn (colonist, guest, animal, mech...) walked through the open door although the lock
///       forbids it. It may use this door for as long as it stays in the room it got into.
///     </item>
///     <item>
///       Trapped: a pawn is in a room it cannot leave by any door, however it got there (before this was tracked,
///       or the lock changed while it was inside). It may use the locked doors of that room. Confinement that is
///       usually on purpose is left alone: prisoners in their own cell, slaves, and roamer animals kept in by the
///       door's animal rules. Those roamers don't get a pass for slipping through either, as vanilla gates never open
///       for them: one that followed someone through the open gate stays where it got to. A prisoner shut in
///       another prisoner's cell is trapped like anyone else, see <see cref="IsInForeignCell" />.
///     </item>
///   </list>
///   A pawn the door only let in for a while (drafted, an emergency, ordered work, see
///   <see cref="LockUtility.PawnCanOpen(ThingWithComps, Pawn, LockData, System.Text.StringBuilder, bool, bool)" />)
///   is tracked the same way as one that slipped in. Its pass is always honoured, whatever the settings below: the
///   access ends on its own and would otherwise leave it shut in.
///   Each door has a setting per category: <see cref="LockState.LetTrappedOut" /> for everyone else (on by default)
///   and <see cref="LockState.LetTrappedHostilesOut" /> for pawns hostile to the door (off by default, so locked-in
///   raiders and manhunters stay locked in). Every pawn that slips in is tracked; its category is worked out again
///   each tick, since a pet can turn manhunter. <see cref="LockUtility" /> only honours a pass when the state the
///   pawn respects has the setting of its category on.
///   Passes are worked out in door ticks on the main thread, so every Multiplayer client gets the same ones. Path
///   finding reads them, possibly off the main thread, so every change swaps in a new list.
/// </summary>
public class ExitPasses
{
    private const int TrappedRefreshInterval = 250;

    /// <summary>
    ///   How long a pawn has to be shut in before it counts as trapped (about an hour of game time): a trader or
    ///   visitor who walks into a room whose door is locked behind them, or a room whose other door is about to open,
    ///   is not stuck yet, and should not react as if it were.
    /// </summary>
    private const int TrappedDelayTicks = 2500;

    /// <summary>Game tick a pawn was first found shut in, until it is free again. Not saved: loading restarts the wait.</summary>
    private readonly Dictionary<Pawn, int> shutInSince = [];

    private static readonly List<Pawn> NoPasses = [];

    private List<Slip> slips = [];
    private List<Pawn> trapped = NoPasses;
    private List<Pawn> friendlyPasses = NoPasses;
    private List<Pawn> hostilePasses = NoPasses;
    private List<Pawn> grantedPasses = NoPasses;

    /// <summary>Set after loading, so the first tick sorts the loaded passes into their categories.</summary>
    private bool dirty;

    public ExitPassKind PassFor(Pawn pawn)
    {
        if (grantedPasses.Contains(pawn))
        {
            return ExitPassKind.Granted;
        }

        if (friendlyPasses.Contains(pawn))
        {
            return ExitPassKind.Friendly;
        }

        return hostilePasses.Contains(pawn) ? ExitPassKind.Hostile : ExitPassKind.None;
    }

    internal void Tick(ThingWithComps door)
    {
        if (!door.Spawned || door.Map is not { } map)
        {
            return;
        }

        var data = LockUtility.GetData(door);
        if (data is null)
        {
            Clear(map);
            return;
        }

        // Pawns let in for a while are tracked either way; the rest only when the door lets trapped pawns out.
        var letOut = AnyLetOut(data.CurrentState) || AnyLetOut(data.WantedState);
        var changed = dirty;
        if (!letOut)
        {
            changed |= slips.Any(slip => slip is { Granted: false, Crossed: true });
            slips.RemoveAll(slip => !slip.Granted);
            if (trapped.Count > 0)
            {
                trapped = NoPasses;
                changed = true;
            }

            shutInSince.Clear();
        }

        if (slips.Count > 0 || door is not Building_Door { Open: false })
        {
            changed |= TrackSlips(door, data, map, letOut);
        }

        // Also right after loading, which starts the wait of pawns already shut in.
        if (letOut && (dirty || door.IsHashIntervalTick(TrappedRefreshInterval)))
        {
            changed |= RefreshTrapped(door, data, map);
        }

        dirty = false;

        // With passes out, sort them again every tick: hostility changes without telling the door.
        if (!changed && friendlyPasses.Count == 0 && hostilePasses.Count == 0 && grantedPasses.Count == 0)
        {
            return;
        }

        var granted = new List<Pawn>();
        foreach (var slip in slips)
        {
            if (slip is { Crossed: true, Granted: true, Pawn: { } pawn } && !granted.Contains(pawn))
            {
                granted.Add(pawn);
            }
        }

        var friendly = new List<Pawn>();
        var hostile = new List<Pawn>();
        foreach (var pawn in slips.Where(slip => slip is { Crossed: true, Granted: false, Pawn: not null })
                     .Select(slip => slip.Pawn!).Concat(trapped).Distinct())
        {
            if (!granted.Contains(pawn))
            {
                (pawn.HostileTo(door) ? hostile : friendly).Add(pawn);
            }
        }

        if (LockUtility.Equals(friendlyPasses, friendly) && LockUtility.Equals(hostilePasses, hostile) &&
            LockUtility.Equals(grantedPasses, granted))
        {
            return;
        }

        friendlyPasses = friendly.Count == 0 ? NoPasses : friendly;
        hostilePasses = hostile.Count == 0 ? NoPasses : hostile;
        grantedPasses = granted.Count == 0 ? NoPasses : granted;
        map.reachability.ClearCache();
    }

    private static bool AnyLetOut(LockState state)
    {
        return state.LetTrappedOut || state.LetTrappedHostilesOut;
    }

    /// <summary>Forgets every pass, for a door that lost its lock data.</summary>
    private void Clear(Map map)
    {
        if (slips.Count == 0 && trapped.Count == 0 && friendlyPasses.Count == 0 && hostilePasses.Count == 0 &&
            grantedPasses.Count == 0)
        {
            return;
        }

        slips.Clear();
        shutInSince.Clear();
        trapped = NoPasses;
        friendlyPasses = NoPasses;
        hostilePasses = NoPasses;
        grantedPasses = NoPasses;
        map.reachability.ClearCache();
    }

    #region Slipped in

    /// <summary>
    ///   A pawn is recorded while it steps into the door, when the side it comes from is still known. It holds a
    ///   pass from the moment it stands in the doorway for as long as it stays in the room it got into: it loses the
    ///   pass once it is back where it came from, or has left that room another way.
    /// </summary>
    private bool TrackSlips(ThingWithComps door, LockData data, Map map, bool letOut)
    {
        var changed = false;
        var rect = door.OccupiedRect();

        // Things that stand in the doorway or are about to step into it. Diagonal steps into a door are not
        // allowed, but the expanded rect is the simplest way to get every cell next to a door of any size.
        foreach (var cell in rect.ExpandedBy(1).Cells)
        {
            if (!cell.InBounds(map))
            {
                continue;
            }

            foreach (var thing in cell.GetThingList(map))
            {
                if (thing is not Pawn pawn || !CanHoldPass(pawn) || !IsEntering(pawn, rect) ||
                    slips.Any(slip => slip.Pawn == pawn) ||
                    LockUtility.PawnCanOpen(door, pawn, data, null, useExitPasses: false, useTemporaryAccess: false) ||
                    LockUtility.KeepsRoamerIn(door, pawn, LockUtility.GetRespectedState(door, pawn, data)))
                {
                    continue;
                }

                // Let in for a while, or slipping through while the door stands open for someone else.
                var granted = LockUtility.PawnCanOpen(door, pawn, data, null, useExitPasses: false);
                if (!granted && !letOut)
                {
                    continue;
                }

                slips.Add(new Slip
                {
                    Pawn = pawn, Origin = RoomCellBehind(pawn.Position, pawn.pather.nextCell, map), Granted = granted
                });
            }
        }

        for (var i = slips.Count - 1; i >= 0; i--)
        {
            var slip = slips[i];
            var pawn = slip.Pawn;
            if (pawn is null || !pawn.Spawned || pawn.Map != map || !CanHoldPass(pawn))
            {
                changed |= slip.Crossed;
                slips.RemoveAt(i);
                continue;
            }

            if (rect.Contains(pawn.Position))
            {
                changed |= !slip.Crossed;
                slip.Crossed = true;
                continue;
            }

            if (!slip.Crossed)
            {
                // Turned away before reaching the door.
                if (!IsEntering(pawn, rect))
                {
                    slips.RemoveAt(i);
                }

                continue;
            }

            // On the way through another door, say the second door of an airlock: nothing to decide yet.
            var room = pawn.GetRoom();
            if (room is null || room.IsDoorway)
            {
                continue;
            }

            if (!slip.Inside.IsValid)
            {
                // First step past the door: the pawn either turned back or is now in the room it slipped into.
                if (room == RoomAt(slip.Origin, map))
                {
                    changed = true;
                    slips.RemoveAt(i);
                }
                else
                {
                    slip.Inside = pawn.Position;
                }

                continue;
            }

            if (room != RoomAt(slip.Inside, map))
            {
                changed = true;
                slips.RemoveAt(i);
            }
        }

        return changed;
    }

    private static Room? RoomAt(IntVec3 cell, Map map)
    {
        return cell.InBounds(map) ? cell.GetRoom(map) : null;
    }

    /// <summary>
    ///   The cell the pawn comes from, or when that is the doorway of another door right behind this one, the first
    ///   cell past that door, so the side it came from is a real room.
    /// </summary>
    private static IntVec3 RoomCellBehind(IntVec3 from, IntVec3 doorCell, Map map)
    {
        var step = from - doorCell;
        var cell = from;
        for (var i = 0; i < 3 && RoomAt(cell, map) is { IsDoorway: true }; i++)
        {
            cell += step;
        }

        return cell;
    }

    private static bool IsEntering(Pawn pawn, CellRect doorRect)
    {
        return !doorRect.Contains(pawn.Position) && pawn.pather is { Moving: true } pather &&
               doorRect.Contains(pather.nextCell);
    }

    #endregion

    #region Trapped

    private bool RefreshTrapped(ThingWithComps door, LockData data, Map map)
    {
        var rect = door.OccupiedRect();
        var doorRooms = AdjacentRooms(door, map);
        var result = new List<Pawn>();
        var now = Find.TickManager.TicksGame;
        var shutIn = new List<Pawn>();
        if (doorRooms.Count > 0)
        {
            foreach (var pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (!CanHoldPass(pawn) || pawn.IsSlave)
                {
                    continue;
                }

                // Halfway through the door: keep the pass it is using.
                if (rect.Contains(pawn.Position))
                {
                    if (trapped.Contains(pawn))
                    {
                        result.Add(pawn);
                        shutIn.Add(pawn);
                    }

                    continue;
                }

                var room = pawn.GetRoom();
                if (room is null || !doorRooms.Contains(room) || IsPennedOnPurpose(door, pawn) ||
                    (pawn.IsPrisoner && !IsInForeignCell(pawn, room)) || CanLeave(room, pawn))
                {
                    continue;
                }

                shutIn.Add(pawn);
                if (!shutInSince.TryGetValue(pawn, out var since))
                {
                    shutInSince[pawn] = since = now;
                }

                // Only a pawn that stays shut in for a while is trapped; most are just waiting for a door.
                if (now - since >= TrappedDelayTicks)
                {
                    result.Add(pawn);
                }
            }
        }

        foreach (var pawn in shutInSince.Keys.Where(pawn => !shutIn.Contains(pawn)).ToList())
        {
            shutInSince.Remove(pawn);
        }

        if (LockUtility.Equals(trapped, result))
        {
            return false;
        }

        trapped = result.Count == 0 ? NoPasses : result;
        return true;
    }

    /// <summary>
    ///   Whether a prisoner is in a cell that belongs to someone else: the room of its own bed is its cell, and
    ///   without a bed, a room with a bed claimed by another prisoner is not. A prisoner shut in its own cell, or in a
    ///   room nobody claimed, is locked in on purpose and gets no pass.
    /// </summary>
    private static bool IsInForeignCell(Pawn prisoner, Room room)
    {
        if (prisoner.ownership?.OwnedBed is { Spawned: true } own)
        {
            return own.GetRoom() != room;
        }

        foreach (var bed in room.ContainedBeds)
        {
            foreach (var owner in bed.OwnersForReading)
            {
                if (owner is not null && owner != prisoner && owner.IsPrisoner)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>A roamer that this door's animal rules keep in, the way a fence gate would.</summary>
    private static bool IsPennedOnPurpose(ThingWithComps door, Pawn pawn)
    {
        return LockUtility.KeepsRoamerIn(door, pawn, LockUtility.GetRespectedState(door, pawn));
    }

    /// <summary>The rooms next to the door a pawn can be trapped in. Outdoors always has another way out.</summary>
    private static List<Room> AdjacentRooms(ThingWithComps door, Map map)
    {
        var rooms = new List<Room>();
        foreach (var cell in GenAdj.CellsAdjacentCardinal(door))
        {
            if (cell.InBounds(map) && cell.GetRoom(map) is { TouchesMapEdge: false, IsDoorway: false } room &&
                !rooms.Contains(room))
            {
                rooms.Add(room);
            }
        }

        return rooms;
    }

    /// <summary>True when one of the room's doors lets the pawn through without an exit pass.</summary>
    private static bool CanLeave(Room room, Pawn pawn)
    {
        foreach (var region in room.Regions)
        {
            foreach (var neighbor in region.Neighbors)
            {
                if (neighbor.door is { } door && (door.FreePassage || CanOpenWithoutPass(door, pawn)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool CanOpenWithoutPass(Building_Door door, Pawn pawn)
    {
        var data = LockUtility.GetData(door);
        return data is null
            ? door.PawnCanOpen(pawn)
            : LockUtility.PawnCanOpen(door, pawn, data, null, useExitPasses: false);
    }

    #endregion

    /// <summary>Anyone alive is tracked; whether a pass counts is decided by its category, see the class remarks.</summary>
    private static bool CanHoldPass(Pawn pawn)
    {
        return !pawn.Dead;
    }

    public void ExposeData()
    {
        // Only pawns still on this map: a pass for anyone else is dropped on the next tick anyway.
        var toSave = Scribe.mode == LoadSaveMode.Saving
            ? slips.Where(slip => slip.Pawn is { Spawned: true, Destroyed: false }).ToList()
            : slips;
        Scribe_Collections.Look(ref toSave, ScribePrefix.Locks + "SlippedPawns", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            return;
        }

        slips = toSave ?? [];
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            slips.RemoveAll(slip => slip.Pawn is null);
            dirty = true;
        }
    }

    internal sealed class Slip : IExposable
    {
        public Pawn? Pawn;

        /// <summary>A cell of the room the pawn stepped into the door from.</summary>
        public IntVec3 Origin;

        /// <summary>Set once the pawn stood in the doorway; only then does it hold a pass.</summary>
        public bool Crossed;

        /// <summary>A cell of the room the pawn got into, set on its first step past the door.</summary>
        public IntVec3 Inside = IntVec3.Invalid;

        /// <summary>Let in by access that ends on its own; see <see cref="ExitPassKind.Granted" />.</summary>
        public bool Granted;

        public void ExposeData()
        {
            Scribe_References.Look(ref Pawn, "pawn");
            Scribe_Values.Look(ref Origin, "origin");
            Scribe_Values.Look(ref Crossed, "crossed");
            Scribe_Values.Look(ref Inside, "inside", IntVec3.Invalid);
            Scribe_Values.Look(ref Granted, "granted");
        }
    }
}
