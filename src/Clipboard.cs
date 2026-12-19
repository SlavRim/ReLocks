using System.Collections.Generic;

namespace Locks
{
    public static class Clipboard
    {
        private const int MaxItemCount = 10;

        private static readonly List<LockState> ClipboardStack = new List<LockState>();

        public static bool HasState => ClipboardStack.Count > 0;

        public static LockState? StoredState
        {
            get
            {
                if (ClipboardStack.Count > 0)
                    return ClipboardStack[0].Clone();
                return null;
            }
            set
            {
                if (value.HasValue)
                {
                    // Store a deep copy, so later edits to the source door don't leak into the clipboard.
                    ClipboardStack.Insert(0, value.Value.Clone());
                }

                if (ClipboardStack.Count > MaxItemCount)
                    ClipboardStack.RemoveAt(MaxItemCount);
            }
        }
    }
}
