using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace Locks.HarmonyPatches
{
    internal static class HPatcher
    {
        public static void Init()
        {
            var harmony = new Harmony("Harmony_Locks");
            // Patch class by class: one failing patch must not silently disable all the others.
            foreach (var type in AccessTools.GetTypesFromAssembly(typeof(HPatcher).Assembly))
            {
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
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

            if (instr.opcode == opCodes[step] && (instr.operand == null || instr.operand.ToString() == operands[step]))
                step++;
            else
                step = 0;

            if (step == finalStep)
            {
                step++;
                return true;
            }

            return false;
        }

        /// <summary>
        ///   This method is used to find particular label that is assigned to last instruction's operand
        /// </summary>
        public static object FindOperandAfter(OpCode[] opCodes, string[] operands, IEnumerable<CodeInstruction> instr)
        {
            if (opCodes.Length != operands.Length)
                return null;

            var finalStep = opCodes.Length;

            var step = 0;
            foreach (var ci in instr)
            {
                if (ci.opcode == opCodes[step] && (ci.operand == null || ci.operand.ToString() == operands[step]))
                    step++;
                else
                    step = 0;

                if (step == finalStep)
                    return ci.operand;
            }

            return null;
        }
    }
}
