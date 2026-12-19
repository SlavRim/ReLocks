namespace Locks
{
    /// <summary>
    ///   Prefixes of the keys the mod writes to save files and settings. Changing them breaks loading existing saves.
    /// </summary>
    internal static class ScribePrefix
    {
        /// <summary>Prefix of every key the mod saves.</summary>
        public const string Locks = "Locks_";

        /// <summary>Prefix of the lock state keys, followed by the setting and the state postfix.</summary>
        public const string LockData = Locks + "LockData_";
    }
}
