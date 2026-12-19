using Locks.CompatibilityPatches;
using Locks.HarmonyPatches;

namespace Locks;

[StaticConstructorOnStartup]
public static class Initialization
{
    public const string VERSION = "4.0.1";

    static Initialization()
    {
        HarmonyPatcher.Init();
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