using Locks.Options;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks.Commands
{
    [StaticConstructorOnStartup]
    public class ResetButtonGizmo : Command_Action
    {
        private static readonly Texture2D ResetIcon = ContentFinder<Texture2D>.Get("UI/Commands/ViewQuest");
        private readonly ThingWithComps parent;

        public ResetButtonGizmo(ThingWithComps parent)
        {
            this.parent = parent;
            defaultLabel = Translations.ForceReset.Translate();
            defaultDesc = Translations.ForceResetDescription.Translate();
            icon = ResetIcon;
            action = ClickAction;
        }

        public override bool Visible => LocksSettings.debugButton && LockUtility.ShouldGizmoBeVisible(parent);

        private void ClickAction()
        {
            SoundDefOf.Tick_Low.PlayOneShotOnCamera();
            CopyUtils.ResetLock(parent);
        }
    }
}
