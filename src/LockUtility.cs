using System.Text;
using Locks.Options;
using Verse.AI.Group;

namespace Locks;

public static class LockUtility
{
    private const float MaxPetSize = 0.86f;

    /// <summary>Read-only settings used for doors that have no lock component. Never modify it.</summary>
    private static readonly LockData DefaultData = new();

    private static DesignationDef? designationDef;
    private static JobDef? jobDef;
    private static WorkGiverDef? workGiverDef;
    private static MechsCompatibilityDef? mechsCompatibilityDef;
    private static MechCompatibleFleshTypeDef? fleshForMechsFromOtherMods;

    public static DesignationDef DesDef =>
        designationDef ??= DefDatabase<DesignationDef>.GetNamed("Locks_Flick");

    public static JobDef JobDef => jobDef ??= DefDatabase<JobDef>.GetNamed("Locks_Flick");

    /// <summary>The work type of the lock job; null when its work giver is missing.</summary>
    public static WorkTypeDef? WorkType =>
        workGiverDef?.workType ??
        (workGiverDef = DefDatabase<WorkGiverDef>.GetNamedSilentFail("Locks_Flick"))?.workType;

    private static MechsCompatibilityDef? MechsCompatibilityDef =>
        mechsCompatibilityDef ??= DefDatabase<MechsCompatibilityDef>.GetNamedSilentFail("Locks_MechsCompatibility");

    private static MechCompatibleFleshTypeDef? CompatibleMechsFleshFromMods =>
        fleshForMechsFromOtherMods ??= DefDatabase<MechCompatibleFleshTypeDef>.GetNamedSilentFail("Locks_MechsFleshTypeCompatibility");

    /// <summary>Every mechanoid kind a door can be configured for: vanilla, modded and compatibility-listed ones.</summary>
    public static List<PawnKindDef> MechKinds()
    {
        var mechs = DefDatabase<PawnKindDef>.AllDefs
            .Where(def => def.race?.race is not null && IsMechanoid(def.race.race));

        var fromMods = MechsCompatibilityDef?.mechsFromMods?.OfType<PawnKindDef>() ??
                       [];

        return [.. mechs.Concat(fromMods).Distinct().OrderBy(def => def.label ?? def.defName)];
    }

#if RW_1_4_OR_GREATER
    public static bool BiotechActive => ModsConfig.BiotechActive;
#else
        public static bool BiotechActive => false;
#endif

#if RW_1_5_OR_GREATER
    public static bool AnomalyActive => ModsConfig.AnomalyActive;
#else
        public static bool AnomalyActive => false;
#endif

    public static LockData? GetData(ThingWithComps? door)
    {
        return door?.GetComp<CompLock>()?.LockData;
    }

    public static bool HasLock(Thing? thing)
    {
        return thing is ThingWithComps door && door.GetComp<CompLock>() is not null;
    }

    #region Door access

    /// <summary>Entry point used by transpilers of modded doors (e.g. SoS2 airlocks).</summary>
    public static bool PawnCanOpen(ThingWithComps? door, Pawn? pawn)
    {
        return PawnCanOpen(door, pawn, GetData(door) ?? DefaultData, null);
    }

    public static bool PawnCanOpenLogged(ThingWithComps door, Pawn p, StringBuilder? builder = null)
    {
        return PawnCanOpen(door, p, GetData(door) ?? DefaultData, builder);
    }

