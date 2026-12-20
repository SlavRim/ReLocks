using Multiplayer.API;

namespace Locks.CompatibilityPatches;

[StaticConstructorOnStartup]
public static class MultiplayerCompatibility
{
    static MultiplayerCompatibility()
    {
        if (!MP.enabled) return;

        MP.RegisterAll();
        MP.RegisterSyncWorker<LockState>(SyncWorkerForLockState);
        MP.RegisterSyncWorker<DoorAllowed>(SyncWorkerForDoorAllowed);
        MP.RegisterSyncWorker<AnimalDoor>(SyncWorkerForAnimalDoor);
        MP.RegisterSyncWorker<MechanoidDoor>(SyncWorkerForMechanoidDoor);
    }

    private static void SyncWorkerForLockState(SyncWorker sync, ref LockState state)
    {
        sync.Bind(ref state.Mode);
        sync.Bind(ref state.Locked);
        sync.Bind(ref state.LetTrappedOut);
        sync.Bind(ref state.LetTrappedHostilesOut);
        sync.Bind(ref state.EmergencyAccess);
        sync.Bind(ref state.DraftedIgnoreLock);
        sync.Bind(ref state.AllowDesignatedWork);
        sync.Bind(ref state.Preference);

        sync.Bind(ref state.ColonistDoor);
        sync.Bind(ref state.SlaveAllowed);
        sync.Bind(ref state.PrisonerDoor);
        sync.Bind(ref state.AnimalDoor);
        sync.Bind(ref state.MechanoidDoor);
    }
    private static void SyncWorkerForDoorAllowed(SyncWorker sync, ref DoorAllowed allowed)
    {
        sync.Bind(ref allowed.Any);
        sync.Bind(ref allowed.RoomOwners);
        sync.Bind(ref allowed.ChildLock);
        sync.Bind(ref allowed.Wardens);
        sync.Bind(ref allowed.AllowedPawns);
        if (!sync.isWriting)
        {
            allowed.EnsureInitialized();
        }
    }
    private static void SyncWorkerForAnimalDoor(SyncWorker sync, ref AnimalDoor animal)
    {
        sync.Bind(ref animal.Allowed);
        sync.Bind(ref animal.OnlyPets);
        sync.Bind(ref animal.PensDoor);
    }
    private static void SyncWorkerForMechanoidDoor(SyncWorker sync, ref MechanoidDoor mechanoid)
    {
        sync.Bind(ref mechanoid.Any);
        sync.Bind(ref mechanoid.OnlyMechanitorsMechs);
        sync.Bind(ref mechanoid.AllowedMechanoids);
        if (!sync.isWriting)
        {
            mechanoid.EnsureInitialized();
        }
    }
}