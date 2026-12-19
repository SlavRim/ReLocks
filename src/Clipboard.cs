namespace Locks
{
    /// <summary>The lock settings last copied with the copy button. Local to this game client, never saved.</summary>
    public static class Clipboard
    {
        private static LockState? stored;

        public static bool HasState => stored.HasValue;

        /// <summary>A deep copy of the copied settings, so callers may change it freely.</summary>
        public static LockState? StoredState
        {
            get => stored?.Clone();
            set =>
                // Store a deep copy, so later edits to the source door don't leak into the clipboard.
                stored = value?.Clone();
        }
    }
}
