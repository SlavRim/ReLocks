# Where the game checks door access

Taken from the decompiled RimWorld 1.7 `Assembly-CSharp.dll`. Line-level details differ in older
versions (path finding became job-based in 1.6), but the layers are the same.

Everything comes down to one check, `Building_Door.PawnCanOpen(Pawn)`, which Locks replaces
(`Patch_InjectLockCheck`). That check is only told *who* wants to pass, never *why*. See
[Intent](#intent) for how Locks tells it the player ordered something.

## 1. The door check

| Method | Notes |
|---|---|
| `Building_Door.PawnCanOpen(Pawn)` | Patched by Locks. Also checks itself whether a roamer may follow its roper. |
| Overrides of it (`Building_HackableDoor`, modded doors) | Base call reaches the patch. `LockDefsSetup` handles door classes that override it without calling base. |
| `Building_ShipAirlock.PawnCanOpen` (SoS2) | Transpiled to `LockUtility.PawnCanOpen` (`CompatibilityPatches/SoS2.cs`). |
| `Building_VacBarrier.FreePassage` (1.6+) | Always passable in vanilla; Locks makes lockable barriers ask the lock (`Patch_VacBarrierAlwaysOpen`). |

## 2. Door methods built on it

All in `Building_Door`:

| Method | What it answers |
|---|---|
| `CanPhysicallyPass(Pawn)` | Free passage, or the pawn may open it, or it stands open for an enemy. Used by reachability and path costs. |
| `BlocksPawn(Pawn)` | `!PawnCanOpen`. Used while moving. |
| `WillCloseSoon` / `SnapshotWillCloseSoonForJobs` | Whether someone who may open it is about to step in. Feeds `FreePassage`. |
| `CheckFriendlyTouched(Pawn)` | Records a friendly pawn touching the door. |
| `Notify_PawnApproaching(Pawn, float)` | Starts opening the door for a pawn that may open it. |

## 3. Who uses them

### Reachability (can the pawn get there at all)

- `Region.Allows(TraverseParms, bool)` → `door.CanPhysicallyPass(tp.pawn)`. Every region search goes through it:
  - `Reachability.CanReach` (and `CanReachColony`, `CanReachMapEdge`, `CanReachNonLocal`, …). Results are cached
    per pawn in `ReachabilityCache`.
  - `RegionTraverser.BreadthFirstTraverse` with a `TraverseParms`: `GenClosest.ClosestThingReachable`,
    `CellFinder.TryFindClosestRegionWith` / `RandomRegionNear` / `AllRegionsNear` / `TryFindRandomReachableNearbyCell`,
    `RCellFinder` (flee, release cells, nearby empty/dark cells, …), `RegionCostCalculator` (path heuristics),
    `TouchPathEndModeUtility.AddAllowedAdjacentRegions`, and about 25 more callers in job givers and utilities.
- Callers in the game, roughly: 349 `CanReach`, 102 `CanReserveAndReach`, 84 `ClosestThingReachable`,
  16 `ClosestThing_Global_Reachable`, 56 direct `BreadthFirstTraverse`, 46 `CanReachMapEdge`, 18 `CanReachColony`.
  That is why intent can't be added caller by caller.

### Path finding (which way to go)

- `PathUtility.GetDoorCost(door, TraverseParms, pawn, tuning)` → `PawnCanOpen` / `CanPhysicallyPass`; also used by
  `PathUtility.GetBuildingCost`.
- `PathGridDoorsBlockedJob.Execute` (1.6+) fills the door costs for one path request. It runs as a Unity job,
  possibly **off the main thread**, so a per-thread scope set by the caller doesn't reach it. Only state on the pawn
  (its current job) does.
- `PawnPathUtility.FirstBlockingBuilding` (sappers, revenants, shamblers, exit map, melee attack when the path failed)
  and `TryFindLastCellBeforeBlockingDoor`.
- `GenPath.ShouldNotEnterCell` (from `ResolveClosestTouchPathMode`).

### Moving (each step)

All in `Pawn_PathFollower`: `PawnCanOccupy`, `BuildingBlockingNextPathCell` (`BlocksPawn`), `NeedNewPath`
(`CanPhysicallyPass`, `BlocksPawn`), `NextCellDoorToWaitForOrManuallyOpen` (from `StartPath`, `TrySetMovePercent`,
`TryEnterNextPathCell`), `TryEnterNextPathCell` (`CheckFriendlyTouched`), `SetupMoveIntoNextCell`
(`Notify_PawnApproaching`).

### Other

- `CellFinder.TryFindBestPawnStandCell` (from `PatherTick` and `PawnUtility.RecoverFromUnwalkablePositionOrKill`) and
  `GetAdjacentCardinalCellsForBestStandCell`.
- `RCellFinder.IsGoodDestinationFor`.
- `AttackTargetFinder.FindBestReachableMeleeTarget`.
- `CompAbilityEffect_WithDest.CanPlaceSelectedTargetAt` (ability targeting).

## Intent

The game knows the player ordered something only in a few places. Locks keeps a per-thread scope of
"ordered" pawns (`PlayerOrders`) and fills it from each of them. On doors with "Open for ordered work", an ordered
colony worker may pass (`LockUtility.PawnCanOpen`).

| Where the game knows | How Locks picks it up |
|---|---|
| `Job.playerForced`: the job came from the player | Read from the pawn's current job. Works everywhere, path finding jobs included. Starting or ending such a job clears the pawn's reachability cache. |
| `bool forced` parameters: work givers (`HasJobOnThing`, `JobOnThing`, `HasJobOnCell`, `JobOnCell`, `ShouldSkip`, helpers) and utilities (`HealthAIUtility.CanRescueNow`, `GenConstruct.CanConstruct`, `HaulAIUtility.HaulToStorageJob`, `RefuelWorkGiverUtility`, `ChildcareUtility`, `AnimalPenUtility`, `CompUsable.CanBeUsedBy`, …) | `ForcedCallPatches` patches every method with a `Pawn` and a `bool forced` parameter: all work givers of every mod, and the game's helpers. In 1.7 that is 305 methods (271 in work givers). Mental-state methods and the revenant's target scan are left out: there `forced` means something else. |
| The right-click menu (`FloatMenuMakerMap.GetOptions`, `ChoicesAtFor` before 1.6) | The selected pawns are ordered while the menu is built. Some options check paths without `forced`. |
| The option picked from it (`FloatMenuOption.Chosen`) | Capture, arrest and rescue look for the bed only on click. |
| The slave tab's "Imprison" button (`ITab_Pawn_Visitor`) | Vanilla asks whether the slave could walk to a prison bed. That `FindBedFor` call is routed through `PlayerOrders.FindBedForOrder`. |
| Standing player assignments that start ordinary, non-forced work | Handled per room by `DesignatedWork` (patients for doctors; a slave marked Imprison for wardens), since there is no order to follow. |

Reachability checked while a pawn is in the scope neither reads nor fills `ReachabilityCache`, so an answer given
for an order never leaks into the pawn's own decisions.

### Known gaps

- `WorkGiver_Warden_TakeToBed.TryTakePrisonerToBed`, used after rituals, checks with `forced: true` but then starts
  an ordinary job (`StartJob`, not `playerForced`). The warden may be stopped by a locked door on the way.
- Anything a mod checks for the player without `forced` and without the right-click menu.
