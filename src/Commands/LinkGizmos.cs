using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks.Commands
{
    [StaticConstructorOnStartup]
    internal static class LinkTextures
    {
        // The vanilla storage-link icons exist from 1.5 on; older versions fall back to the copy/paste icons.
        public static readonly Texture2D Link =
            ContentFinder<Texture2D>.Get("UI/Commands/LinkStorageSettings", false) ??
            ContentFinder<Texture2D>.Get("UI/Commands/CopySettings");

        public static readonly Texture2D Unlink =
            ContentFinder<Texture2D>.Get("UI/Commands/UnlinkStorageSettings", false) ??
            ContentFinder<Texture2D>.Get("UI/Commands/PasteSettings");

        public static readonly Texture2D SelectLinked =
            ContentFinder<Texture2D>.Get("UI/Commands/SelectAllLinked", false) ??
            ContentFinder<Texture2D>.Get("UI/Commands/CopySettings");
    }

    /// <summary>Links every selected door on the map so they share lock settings.</summary>
    public class LinkSettingsGizmo : Command_Action
    {
        private readonly ThingWithComps parent;

        private LinkSettingsGizmo(ThingWithComps parent)
        {
            this.parent = parent;
            icon = LinkTextures.Link;
            defaultLabel = Translations.LinkSettings.Translate();
            defaultDesc = Translations.LinkSettingsDescription.Translate();
            action = Link;
        }

        public override bool Visible => LockUtility.ShouldGizmoBeVisible(parent);

        public static LinkSettingsGizmo For(ThingWithComps door)
        {
            var gizmo = new LinkSettingsGizmo(door);
            var doors = SelectedDoors(door);
            if (doors.Count < 2)
            {
                gizmo.Disable(Translations.LinkSelectTwo.Translate());
            }
            else
            {
                var group = LockLinks.GroupOf(doors[0]);
                if (group != LockLinks.None && doors.All(d => LockLinks.GroupOf(d) == group))
                {
                    gizmo.Disable(Translations.AlreadyLinked.Translate());
                }
            }

            return gizmo;
        }

        // One click links the whole selection; the other selected doors must not repeat it.
        public override bool InheritInteractionsFrom(Gizmo other)
        {
            return false;
        }

        /// <summary>Selected player doors with a lock on the same map as <paramref name="door" />, in selection order.</summary>
        private static List<ThingWithComps> SelectedDoors(ThingWithComps door)
        {
            return Find.Selector.SelectedObjects
                .OfType<ThingWithComps>()
                .Where(d => d.Spawned && d.Map == door.Map && LockUtility.ShouldGizmoBeVisible(d))
                .ToList();
        }

        private void Link()
        {
            var doors = SelectedDoors(parent);
            if (doors.Count < 2)
            {
                return;
            }

            // Doors joining an existing link take its settings; otherwise the first selected door's settings win.
            var source = doors.FirstOrDefault(LockLinks.IsLinked) ?? doors[0];
            foreach (var door in doors.Where(d => d != source))
            {
                CopyUtils.LinkDoors(source, door);
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            Messages.Message(Translations.LinkedMessage.Translate(doors.Count), MessageTypeDefOf.NeutralEvent,
                false);
        }
    }

    /// <summary>Removes the selected doors from their link groups. Each selected door handles itself.</summary>
    public class UnlinkSettingsGizmo : Command_Action
    {
        private readonly ThingWithComps parent;

        public UnlinkSettingsGizmo(ThingWithComps parent)
        {
            this.parent = parent;
            icon = LinkTextures.Unlink;
            defaultLabel = Translations.UnlinkSettings.Translate();
            defaultDesc = Translations.UnlinkSettingsDescription.Translate();
            action = Unlink;
        }

        public override bool Visible => LockUtility.ShouldGizmoBeVisible(parent) && LockLinks.IsLinked(parent);

        private void Unlink()
        {
            if (!LockLinks.IsLinked(parent))
            {
                return;
            }

            SoundDefOf.Tick_Low.PlayOneShotOnCamera();
            CopyUtils.UnlinkDoor(parent);
        }
    }

    /// <summary>Selects every door linked with the selected doors.</summary>
    public class SelectLinkedGizmo : Command_Action
    {
        private readonly ThingWithComps parent;

        public SelectLinkedGizmo(ThingWithComps parent)
        {
            this.parent = parent;
            icon = LinkTextures.SelectLinked;
            defaultLabel = Translations.SelectLinked.Translate();
            defaultDesc = Translations.SelectLinkedDescription.Translate();
            action = SelectLinked;
        }

        public override bool Visible => LockUtility.ShouldGizmoBeVisible(parent) && LockLinks.IsLinked(parent);

        // Selection is local UI state, so this isn't synced. Each selected door adds its own group.
        private void SelectLinked()
        {
            var selectedAny = false;
            foreach (var door in LockLinks.Members(parent, includeSelf: true))
            {
                if (Find.Selector.IsSelected(door))
                {
                    continue;
                }

                Find.Selector.Select(door, false);
                selectedAny = true;
            }

            if (selectedAny)
            {
                SoundDefOf.ThingSelected.PlayOneShotOnCamera();
            }
        }
    }
}
