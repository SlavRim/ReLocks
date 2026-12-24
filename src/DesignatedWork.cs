using System.Text;

namespace Locks;

/// <summary>
///   Opens a locked door to the colony's workers while a room next to it has work the colony ordered: repairs,
///   broken-down machines, construction, and designations such as deconstruct, mine or cut. Only pawns that do that
///   kind of work get in, so a cook doesn't get into a bedroom because its door was ordered to be repaired. A patient
///   who needs tending, feeding or surgery counts as work for doctors, and a slave marked for imprisonment as work for
///   wardens (where the slave is, and rooms with a prison bed). Direct orders from the player count too, see
///   <see cref="PlayerOrders" />. Each door has a setting for it,
///   <see cref="LockState.AllowDesignatedWork" /> (on by default).
///   The work is worked out in door ticks on the main thread, so every Multiplayer client gets the same result.
///   Path finding reads it, possibly off the main thread, so every change swaps in a new list.
/// </summary>
public class DesignatedWork
{
    private const int RefreshInterval = 250;

    private static readonly List<WorkTypeDef> NoWork = [];

    /// <summary>Designations that are no work, only a note for the player.</summary>
    private static readonly HashSet<string> NotWork = ["Plan"];

    /// <summary>The work type of each known designation. For any other one, every worker may go in.</summary>
    private static readonly Dictionary<string, string> WorkTypeOfDesignation = new()
    {
        ["Deconstruct"] = "Construction",
        ["Uninstall"] = "Construction",
        ["SmoothFloor"] = "Construction",
        ["SmoothWall"] = "Construction",
        ["RemoveFloor"] = "Construction",
        ["RemoveBridge"] = "Construction",
        ["RemoveFoundation"] = "Construction",
        ["FillIn"] = "Construction",
        ["RemovePaintFloor"] = "Construction",
        ["RemovePaintBuilding"] = "Construction",
        ["PaintFloor"] = "Construction",
        ["PaintBuilding"] = "Construction",
        ["Mine"] = "Mining",
        ["MineVein"] = "Mining",
        ["CutPlant"] = "PlantCutting",
        ["HarvestPlant"] = "PlantCutting",
        ["ExtractTree"] = "PlantCutting",
        ["Haul"] = "Hauling",
        ["Strip"] = "Hauling",
        ["Hunt"] = "Hunting",
        ["Tame"] = "Handling",
        ["Slaughter"] = "Handling",
        ["ReleaseAnimalToWild"] = "Handling",
        ["Flick"] = "BasicWorker",
        ["Open"] = "BasicWorker",
        ["EjectFuel"] = "BasicWorker",
        ["ExtractSkull"] = "Doctor"
    };

    private List<WorkTypeDef> workTypes = NoWork;
    private bool anyWorker;

    /// <summary>Whether a room next to the door has ordered work, as of the last refresh.</summary>
    public bool Active => anyWorker || workTypes.Count > 0;

