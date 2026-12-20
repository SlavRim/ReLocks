namespace Locks;

public class LockData : IExposable
{
    public LockState CurrentState = LockState.DefaultConfiguration();
    public LockState WantedState = LockState.DefaultConfiguration();

    private static readonly List<Pawn> NoOwners = [];

    // Not saved: rebuilt from the map by LockUtility.RefreshRoomOwners. Path finding may read it off the main
    // thread, so a refresh swaps in a new list instead of changing this one.
    private List<Pawn> roomOwners = NoOwners;

    /// <summary>Owners of the bedrooms next to the door, as of the last refresh.</summary>
    public IReadOnlyList<Pawn> RoomOwners => roomOwners;

    /// <summary>Game tick of the next scheduled refresh of <see cref="RoomOwners" />; -1 means as soon as possible.</summary>
    internal int NextRoomOwnersRefresh = -1;

    public bool UsesRoomOwners => CurrentState.UsesRoomOwners || WantedState.UsesRoomOwners;

    /// <summary>Replaces <see cref="RoomOwners" />. Returns true when the owners changed.</summary>
    internal bool SetRoomOwners(List<Pawn>? owners)
    {
        owners = owners is null || owners.Count == 0 ? NoOwners : owners;
        if (LockUtility.Equals(roomOwners, owners))
        {
            return false;
        }

        roomOwners = owners;
        return true;
    }

    public void ExposeData()
    {
        CurrentState.ExposeData("current");
        WantedState.ExposeData("wanted");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            ApplyInstantSettings();
        }
    }

    // Utilities

    #region Utilities

    public bool NeedChange => CurrentState != WantedState;

    /// <summary>
    ///   Gives the current state the wanted settings that take effect without a pawn: the path preference only
    ///   tells pawns which way to walk, it locks nothing, and emergency access, the drafted bypass and designated
    ///   work only concern the colony's own pawns, who follow the wanted state anyway. Call it after every change to <see cref="WantedState" />.
    /// </summary>
    internal void ApplyInstantSettings()
    {
        CurrentState.Preference = WantedState.Preference;
        CurrentState.EmergencyAccess = WantedState.EmergencyAccess;
        CurrentState.DraftedIgnoreLock = WantedState.DraftedIgnoreLock;
        CurrentState.AllowDesignatedWork = WantedState.AllowDesignatedWork;
    }

    /// <summary>
    ///   A pawn can apply a pending change when it holds a "key" under either the state the door is in now
    ///   or the state it is being changed to. Checking both lets a door be switched to fewer (or no) owners
    ///   by the colonists that can use it today. Slaves hold a key when the slave rules let them through, and
    ///   a child lock keeps young children from changing the lock as well.
    /// </summary>
    public bool CanChangeLocks(Pawn? pawn)
    {
        if (pawn is null)
        {
            return false;
        }

        return !CurrentState.Locked || HoldsKey(CurrentState, pawn) || HoldsKey(WantedState, pawn);
    }

    private bool HoldsKey(LockState state, Pawn pawn)
    {
        var rules = state.RulesForMember(pawn);
        return !LockUtility.IsChildLocked(rules, pawn, null) && rules.IsAllowed(pawn, RoomOwners);
    }

    public void Reset()
    {
        CurrentState = LockState.DefaultConfiguration();
        WantedState = LockState.DefaultConfiguration();
    }

    #endregion
}