using System.Reflection.Emit;
using HarmonyLib;

namespace Locks.HarmonyPatches;

internal static class HarmonyPatcher
{
    public static readonly Harmony Harmony = new("Harmony_Locks");
    
    public static void Init()
    {
        // Patch class by class: one failing patch must not silently disable all the others.
        foreach (var type in AccessTools.GetTypesFromAssembly(typeof(HarmonyPatcher).Assembly))
        {
            // Only our own patch classes. Harmony reads container attributes with inherit: true,
            // so a non-patch type (e.g. JobDriver_ToggleLock) can be picked up through an attribute on
            // a game base type, and its inherited JobDriver.Cleanup is then invoked as [HarmonyCleanup].
            if (!type.IsDefined(typeof(HarmonyAttribute), inherit: false))
            {
                continue;
            }

            try
            {
                Harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception e)
            {
                Log.Error($"Locks: failed to apply Harmony patch {type.FullName}: {e}");
            }
        }
    }

    /// <summary>
    ///   This method is used to add some CIL instructions after certain fragment in original code.
    ///   It should be used inside foreach loop, and return true if particular iteration is the desired one.
    /// </summary>
    public static bool IsFragment(OpCode[] opCodes, string[] operands, CodeInstruction instr, ref int step)
    {
        if (opCodes.Length != operands.Length)
            return false;
        if (step < 0 || step >= opCodes.Length)
            return false;

        var finalStep = opCodes.Length;

        if (instr.opcode == opCodes[step] && (instr.operand is null || instr.operand.ToString() == operands[step]))
            step++;
        else
            step = 0;

        if (step != finalStep) 
            return false;
        
        step++;
        return true;

    }
}