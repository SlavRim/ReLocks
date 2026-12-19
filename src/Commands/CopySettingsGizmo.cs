using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks.Commands
{
    [StaticConstructorOnStartup]
    public class CopySettingsGizmo : Command_Action
    {
        private static readonly Texture2D CopyIcon = ContentFinder<Texture2D>.Get("UI/Commands/CopySettings");
        private readonly ThingWithComps parent;

        public CopySettingsGizmo(ThingWithComps parent)
        {
            this.parent = parent;
            icon = CopyIcon;
            defaultLabel = Translations.CommandCopyZoneSettingsLabel.Translate();
            defaultDesc = Translations.CopyDescription.Translate();
            action = ClickAction;
            hotKey = KeyBindingDefOf.Misc4;
        }

        public override bool Visible => LockUtility.ShouldGizmoBeVisible(parent);

        // With several doors selected only the clicked door is copied.
        public override bool InheritInteractionsFrom(Gizmo other)
        {
            return false;
        }

        private void ClickAction()
        {
            var data = LockUtility.GetData(parent);
            if (data == null)
            {
                return;
            }

            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            Clipboard.StoredState = data.WantedState;
        }
    }
}
