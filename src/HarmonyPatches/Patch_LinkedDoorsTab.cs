using HarmonyLib;
using JetBrains.Annotations;

namespace Locks.HarmonyPatches;

/// <summary>
///   The inspect pane shows no tabs when several things are selected. When they are all doors of one link group,
///   it gets the Lock tab of the first one: they share their settings, so the tab edits them all.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(MainTabWindow_Inspect), nameof(MainTabWindow_Inspect.CurTabs), MethodType.Getter)]
public static class Patch_LinkedDoorsTab
{
    private static readonly List<InspectTabBase> Tabs = [];
    // Inspect tabs belong to the door's def, so the list only changes with it.
    private static ThingDef? tabsDef;

    private static void Postfix(ref IEnumerable<InspectTabBase>? __result)
    {
        if (__result is not null || Find.ScreenshotModeHandler is { Active: true } ||
            Find.Selector is not { NumSelected: > 1 } selector ||
            LockLinks.SelectedLinkedDoor(selector.SelectedObjects) is not { } door)
        {
            return;
        }

        if (tabsDef != door.def)
        {
            Tabs.Clear();
            tabsDef = door.def;
            if (door.GetInspectTabs()?.OfType<ITab_Lock>().FirstOrDefault() is { } tab)
            {
                Tabs.Add(tab);
            }
        }

        if (Tabs.Count > 0)
        {
            __result = Tabs;
        }
    }
}
