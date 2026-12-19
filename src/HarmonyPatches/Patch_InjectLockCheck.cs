using System;
using System.Threading;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Locks.HarmonyPatches
{
    /// <summary>
    ///   Replaces the door access check for doors that have a lock. Doors without a lock component keep vanilla
    ///   behaviour. The game calls this from path finding jobs as well, so the prefix must not change any state.
    /// </summary>
    [HarmonyPatch(typeof(Building_Door), nameof(Building_Door.PawnCanOpen))]
    public static class Patch_InjectLockCheck
    {
        private static int errorLogged;

        private static bool Prefix(Building_Door __instance, Pawn p, ref bool __result)
        {
            var data = LockUtility.GetData(__instance);
            if (data == null || p == null)
            {
                return true;
            }

            try
            {
                __result = LockUtility.PawnCanOpen(__instance, p, data, null);
                return false;
            }
            catch (Exception e)
            {
                if (Interlocked.Exchange(ref errorLogged, 1) == 0)
                {
                    Log.Error($"Locks: error while checking if {p} can open {__instance}, using vanilla rules: {e}");
                }

                return true;
            }
        }
    }

#if RW_1_6_OR_GREATER
    /// <summary>Vac barriers are always passable in vanilla. Lockable ones only let through who the lock allows.</summary>
    [HarmonyPatch(typeof(Building_VacBarrier), nameof(Building_VacBarrier.FreePassage), MethodType.Getter)]
    public static class Patch_VacBarrierAlwaysOpen
    {
        private static void Postfix(Building_VacBarrier __instance, ref bool __result)
        {
            if (__result && LockUtility.GetData(__instance) != null)
            {
                __result = false;
            }
        }
    }
#endif
}