    // Note: this runs from path finding jobs too, which may be off the main thread. It must only read state.
    // useExitPasses: false ignores the exit passes of ExitPasses, which are worked out from this very check.
    // useTemporaryAccess: false ignores access that ends on its own (drafted, emergency, ordered work, player orders), so ExitPasses
    // can tell who only got in thanks to it.
    internal static bool PawnCanOpen(ThingWithComps? door, Pawn? pawn, LockData data, StringBuilder? builder,
        bool useExitPasses = true, bool useTemporaryAccess = true)
    {
        if (door is null || pawn is null)
        {
            return false;
        }

#if RW_1_6_OR_GREATER
        if (!pawn.CanOpenDoors)
        {
            builder?.AppendLine("Pawn can't open doors (pawn kind or mutant rule)");
            return false;
        }
#elif RW_1_5_OR_GREATER
            if (ModsConfig.AnomalyActive && pawn.IsMutant && !pawn.mutant.Def.canOpenDoors)
            {
                builder?.AppendLine("Anomaly mutant should not open doors");
                return false;
            }
#endif

        var lordJob = pawn.GetLord()?.LordJob;
        var canOpenAnyDoor = lordJob?.CanOpenAnyDoor(pawn) ?? false;
        var releasedGuest = pawn.guest?.Released ?? false;

        if (canOpenAnyDoor || releasedGuest)
        {
            builder?.AppendLine(
                $"Special rule. LordJob open any door: {canOpenAnyDoor}, released guest: {releasedGuest}. LordJob: {lordJob?.GetType().Name}");
            return true;
        }

#if RW_1_6_OR_GREATER
        if (pawn.kindDef is not null && pawn.kindDef.canOpenAnyDoor)
        {
            builder?.AppendLine("Pawn kind can open any door");
            return true;
        }

        if (WildManUtility.WildManShouldReachOutsideNow(pawn))
        {
            builder?.AppendLine("Wild man trying to reach outside");
            return true;
        }
#endif

        if (door.Faction is null)
        {
#if RW_1_5_OR_GREATER
            builder?.AppendLine(
                $"Door without faction. Returning pawn RaceProps: {pawn.RaceProps?.canOpenFactionlessDoors}");
            return pawn.RaceProps?.canOpenFactionlessDoors ?? false;
#else
                builder?.AppendLine("Door without faction. Anyone can open it");
                return true;
#endif
        }

        if ((door.Map?.Parent?.doorsAlwaysOpenForPlayerPawns ?? false) && pawn.Faction == Faction.OfPlayer &&
            door.Faction != Faction.OfPlayer)
        {
            builder?.AppendLine("Map lets player pawns open all foreign doors");
            return true;
        }

        var respectedState = GetRespectedState(door, pawn, data);

        // Got in while the door stood open for someone else (or an animal sent out of a room it can't leave).
        var comp = door.GetComp<CompLock>();
        var exitPass = useExitPasses ? comp?.ExitPasses.PassFor(pawn) ?? ExitPassKind.None : ExitPassKind.None;

        // Pen animals stay on the side of the pen they are on, as with vanilla gates. A pass would let a roamer that
        // followed someone through the open gate (a Giddy-up mount waiting for its rider) open it again, and every
        // penned animal could walk out while it stands open.
        if (exitPass != ExitPassKind.None && KeepsRoamerIn(door, pawn, respectedState))
        {
            builder?.AppendLine($"Exit pass ({exitPass}) ignored: the door's animal rules keep this roamer in");
            exitPass = ExitPassKind.None;
        }

        // Let in by temporary access that has since ended: the way back out stays open, whatever the settings.
        if (exitPass == ExitPassKind.Granted)
        {
            builder?.AppendLine("Pawn was let in by temporary access and may go back out");
            return true;
        }

        if ((exitPass == ExitPassKind.Friendly && respectedState.LetTrappedOut) ||
            (exitPass == ExitPassKind.Hostile && respectedState.LetTrappedHostilesOut))
        {
            builder?.AppendLine($"Pawn has an exit pass for this door ({exitPass})");
            return true;
        }

        if (useTemporaryAccess && respectedState.DraftedIgnoreLock && pawn.Drafted && pawn.Faction is not null &&
            pawn.Faction == door.Faction)
        {
            builder?.AppendLine("Drafted pawn of the door's faction ignores the lock");
            return true;
        }

        // A fire or someone to rescue behind the door: the colony's own people may go in.
        if (useTemporaryAccess && respectedState.EmergencyAccess && (comp?.Emergency.Active ?? false) &&
            EmergencyAccess.IsResponder(door, pawn, respectedState, builder))
        {
            builder?.AppendLine("Emergency in a room next to the door, pawn may respond");
            return true;
        }

        // Ordered work behind the door: the workers who do it may go in.
        if (useTemporaryAccess && respectedState.AllowDesignatedWork && comp is not null && comp.DesignatedWork.Active &&
            DesignatedWork.IsWorker(door, pawn, respectedState, builder) && comp.DesignatedWork.WantsWorker(pawn))
        {
            builder?.AppendLine("Ordered work in a room next to the door, pawn does that work");
            return true;
        }

        // A direct order from the player is ordered work too.
        if (useTemporaryAccess && respectedState.AllowDesignatedWork && PlayerOrders.IsOrdered(pawn) &&
            DesignatedWork.IsWorker(door, pawn, respectedState, builder))
        {
            builder?.AppendLine("Pawn is following a direct order from the player");
            return true;
        }

        if (pawn.RaceProps is not RaceProperties properties)
        {
            builder?.AppendLine("Pawn doesn't have RaceProps set");
            return HandleAnomalies(pawn, builder);
        }

        if (properties.Humanlike)
        {
            builder?.AppendLine("Pawn recognized as Humanlike");
            if (!respectedState.Locked)
            {
                builder?.AppendLine("Door is unlocked");
                return true;
            }

            return HandleHumanoids(door, pawn, data, respectedState, builder);
        }

        if (properties.Animal)
        {
            builder?.AppendLine("Pawn recognized as Animal");
            return HandleAnimals(door, pawn, data, respectedState, builder);
        }

        if (IsMechanoid(properties))
        {
            builder?.AppendLine("Pawn recognized as Mechanoid");
            if (!respectedState.Locked)
            {
                builder?.AppendLine("Door is unlocked");
                return true;
            }

            return HandleMechanoid(door, pawn, data, respectedState, builder);
        }

        builder?.AppendLine("Pawn doesn't match any type.");
        return HandleAnomalies(pawn, builder);
    }

