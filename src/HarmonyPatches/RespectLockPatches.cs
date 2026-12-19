using HarmonyLib;
using JetBrains.Annotations;
using Locks.Options;

namespace Locks.HarmonyPatches;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(LordJob_PrisonBreak), nameof(LordJob_PrisonBreak.CanOpenAnyDoor))]
public static class PrisonerEscapePatch
{
    private static void Postfix(ref bool __result)
    {
        if (LocksSettings.prisonerBreakRespectsLock)
        {
            __result = false;
        }
    }
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(LordJob_SlaveRebellion), nameof(LordJob_SlaveRebellion.CanOpenAnyDoor))]
public static class SlaveRebellionPatch
{
    private static void Postfix(ref bool __result)
    {
        if (LocksSettings.revoltRespectsLocks)
        {
            __result = false;
        }
    }
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(LordJob_TradeWithColony), nameof(LordJob_TradeWithColony.CanOpenAnyDoor))]
public static class AnimalCaravanRespectPatch
{
    private static void Postfix(ref bool __result)
    {
        __result = false;
    }
}