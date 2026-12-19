using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Locks
{
    public class WorkGiver_ToggleLock : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override Danger MaxPathDanger(Pawn pawn)
        {
            return Danger.Deadly;
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            foreach (var designation in pawn.Map.designationManager.SpawnedDesignationsOfDef(LockUtility.DesDef))
            {
                yield return designation.target.Thing;
            }
        }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !pawn.Map.designationManager.AnySpawnedDesignationOfDef(LockUtility.DesDef);
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is ThingWithComps door) || pawn.Map.designationManager.DesignationOn(t, LockUtility.DesDef) == null)
            {
                return false;
            }

            var data = LockUtility.GetData(door);
            if (data == null)
            {
                return false;
            }

            if (!data.CanChangeLocks(pawn))
            {
                JobFailReason.Is(Translations.FailOnWrongUser.Translate(pawn));
                return false;
            }

            return pawn.CanReserve(t, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(LockUtility.JobDef, t);
        }
    }
}