    private static bool IsMechanoid(RaceProperties properties)
    {
        if (properties.IsMechanoid)
        {
            return true;
        }

        var flesh = properties.FleshType?.defName;
        return flesh is not null && (CompatibleMechsFleshFromMods?.fleshFromMods?.Contains(flesh) ?? false);
    }

    public static LockState GetRespectedState(ThingWithComps door, Pawn p)
    {
        return GetRespectedState(door, p, GetData(door) ?? DefaultData);
    }

    /// <summary>
    ///   Members and friends of the door's faction already follow the new (wanted) rules. Prisoners, enemies and
    ///   pawns in a mental state only care about the physical lock, which changes once a colonist flicks it.
    /// </summary>
    internal static LockState GetRespectedState(ThingWithComps door, Pawn p, LockData data)
    {
        if (p.IsPrisoner || door.Faction.HostileTo(p.Faction) || p.InMentalState)
            return data.CurrentState;
        return data.WantedState;
    }

    private static bool HandleAnomalies(Pawn p, StringBuilder? builder)
    {
#if RW_1_5_OR_GREATER
        if (ModsConfig.AnomalyActive)
        {
            var mutantOpensAny = p.IsMutant && p.mutant.Def.canOpenAnyDoor;
            var revenant = p.kindDef == PawnKindDefOf.Revenant;
            builder?.AppendLine(
                $"Anomalies check. IgnoreLock: {LocksSettings.anomaliesIgnoreLocks}, pawn is revenant: {revenant}, mutant can open any door: {mutantOpensAny}");
            return LocksSettings.anomaliesIgnoreLocks && (mutantOpensAny || revenant);
        }
#endif

        builder?.AppendLine("Anomaly is not active");
        return false;
    }

