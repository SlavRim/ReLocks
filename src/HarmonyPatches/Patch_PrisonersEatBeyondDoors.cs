using HarmonyLib;
using JetBrains.Annotations;

namespace Locks.HarmonyPatches;

/// <summary>
///   A prisoner only eats what is in its own room, so prison cells with a shared hall never sent the prisoners out for
///   food, however their doors were set. Food, chairs and dispensers in the room behind a door the prisoner may pass
///   are proper for it as well. See <see cref="PrisonerMeals" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(SocialProperness), nameof(SocialProperness.IsSociallyProper), typeof(Thing), typeof(Pawn),
    typeof(bool), typeof(bool))]
public static class Patch_PrisonersEatBeyondDoors
{
    private static void Postfix(ref bool __result, Thing t, Pawn p, bool forPrisoner)
    {
        // Only the "not in this prisoner's room" answer is changed, which is the only way a prisoner gets a "no".
        if (__result || !forPrisoner || p is null || !PrisonerMeals.Enabled)
        {
            return;
        }

        if (PrisonerMeals.RoomOf(t) is { } foodRoom && PrisonerMeals.IsBehindOpenDoor(p, foodRoom))
        {
            __result = true;
        }
    }
}
