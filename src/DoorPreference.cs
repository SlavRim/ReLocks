using HarmonyLib;
using Verse.AI;

namespace Locks;

/// <summary>
///   How much pawns avoid a door when they plan a path. An avoided door costs more to walk through, so pawns take
///   another way when it is not much longer, and still use the door when there is none.
/// </summary>
public enum DoorPreference : byte
{
    Normal,
    Avoid,
    StronglyAvoid,
    LastResort
}

public static class DoorPreferenceUtility
{
    public static readonly DoorPreference[] All =
        [DoorPreference.Normal, DoorPreference.Avoid, DoorPreference.StronglyAvoid, DoorPreference.LastResort];

    /// <summary>
    ///   The path cost added for walking through the door. Walking one cell costs about 13, so these are detours of
    ///   about 10, 40 and 230 cells.
    /// </summary>
    public static int ExtraPathCost(this DoorPreference preference)
    {
        return preference switch
        {
            DoorPreference.Avoid => 130,
            DoorPreference.StronglyAvoid => 520,
            DoorPreference.LastResort => 3000,
            _ => 0
        };
    }

    public static string LabelKey(this DoorPreference preference)
    {
        return preference switch
        {
            DoorPreference.Avoid => Translations.PreferenceAvoid,
            DoorPreference.StronglyAvoid => Translations.PreferenceStronglyAvoid,
            DoorPreference.LastResort => Translations.PreferenceLastResort,
            _ => Translations.PreferenceNormal
        };
    }

    public static string DescriptionKey(this DoorPreference preference)
    {
        return preference switch
        {
            DoorPreference.Avoid => Translations.PreferenceAvoidDescription,
            DoorPreference.StronglyAvoid => Translations.PreferenceStronglyAvoidDescription,
            DoorPreference.LastResort => Translations.PreferenceLastResortDescription,
            _ => Translations.PreferenceNormalDescription
        };
    }

    /// <summary>
    ///   The extra path cost of <paramref name="door" /> for <paramref name="pawn" />. Hostile pawns don't care what
    ///   the door's owners prefer. Path finding calls this, possibly off the main thread, so it only reads.
    /// </summary>
    public static int ExtraPathCost(Building_Door door, Pawn? pawn)
    {
        if (pawn is null || LockUtility.GetData(door) is null)
        {
            return 0;
        }

        if ((door.Faction is not null && door.Faction.HostileTo(pawn.Faction)) || pawn.InAggroMentalState)
        {
            return 0;
        }

        return LockUtility.GetRespectedState(door, pawn).Preference.ExtraPathCost();
    }
}

#if RW_1_6_OR_GREATER
/// <summary>Adds the door's preference to its path cost. Both the path grid and the region heuristic use this.</summary>
[HarmonyPatch(typeof(PathUtility), nameof(PathUtility.GetDoorCost))]
public static class Patch_DoorPreferenceCost
{
    // A cell costing 10000 or more is impassable to the path finder.
    private const int MaxCost = 9000;

    private static void Postfix(Building_Door door, Pawn? pawn, ref ushort __result)
    {
        if (__result >= MaxCost)
        {
            return;
        }

        var extra = DoorPreferenceUtility.ExtraPathCost(door, pawn);
        if (extra > 0)
        {
            __result = (ushort)Math.Min(__result + extra, MaxCost);
        }
    }
}
#else
/// <summary>Adds the door's preference to its path cost. Both the path finder and the region heuristic use this.</summary>
[HarmonyPatch(typeof(PathFinder), nameof(PathFinder.GetBuildingCost))]
public static class Patch_DoorPreferenceCost
{
    private static void Postfix(Building b, Pawn? pawn, ref int __result)
    {
        // int.MaxValue means the door can't be passed.
        if (b is not Building_Door door || __result == int.MaxValue)
        {
            return;
        }

        __result += DoorPreferenceUtility.ExtraPathCost(door, pawn);
    }
}
#endif
