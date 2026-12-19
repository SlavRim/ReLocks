using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Locks.CompatibilityPatches
{
    public class ClutterStructure
    {
        public static void Init()
        {
            var doorDef = DefDatabase<ThingDef>.GetNamed("ReinforcedDoor", false);
            var method = doorDef?.thingClass?.GetMethod("PawnCanOpen", new[] { typeof(Pawn) });
            // Only patch the mod's own override. Patching Building_Door itself would affect every door in the game.
            if (method == null || method.DeclaringType == typeof(Building_Door) || method.IsAbstract)
            {
                return;
            }

            var harmony = new Harmony("Harmony_Locks_ClutterStructure");
            harmony.Patch(method,
                transpiler: new HarmonyMethod(typeof(ClutterStructure).GetMethod("DisableClutterTranspiler")));
        }

        public static IEnumerable<CodeInstruction> DisableClutterTranspiler(ILGenerator gen, MethodBase mBase,
          IEnumerable<CodeInstruction> instr)
        {
            var label = gen.DefineLabel();
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return new CodeInstruction(OpCodes.Call, typeof(ClutterStructure).GetMethod("CanSurpass"));
            yield return new CodeInstruction(OpCodes.Brfalse, label);
            yield return new CodeInstruction(OpCodes.Ldc_I4_1);
            yield return new CodeInstruction(OpCodes.Ret);

            var first = true;
            foreach (var ci in instr)
            {
                if (first)
                {
                    ci.labels.Add(label);
                    first = false;
                }

                yield return ci;
            }
        }

        public static bool CanSurpass(Building_Door door, Pawn p)
        {
            var data = LockUtility.GetData(door);
            return data != null && !data.CurrentState.Locked && p?.RaceProps != null &&
                   p.RaceProps.intelligence >= Intelligence.Humanlike;
        }
    }
}