    /// <summary>Whether <paramref name="pawn" /> does any of the work waiting behind the door.</summary>
    public bool WantsWorker(Pawn pawn)
    {
        if (anyWorker)
        {
            return true;
        }

        var settings = pawn.workSettings;
        if (settings is null || !settings.EverWork)
        {
            return false;
        }

        var types = workTypes;
        for (var i = 0; i < types.Count; i++)
        {
            if (settings.WorkIsActive(types[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///   Whether <paramref name="pawn" /> is one of the colony's workers: a colonist, slave or mechanoid of the
    ///   door's faction that is in control of itself. The child lock of its group still applies.
    /// </summary>
    internal static bool IsWorker(ThingWithComps door, Pawn pawn, LockState respectedState, StringBuilder? builder)
    {
        if (EmergencyAccess.IsResponder(door, pawn, respectedState, builder))
        {
            return true;
        }

#if RW_1_4_OR_GREATER
        return pawn.IsColonyMech && pawn.Faction == door.Faction && !pawn.InMentalState;
#else
        return false;
#endif
    }

    internal void Tick(ThingWithComps door)
    {
        if (!door.Spawned || door.Map is not { } map)
        {
            return;
        }

        var data = LockUtility.GetData(door);
        // A door without a faction (an unclaimed ruin) has no workers, and its access ignores the lock anyway.
        var enabled = data is not null && door.Faction is not null &&
                      (data.WantedState.AllowDesignatedWork || data.CurrentState.AllowDesignatedWork);

        // Switching the setting off ends it right away; anything else waits for the next refresh.
        if (enabled && !door.IsHashIntervalTick(RefreshInterval))
        {
            return;
        }

        var types = new List<WorkTypeDef>();
        var any = false;
        if (enabled)
        {
            Collect(door, map, types, ref any);
        }

        if (any == anyWorker && LockUtility.Equals(types, workTypes))
        {
            return;
        }

        workTypes = types.Count == 0 ? NoWork : types;
        anyWorker = any;

        // Who may pass changed, so cached paths through the door are stale.
        map.reachability.ClearCache();
    }

    /// <summary>
    ///   Whether a doctor has work on <paramref name="pawn" />, by the same checks the vanilla work givers use: tending
    ///   (which a doctor can also be ordered to do), feeding a patient who can't eat alone, and surgery.
    /// </summary>
    private static bool NeedsDoctor(Pawn pawn)
    {
        if (pawn.Dead || pawn.health is null)
        {
            return false;
        }

        return HealthAIUtility.ShouldBeTendedNowByPlayer(pawn) ||
               (FeedPatientUtility.ShouldBeFed(pawn) && FeedPatientUtility.IsHungry(pawn)) ||
               (pawn.health.surgeryBills?.AnyShouldDoNow ?? false);
    }

    private static void Collect(ThingWithComps door, Map map, List<WorkTypeDef> types, ref bool any)
    {
        var rooms = EmergencyAccess.AdjacentRooms(door, map);
        if (rooms.Count == 0)
        {
            return;
        }

        bool InRooms(Thing thing)
        {
            return thing.Spawned && thing.Position.GetRoom(map) is { } room && rooms.Contains(room);
        }

        // Something to build or take apart that stands in a cell without a room (a conduit under a wall, a wall
        // itself): the builder works from the cells next to it, so a room next to those cells counts.
        bool InRoomsOrBeside(Thing thing)
        {
            if (!thing.Spawned)
            {
                return false;
            }

            foreach (var cell in thing.OccupiedRect())
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }

                if (cell.GetRoom(map) is { } room)
                {
                    if (rooms.Contains(room))
                    {
                        return true;
                    }

                    continue;
                }

                foreach (var next in GenAdj.CellsAdjacentCardinal(cell, Rot4.North, IntVec2.One))
                {
                    if (next.InBounds(map) && next.GetRoom(map) is { } nextRoom && rooms.Contains(nextRoom))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void Add(WorkTypeDef? type)
        {
            if (type is not null && !types.Contains(type))
            {
                types.Add(type);
            }
        }

        var construction = WorkTypeDefOf.Construction;
        var faction = door.Faction;

        // Repairs: the colony only repairs in its home area.
        if (!types.Contains(construction))
        {
            var home = map.areaManager.Home;
            foreach (var building in map.listerBuildingsRepairable.RepairableBuildings(faction))
            {
                if (home[building.Position] && InRooms(building))
                {
                    Add(construction);
                    break;
                }
            }
        }

        if (!types.Contains(construction) && map.GetComponent<BreakdownManager>() is { } breakdowns)
        {
            if (breakdowns.brokenDownThings.Any(thing => thing.Faction == faction && InRooms(thing)))
            {
                Add(construction);
            }
        }

        // A blueprint to install or reinstall something: the pawn first fetches the minified item (or the building
        // that is being reinstalled), which may lie behind the door while the blueprint is somewhere else.
        if (!types.Contains(construction) &&
            map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Any(thing =>
                thing is Blueprint_Install { MiniToInstallOrBuildingToReinstall: { } toMove } &&
                thing.Faction == faction && InRooms(toMove)))
        {
            Add(construction);
        }

        if (!types.Contains(construction) &&
            (map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Any(thing =>
                 thing.Faction == faction && InRoomsOrBeside(thing)) ||
             map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame).Any(thing =>
                 thing.Faction == faction && InRoomsOrBeside(thing))))
        {
            Add(construction);
        }

        // Patients: someone behind the door to tend, feed or operate on. Only doctors are let in.
        var doctor = WorkTypeDefOf.Doctor;
        foreach (var pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (NeedsDoctor(pawn) && InRooms(pawn))
            {
                Add(doctor);
                break;
            }
        }

        // A slave the player marked for imprisonment: wardens fetch them and take them to a prison bed.
        var warden = WorkTypeDefOf.Warden;
        if (!types.Contains(warden) && ModsConfig.IdeologyActive)
        {
            var anyToImprison = false;
            foreach (var slave in map.mapPawns.SlavesOfColonySpawned)
            {
                if (slave.guest?.slaveInteractionMode != SlaveInteractionModeDefOf.Imprison)
                {
                    continue;
                }

                anyToImprison = true;
                if (InRooms(slave))
                {
                    Add(warden);
                    break;
                }
            }

            if (anyToImprison && !types.Contains(warden) &&
                map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>()
                    .Any(bed => bed.ForPrisoners && bed.Faction == faction && InRooms(bed)))
            {
                Add(warden);
            }
        }

#if RW_1_4_OR_GREATER
        var designations = map.designationManager.AllDesignations;
#else
        var designations = map.designationManager.allDesignations;
#endif
        foreach (var designation in designations)
        {
            var target = designation.target;
            var cell = target.HasThing ? target.Thing is { Spawned: true } thing ? thing.Position : IntVec3.Invalid
                : target.Cell;
            if (!cell.IsValid || !cell.InBounds(map) || cell.GetRoom(map) is not { } room || !rooms.Contains(room))
            {
                continue;
            }

            if (NotWork.Contains(designation.def.defName))
            {
                continue;
            }

            if (designation.def == LockUtility.DesDef)
            {
                if (LockUtility.WorkType is { } lockWork)
                {
                    Add(lockWork);
                }
                else
                {
                    any = true;
                }

                continue;
            }

            if (WorkTypeOfDesignation.TryGetValue(designation.def.defName, out var workTypeName) &&
                DefDatabase<WorkTypeDef>.GetNamedSilentFail(workTypeName) is { } workType)
            {
                Add(workType);
            }
            else
            {
                // A designation from another mod: whoever does it may go in.
                any = true;
            }
        }
    }
}
