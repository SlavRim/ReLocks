using System.Linq;
using Multiplayer.API;
using RimWorld;
using Verse;

namespace Locks
{
    /// <summary>
    ///   Every change to a door's lock settings goes through here. The methods are synced for Multiplayer, so they
    ///   take the door as an argument instead of reading the selection.
    /// </summary>
    public class CopyUtils
    {
        // Linked doors share all their settings, the locked state included. Every changed door gets its own
        // "change lock" designation, so a pawn still has to visit each door to apply the change.

        [SyncMethod(SyncContext.MapSelected)]
        public static void SetWantedStateData(ThingWithComps door, LockState newState)
        {
            var data = LockUtility.GetData(door);
            if (data == null)
            {
                return;
            }

            data.WantedState.CopyFrom(newState);
            data.WantedState.EnsureInitialized();
            LockUtility.UpdateLockDesignation(door);
            ShareWithLinked(door);
            RefreshOpenTab();
        }

        [SyncMethod]
        public static void SetLocked(ThingWithComps door, bool locked)
        {
            var data = LockUtility.GetData(door);
            if (data == null)
            {
                return;
            }

            data.WantedState.Locked = locked;
            LockUtility.UpdateLockDesignation(door);
            ShareWithLinked(door);
            RefreshOpenTab();
        }

        [SyncMethod]
        public static void ResetLock(ThingWithComps door)
        {
            var data = LockUtility.GetData(door);
            if (data == null)
            {
                return;
            }

            data.Reset();
            LockUtility.UpdateLockDesignation(door);
            ShareWithLinked(door);
            RefreshOpenTab();
        }

        /// <summary>Gives the doors linked with <paramref name="door" /> its settings.</summary>
        private static void ShareWithLinked(ThingWithComps door)
        {
            var source = LockUtility.GetData(door);
            if (source == null)
            {
                return;
            }

            foreach (var target in LockLinks.Members(door, includeSelf: false))
            {
                CopySharedSettings(target, source.WantedState);
            }
        }

        /// <summary>Copies the settings a link shares into the door's wanted state and marks the door for a pawn.</summary>
        internal static void CopySharedSettings(ThingWithComps target, LockState state)
        {
            var data = LockUtility.GetData(target);
            if (data == null)
            {
                return;
            }

            data.WantedState.CopyFrom(state);
            data.WantedState.EnsureInitialized();
            LockUtility.UpdateLockDesignation(target);
        }

        /// <summary>
        ///   Puts <paramref name="target" /> in the link group of <paramref name="source" /> (creating one if needed)
        ///   and gives it the source's settings. The target leaves its previous group.
        /// </summary>
        [SyncMethod]
        public static void LinkDoors(ThingWithComps source, ThingWithComps target)
        {
            var sourceComp = source?.GetComp<CompLock>();
            var targetComp = target?.GetComp<CompLock>();
            if (sourceComp == null || targetComp == null || source == target || !source.Spawned ||
                !target.Spawned || source.Map != target.Map)
            {
                return;
            }

            if (sourceComp.LinkGroup == LockLinks.None)
            {
                sourceComp.LinkGroup = LockLinks.NewGroup();
            }

            if (targetComp.LinkGroup != sourceComp.LinkGroup)
            {
                LeaveGroup(target, targetComp);
                targetComp.LinkGroup = sourceComp.LinkGroup;
            }

            CopySharedSettings(target, sourceComp.LockData.WantedState);
            RefreshOpenTab();
        }

        /// <summary>Removes the door from its link group. It keeps its current settings.</summary>
        [SyncMethod]
        public static void UnlinkDoor(ThingWithComps door)
        {
            var comp = door?.GetComp<CompLock>();
            if (comp == null)
            {
                return;
            }

            LeaveGroup(door, comp);
            RefreshOpenTab();
        }

        private static void LeaveGroup(ThingWithComps door, CompLock comp)
        {
            var group = comp.LinkGroup;
            if (group == LockLinks.None)
            {
                return;
            }

            comp.LinkGroup = LockLinks.None;
            if (!door.Spawned)
            {
                return;
            }

            // A group of one is no link at all.
            var remaining = LockLinks.MembersOf(door.Map, group).ToList();
            if (remaining.Count == 1)
            {
                remaining[0].GetComp<CompLock>().LinkGroup = LockLinks.None;
            }
        }

        private static void RefreshOpenTab()
        {
            // Refresh data in multiplayer, as the call to these methods will be delayed
            if (!MP.IsInMultiplayer || Find.MainTabsRoot?.OpenTab != MainButtonDefOf.Inspect ||
                !(Find.Selector.SingleSelectedObject is ThingWithComps selected) || !LockUtility.HasLock(selected))
            {
                return;
            }

            var tab = (MainTabWindow_Inspect)Find.MainTabsRoot.OpenTab.TabWindow;
            tab.CurTabs?.OfType<ITab_Lock>().FirstOrDefault()?.OnOpen();
        }
    }
}
