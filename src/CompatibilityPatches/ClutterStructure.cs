using HarmonyLib;

namespace Locks.CompatibilityPatches;

public class ClutterStructure
{
    public static void Init()
    {
        var doorDef = DefDatabase<ThingDef>.GetNamed("ReinforcedDoor", false);
        var method = doorDef?.thingClass?.GetMethod("PawnCanOpen", [typeof(Pawn)]);
        // Only patch the mod's own override. Patching Building_Door itself would affect every door in the game.
        if (method is null || method.DeclaringType == typeof(Building_Door) || method.IsAbstract)
        {
            return;
        }

        var harmony = new Harmony("Harmony_Locks_ClutterStructure");
        harmony.Patch(method,
            prefix: new HarmonyMethod(typeof(ClutterStructure), nameof(DisableClutterPrefix)));
    }

    public static bool DisableClutterPrefix(Building_Door __instance, Pawn? __0, ref bool __result)
    {
        if (!CanSurpass(__instance, __0))
        {
            return true;
        }

        __result = true;
        return false;
    }

    public static bool CanSurpass(Building_Door door, Pawn? p)
    {
        var data = LockUtility.GetData(door);
        return data is not null && !data.CurrentState.Locked && p?.RaceProps is not null &&
               p.RaceProps.intelligence >= Intelligence.Humanlike;
    }
}