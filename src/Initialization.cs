using System;
using Locks.CompatibilityPatches;
using Locks.HarmonyPatches;
using Verse;

namespace Locks
{
    [StaticConstructorOnStartup]
    public static class Initialization
    {
        public const string VERSION = "3.2.1";

        static Initialization()
        {
            HPatcher.Init();
            Run(LockDefsSetup.Run, "def setup");
            Run(ClutterStructure.Init, "Clutter Structure compatibility");
            Run(DoorsExpanded.Init, "Doors Expanded compatibility");
            Run(SoS2.Init, "SoS2 compatibility");
            Log.Message($"Locks version: {VERSION} loaded.");
        }

        private static void Run(Action action, string what)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.Error($"Locks: {what} failed: {e}");
            }
        }
    }
}
