using System.Text;
using Locks.Options;
using RimWorld;
using UnityEngine;
using Verse;

namespace Locks.Commands
{
    [StaticConstructorOnStartup]
    public class DebugButtonGizmo : Command_Target
    {
        private static readonly Texture2D QuestionMark = ContentFinder<Texture2D>.Get("UI/Commands/ViewQuest");
        private readonly ThingWithComps parent;

        public DebugButtonGizmo(ThingWithComps parent)
        {
            this.parent = parent;
            targetingParams = new TargetingParameters
            {
                canTargetPawns = true,
                canTargetBuildings = false,
                canTargetItems = false
            };
            action = PerformAction;
            defaultLabel = Translations.DebugCheck.Translate();
            defaultDesc = Translations.DebugCheckDescription.Translate();
            icon = QuestionMark;
        }

        public override bool Visible => LocksSettings.debugButton && LockUtility.ShouldGizmoBeVisible(parent);

        // Only one targeter can run at a time: check against the clicked door only.
        public override bool InheritInteractionsFrom(Gizmo other)
        {
            return false;
        }

        private void PerformAction(LocalTargetInfo target)
        {
            if (parent != null && target.Pawn != null)
            {
                var builder = new StringBuilder();
                var result = LockUtility.PawnCanOpenLogged(parent, target.Pawn, builder);
                Find.WindowStack.Add(new DebugDialog(parent, target.Pawn, builder, result));
            }
            else
            {
                Messages.Message(Translations.DebugNoPawn.Translate(), MessageTypeDefOf.RejectInput, false);
            }
        }
    }
}
