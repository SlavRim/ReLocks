using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Locks
{
    public class JobDriver_ToggleLock : JobDriver
    {
        private ThingWithComps Door => (ThingWithComps)job.GetTarget(TargetIndex.A).Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Map.designationManager.DesignationOn(TargetThingA, LockUtility.DesDef) == null);
            this.FailOn(() => !(LockUtility.GetData(Door)?.CanChangeLocks(pawn) ?? false));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(15).FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch)
                .WithProgressBarToilDelay(TargetIndex.A);
#if RW_1_4_OR_GREATER
            var toil = ToilMaker.MakeToil("Locks_ToggleLock");
#else
            var toil = new Toil();
#endif
            toil.initAction = delegate
            {
                var door = Door;
                var data = LockUtility.GetData(door);
                if (data == null)
                {
                    return;
                }

                data.CurrentState.CopyFrom(data.WantedState);
                SoundDefOf.FlickSwitch.PlayOneShot(new TargetInfo(door.Position, door.Map));
                LockUtility.UpdateLockDesignation(door);
            };
            toil.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return toil;
        }
    }
}
