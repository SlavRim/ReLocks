using HarmonyLib;

namespace Locks.CompatibilityPatches;

internal class SoS2
{
    public static void Init()
    {
        var mod = LoadedModManager.RunningMods.FirstOrDefault(m => m.Name == "Save Our Ship 2");
        if (mod is null) return;

        var doorDef = AccessTools.Method("Building_ShipAirlock:PawnCanOpen");
        if (doorDef is not null)
        {
            var harmony = new Harmony("Harmony_Locks_SoS2");
            harmony.Patch(doorDef, prefix: new HarmonyMethod(typeof(SoS2), nameof(AirLockPrefix)));
            Log.Message("Locks: SoS2 patched");
        }
        else
        {
            Log.Error("Locks: mod SoS2 found but cant find airlock to patch");
        }
    }

    // The airlock's own logic is replaced: the door lock rules decide who may open it.
    public static bool AirLockPrefix(ThingWithComps __instance, Pawn __0, ref bool __result)
    {
        __result = LockUtility.PawnCanOpen(__instance, __0);
        return false;
    }
}