    private static bool HandleMechanoid(ThingWithComps door, Pawn pawn, LockData data, LockState respectedState,
        StringBuilder? builder)
    {
        if (pawn.Faction.HostileTo(door.Faction))
        {
            builder?.AppendLine("Pawn is hostile");
            return false;
        }

        if (respectedState.Mode == LockMode.Colony && pawn.Faction is not null && pawn.Faction != door.Faction)
        {
            builder?.AppendLine("Colony only: mechs of other factions are not allowed");
            return false;
        }

        if (respectedState.MechanoidDoor.Any)
        {
            builder?.AppendLine("Any mech allowed");
            return true;
        }

        if (respectedState.MechanoidDoor.OnlyMechanitorsMechs)
        {
#if RW_1_4_OR_GREATER
            var overseer = pawn.GetOverseer();
            builder?.AppendLine($"Checking if overseer ({overseer?.LabelShort ?? "none"}) may use this door.");
            return overseer is not null && respectedState.ColonistDoor.IsAllowed(overseer, data.RoomOwners);
#else
                return false;
#endif
        }

        builder?.AppendLine("Checking allowed mechs pool.");
        return pawn.kindDef is not null &&
               (respectedState.MechanoidDoor.AllowedMechanoids?.Contains(pawn.kindDef.defName) ?? false);
    }

    private static bool HandleAnimals(ThingWithComps door, Pawn pawn, LockData data, LockState respectedState,
        StringBuilder? builder)
    {
        if (pawn.Faction.HostileTo(door.Faction))
        {
            builder?.AppendLine("Animal is hostile");
            return false;
        }

        // A roped animal goes wherever the pawn leading it is allowed to go.
        var roper = pawn.roping?.RopedByPawn;
        if (roper is not null && roper != pawn && PawnCanOpen(door, roper, data, null))
        {
            builder?.AppendLine($"Animal is roped by {roper.LabelShort}, who can use the door");
            return true;
        }

        // So does a ridden animal (Giddy-up). It is carried along a step behind its rider, so it is often the only
        // one standing in the doorway. If it couldn't open the door, a pen gate would count as left open while it
        // stands there: the pen counts as open, and an animal led in is let go outside the gate.
        if (GiddyUp.RiderOf(pawn) is { } rider && PawnCanOpen(door, rider, data, null))
        {
            builder?.AppendLine($"Animal is ridden by {rider.LabelShort}, who can use the door");
            return true;
        }

        if (!respectedState.AnimalDoor.Allowed)
        {
            builder?.AppendLine("Animals not allowed");
            return false;
        }

        if (respectedState.AnimalDoor.PensDoor && IsFenceBlocked(pawn) && !(door.def.building?.roamerCanOpen ?? false))
        {
            builder?.AppendLine("Pen animal should not leave the pen. Checking LordJob configuration");
            return pawn.GetLord()?.LordJob is LordJob_TradeWithColony;
        }

        if (respectedState.AnimalDoor.OnlyPets)
        {
            var isPet = pawn.Faction is not null && pawn.Faction == door.Faction &&
                        pawn.RaceProps.baseBodySize <= MaxPetSize;
            builder?.AppendLine($"Pet door. Animal is a pet of door's faction: {isPet}");
            return isPet;
        }

        if (pawn.Faction is null)
        {
            builder?.AppendLine("Animal without faction. Return false");
            return false;
        }

        if (respectedState.Locked && respectedState.Mode == LockMode.Colony && pawn.Faction != door.Faction)
        {
            builder?.AppendLine("No allies allowed");
            return false;
        }

        builder?.AppendLine("No rules matching here. Return true.");
        return true;
    }

