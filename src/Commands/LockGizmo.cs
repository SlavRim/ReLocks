using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks.Commands
{
    public class LockGizmo : Command
    {
        public readonly ThingWithComps parent;
        private readonly bool locked;

        public LockGizmo(ThingWithComps door)
        {
            parent = door;
            var data = LockUtility.GetData(door);
            locked = data?.WantedState.Locked ?? true;
            defaultLabel = locked ? Translations.Locked.Translate() : Translations.Unlocked.Translate();
            defaultDesc = (locked ? Translations.GizmoLockedDescription : Translations.GizmoUnlockedDescription).Translate();
            var pending = LockSummary.PendingChange(door, out _);
            if (!pending.NullOrEmpty())
            {
                defaultDesc += "\n\n" + pending;
            }

            var linked = LockSummary.LinkedCount(door);
            if (linked > 0)
            {
                defaultDesc += "\n\n" + Translations.LinkedWith.Translate(linked);
            }

            defaultDesc += "\n\n" + Translations.GizmoHint.Translate().Colorize(ColoredText.SubtleGrayColor);

            // The icon is part of grouping: locked and unlocked doors get separate buttons when several are selected.
            icon = LockTextures.For(locked);
        }

        public override bool Visible => LockUtility.ShouldGizmoBeVisible(parent);

#if RW_1_5_OR_GREATER
        // Each selected door has its own gizmo. The clicked one handles the whole group in ProcessGroupInput,
        // so the others must not react to the same click.
        public override bool InheritInteractionsFrom(Gizmo other)
        {
            return false;
        }

        public override void ProcessGroupInput(Event ev, List<Gizmo> group)
        {
            base.ProcessGroupInput(ev, group);
            HandleClick(ev, group);
        }
#else
        // Before 1.5 there is no group callback: every grouped gizmo gets the click. Grouped gizmos share the same
        // lock state (the icon is part of grouping), so each one toggling its own door gives the same result.
        // A right-click must open only one dialog, so the others don't inherit it.
        public override bool InheritInteractionsFrom(Gizmo other)
        {
            return Event.current == null || Event.current.button != 1;
        }

        public override void ProcessInput(Event ev)
        {
            base.ProcessInput(ev);
            if (ev != null && ev.button == 1)
            {
                Find.WindowStack.Add(new LockOptionsDialog(parent));
                return;
            }

            SoundDefOf.Click.PlayOneShotOnCamera();
            CopyUtils.SetLocked(parent, !locked);
        }
#endif

        private void HandleClick(Event ev, List<Gizmo> group)
        {
            var doors = (group ?? new List<Gizmo> { this })
                .OfType<LockGizmo>()
                .Where(gizmo => !gizmo.disabled && gizmo.parent != null)
                .Select(gizmo => gizmo.parent)
                .Distinct()
                .ToList();
            if (!doors.Contains(parent))
            {
                doors.Insert(0, parent);
            }

            if (ev != null && ev.button == 1)
            {
                Find.WindowStack.Add(new LockOptionsDialog(parent, doors));
                return;
            }

            SoundDefOf.Click.PlayOneShotOnCamera();
            var newState = !locked;
            foreach (var door in doors)
            {
                CopyUtils.SetLocked(door, newState);
            }
        }
    }
}
