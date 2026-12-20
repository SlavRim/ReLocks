using JetBrains.Annotations;
using Locks.CompatibilityPatches;
using Locks.HarmonyPatches;

namespace Locks;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[StaticConstructorOnStartup]
public static class Initialization
{
    static Initialization()
    {
        HarmonyPatcher.Init();
        Run(LockDefsSetup.Run, "def setup");
        Run(ForcedCallPatches.Init, "player orders from forced calls");
        Run(ClutterStructure.Init, "Clutter Structure compatibility");
        Run(DoorsExpanded.Init, "Doors Expanded compatibility");
        Run(SoS2.Init, "SoS2 compatibility");
        Log.Message($"Locks: {BuildMetadata.Summary}");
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