    /// <summary>
    ///   Whether a cell next to <paramref name="door" /> lies in an enclosed animal pen. A door that pen animals can't
    ///   open is not part of the pen itself, so the cells beside it are checked.
    /// </summary>
    internal static bool LeadsToPen(Thing door)
    {
        var map = door.Map;
        if (map is null || map.listerBuildings.allBuildingsAnimalPenMarkers.Count == 0)
        {
            return false;
        }

        var pens = map.listerBuildings.allBuildingsAnimalPenMarkers
            .Select(marker => marker.TryGetComp<CompAnimalPenMarker>()?.PenState)
            .Where(state => state is { Enclosed: true })
            .ToList();
        if (pens.Count == 0)
        {
            return false;
        }

        foreach (var cell in GenAdj.CellsAdjacentCardinal(door))
        {
            var region = cell.InBounds(map) ? cell.GetRegion(map) : null;
            if (region is not null && pens.Any(state => state!.ContainsConnectedRegion(region)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a room next to <paramref name="door" /> is a bedroom or a barracks.</summary>
    internal static bool LeadsToBedroom(Thing door)
    {
        return LeadsToRoomWithRole(door, RoomRoleDefOf.Bedroom, RoomRoleDefOf.Barracks);
    }

    /// <summary>Whether a room next to <paramref name="door" /> is a storeroom. Never true in 1.3, which has none.</summary>
    internal static bool LeadsToStoreroom(Thing door)
    {
        return LeadsToRoomWithRole(door, DefDatabase<RoomRoleDef>.GetNamedSilentFail("Storeroom"));
    }

    /// <summary>
    ///   Whether a room next to <paramref name="door" />, other than the door's own and not outdoors, has one of
    ///   <paramref name="roles" />. Null roles (missing in this game version) never match.
    /// </summary>
    private static bool LeadsToRoomWithRole(Thing door, params RoomRoleDef?[] roles)
    {
        var map = door.Map;
        if (map is null)
        {
            return false;
        }

        var doorRoom = door.GetRoom();
        foreach (var cell in GenAdj.CellsAdjacentCardinal(door))
        {
            var room = cell.InBounds(map) ? cell.GetRoom(map) : null;
            if (room is not null && room != doorRoom && !room.TouchesMapEdge && room.Role is not null && roles.Contains(room.Role))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///   Whether the animal rules of <paramref name="state" /> keep <paramref name="pawn" />, a roamer, from opening
    ///   the door: the pens rule, or no animals at all. Vanilla doors never open for an unroped roamer, so such a door
    ///   keeps it in (or out) on purpose and no exit pass may undo that. Pets and other animals are not affected.
    /// </summary>
    internal static bool KeepsRoamerIn(ThingWithComps door, Pawn pawn, LockState state)
    {
        if (!(pawn.RaceProps?.Animal ?? false) || !IsFenceBlocked(pawn))
        {
            return false;
        }

        return !state.AnimalDoor.Allowed ||
               (state.AnimalDoor.PensDoor && !(door.def.building?.roamerCanOpen ?? false));
    }

    internal static bool IsFenceBlocked(Pawn pawn)
    {
#if RW_1_6_OR_GREATER
        return pawn.FenceBlocked;
#else
            return pawn.RaceProps.FenceBlocked;
#endif
    }

    private static bool HandleHumanoids(ThingWithComps door, Pawn pawn, LockData data, LockState respectedState,
        StringBuilder? builder)
    {
        // Before the hostility check: most prisoners belong to a hostile faction.
        if (pawn.IsPrisonerOf(door.Faction))
        {
            if (IsChildLocked(respectedState.PrisonerDoor, pawn, builder))
            {
                return false;
            }

            builder?.AppendLine("Checking if prisoner can use door");
            LogRoomOwners(respectedState.PrisonerDoor, data, builder);
            return respectedState.PrisonerDoor.IsAllowed(pawn, data.RoomOwners);
        }

        if (pawn.Faction.HostileTo(door.Faction))
        {
            builder?.AppendLine("Pawn is hostile");
            return false;
        }

        if (pawn.Faction == door.Faction && HandleThatSameFaction(door, pawn, data, respectedState, builder, out var result))
        {
            return result;
        }

        if (respectedState.Mode == LockMode.Allies)
        {
            builder?.AppendLine("Checking allies mode");
            if (pawn.IsWildMan())
            {
                builder?.AppendLine("Deny wild man");
                return false;
            }

            if (pawn.HostFaction is null)
            {
                builder?.AppendLine("Pawn is freeman");
                return true;
            }

            if (!pawn.IsPrisonerOf(door.Faction) && pawn.HostFaction == door.Faction)
            {
                builder?.AppendLine("Pawn is guest of faction");
                return true;
            }
        }

        builder?.AppendLine("No other options for Humanoids");
        return false;
    }

    private static bool HandleThatSameFaction(ThingWithComps door, Pawn pawn, LockData data,
        LockState respectedState, StringBuilder? builder, out bool result)
    {
        builder?.AppendLine("Pawn and door share faction");
        builder?.AppendLine("Checking rules for free pawns");
        if (pawn.IsFreeNonSlaveColonist)
        {
            if (IsChildLocked(respectedState.ColonistDoor, pawn, builder))
            {
                result = false;
                return true;
            }

            builder?.AppendLine("Checking if colonist can use door");
            LogRoomOwners(respectedState.ColonistDoor, data, builder);
            result = respectedState.ColonistDoor.IsAllowed(pawn, data.RoomOwners);
            return true;
        }

        builder?.AppendLine("Checking rules for slaves");
        if (pawn.IsSlave)
        {
            if (IsChildLocked(respectedState.SlaveAllowed, pawn, builder))
            {
                result = false;
                return true;
            }

            builder?.AppendLine("Checking if slave can use door");
            LogRoomOwners(respectedState.SlaveAllowed, data, builder);
            result = respectedState.SlaveAllowed.IsAllowed(pawn, data.RoomOwners);
            return true;
        }

        if ((door.Map?.Parent?.doorsAlwaysOpenForPlayerPawns ?? false) && !pawn.IsPrisonerOfColony)
        {
            builder?.AppendLine("Free colonist with doorsAlwaysOpenForPlayerPawns");
            result = true;
            return true;
        }

#if RW_1_5_OR_GREATER
        if (pawn.IsMutant)
        {
            builder?.AppendLine("Mutant can open door");
            result = true;
            return true;
        }
#endif

        result = false;
        return false;
    }

    internal static bool IsChildLocked(DoorAllowed allowed, Pawn pawn, StringBuilder? builder)
    {
        if (!allowed.ChildLock || pawn.ageTracker is null ||
            pawn.ageTracker.AgeBiologicalYears >= LocksSettings.childLockAge)
        {
            return false;
        }

        builder?.AppendLine("Child lock rule triggered");
        return true;
    }

    private static void LogRoomOwners(DoorAllowed allowed, LockData data, StringBuilder? builder)
    {
        if (builder is not null && allowed.RoomOwners)
        {
            var names = string.Join(", ", data.RoomOwners.Select(owner => owner?.LabelShort ?? "null"));
            builder.AppendLine($"Room owners allowed: [{names}]");
        }
    }

    private static bool IsPrisonerOf(this Pawn pawn, Faction faction)
    {
        return pawn.IsPrisoner && pawn.HostFaction == faction;
    }

    #endregion

    #region Room owners

    private const int RoomOwnersRefreshInterval = 250;

    /// <summary>
    ///   Owners of the beds in the rooms next to the door: the people who sleep in the bedrooms or barracks the
    ///   door leads to. Reads rooms, so call it on the main thread only.
    /// </summary>
    public static List<Pawn> AdjacentRoomOwners(Thing? door)
    {
        var owners = new List<Pawn>();
        if (door is null || !door.Spawned || door.Map is not { } map)
        {
            return owners;
        }

        var doorRoom = door.GetRoom();
        var rooms = new List<Room>();
        foreach (var cell in GenAdj.CellsAdjacentCardinal(door))
        {
            if (!cell.InBounds(map))
            {
                continue;
            }

            var room = cell.GetRoom(map);
            if (room is not null && room != doorRoom && !rooms.Contains(room))
            {
                rooms.Add(room);
            }
        }

        foreach (var room in rooms)
        {
            // Outdoors is not a room anyone owns. Room.Owners is not used: it ignores a barracks with more
            // than one owned bed, but every sleeper there should get in.
            if (room.TouchesMapEdge || room.IsHuge || room.IsDoorway)
            {
                continue;
            }

            foreach (var bed in room.ContainedBeds)
            {
                if (!(bed.def.building?.bed_humanlike ?? false))
                {
                    continue;
                }

                foreach (var owner in bed.OwnersForReading)
                {
                    if (owner is not null && !owners.Contains(owner))
                    {
                        owners.Add(owner);
                    }
                }
            }
        }

        return owners;
    }

    /// <summary>
    ///   Rebuilds the door's cached room owners when its lock uses them and the refresh is due (or
    ///   <paramref name="force" /> is set). Runs from ticks and synced changes only, so every Multiplayer client
    ///   gets the same result.
    /// </summary>
    internal static void RefreshRoomOwners(ThingWithComps door, bool force)
    {
        var data = GetData(door);
        if (data is null || door.Map is null)
        {
            return;
        }

        var now = Find.TickManager.TicksGame;
        if (!force && data.NextRoomOwnersRefresh >= 0 && now < data.NextRoomOwnersRefresh)
        {
            return;
        }

        data.NextRoomOwnersRefresh = now + RoomOwnersRefreshInterval;
        var owners = data.UsesRoomOwners ? AdjacentRoomOwners(door) : null;
        if (data.SetRoomOwners(owners) && data.UsesRoomOwners)
        {
            door.Map.reachability.ClearCache();
        }
    }

    #endregion

    #region State changes

    /// <summary>Colonists on <paramref name="map" /> that do the work of changing locks.</summary>
    public static IEnumerable<Pawn> LockWorkers(Map? map)
    {
        if (map is null)
        {
            return [];
        }

        var workType = WorkType;
        return map.mapPawns.FreeColonistsSpawned.Where(pawn =>
            pawn.workSettings is not null && (workType is null || pawn.workSettings.WorkIsActive(workType)));
    }

    /// <summary>
    ///   False when the door waits for a lock change that no colonist on its map is able to carry out, because
    ///   none of them holds a key or none of them does the work.
    /// </summary>
    public static bool AnyoneCanApplyChange(ThingWithComps door)
    {
        var data = GetData(door);
        if (data is null || !door.Spawned)
        {
            return true;
        }

        return LockWorkers(door.Map).Any(data.CanChangeLocks);
    }

    /// <summary>Adds or removes the "change lock" designation and refreshes path finding.</summary>
    public static void UpdateLockDesignation(ThingWithComps? door)
    {
        if (door is null || !door.Spawned)
        {
            return;
        }

        var needChange = GetData(door)?.NeedChange ?? false;
        var designationManager = door.Map.designationManager;
        var designation = designationManager.DesignationOn(door, DesDef);
        if (needChange && designation is null)
        {
            designationManager.AddDesignation(new Designation(door, DesDef));
        }
        else if (!needChange && designation is not null)
        {
            designation.Delete();
        }

        RefreshRoomOwners(door, force: true);

        // Colonists respect the wanted state right away, so every edit can change who may pass.
        door.Map.reachability.ClearCache();
    }

    #endregion

    public static bool Equals<T>(List<T>? list1, List<T>? list2)
    {
        if (ReferenceEquals(list1, list2))
        {
            return true;
        }

        // null and empty lists mean the same thing
        if (list1 is null || list1.Count == 0)
        {
            return list2 is null || list2.Count == 0;
        }

        if (list2 is null || list1.Count != list2.Count)
        {
            return false;
        }

        return list1.All(list2.Contains) && list2.All(list1.Contains);
    }

    public static bool ShouldGizmoBeVisible(Thing? thing)
    {
        if (thing is null || thing.Faction != Faction.OfPlayer || !HasLock(thing))
        {
            return false;
        }

        return !thing.IsHackable() || thing.IsHacked();
    }
}