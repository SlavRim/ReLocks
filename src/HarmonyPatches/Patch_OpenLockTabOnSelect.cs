using HarmonyLib;
using JetBrains.Annotations;
using Locks.Options;

namespace Locks.HarmonyPatches;

/// <summary>
///   Opens the Lock tab when a single door with a lock, or several linked doors, are selected, see
///   <see cref="LocksSettings.openTabOnSelect" />. Another tab of the door the player has open stays open.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Selector), nameof(Selector.Select))]
public static class Patch_OpenLockTabOnSelect
{
    private static void Postfix()
    {
        if (!LocksSettings.openTabOnSelect || LockLinks.SelectedTabDoor() is not { } door ||
            !LockUtility.HasLock(door) || MainButtonDefOf.Inspect.TabWindow is not MainTabWindow_Inspect pane)
        {
            return;
        }

        ITab_Lock? lockTab = null;
        foreach (var tab in door.GetInspectTabs() ?? [])
        {
            if (tab is null)
            {
                continue;
            }

            if (pane.OpenTabType is { } open && tab.GetType() == open && tab.IsVisible)
            {
                return;
            }

            lockTab ??= tab as ITab_Lock;
        }

        if (lockTab is null || !lockTab.IsVisible)
        {
            return;
        }

        // Set directly rather than through InspectPaneUtility.OpenTab, which plays a sound on every selection.
        lockTab.OnOpen();
        pane.OpenTabType = lockTab.GetType();
    }
}
