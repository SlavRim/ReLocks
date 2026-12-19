using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks.Commands
{
    [StaticConstructorOnStartup]
    public class PasteSettingsGizmo : Command_Action
    {
        private static readonly Texture2D PasteIcon = ContentFinder<Texture2D>.Get("UI/Commands/PasteSettings");
        private readonly ThingWithComps parent;

        public PasteSettingsGizmo(ThingWithComps parent)
        {
            this.parent = parent;
            icon = PasteIcon;
            defaultLabel = Translations.CommandPasteZoneSettingsLabel.Translate();
            defaultDesc = Translations.PasteDescription.Translate();
            action = ClickAction;
            hotKey = KeyBindingDefOf.Misc5;
        }

        public override bool Visible => LockUtility.ShouldGizmoBeVisible(parent);

        // Pasting applies to every selected door (default group behaviour).
        private void ClickAction()
        {
            var state = Clipboard.StoredState;
            if (!state.HasValue)
            {
                return;
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            CopyUtils.SetWantedStateData(parent, state.Value);
        }
    }
}
