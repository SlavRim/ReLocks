using Verse;

namespace Locks
{
    public class LockData : IExposable
    {
        public LockState CurrentState = LockState.DefaultConfiguration();
        public LockState WantedState = LockState.DefaultConfiguration();

        public void ExposeData()
        {
            CurrentState.ExposeData("current");
            WantedState.ExposeData("wanted");
        }

        // Utilities

        #region Utilities

        public bool NeedChange => CurrentState != WantedState;

        /// <summary>
        ///   A pawn can apply a pending change when it holds a "key" under either the state the door is in now
        ///   or the state it is being changed to. Checking both lets a door be switched to fewer (or no) owners
        ///   by the colonists that can use it today.
        /// </summary>
        public bool CanChangeLocks(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            return !CurrentState.Locked || CurrentState.ColonistDoor.IsAllowed(pawn) ||
                   WantedState.ColonistDoor.IsAllowed(pawn);
        }

        public void Reset()
        {
            CurrentState = LockState.DefaultConfiguration();
            WantedState = LockState.DefaultConfiguration();
        }

        #endregion
    }
}
