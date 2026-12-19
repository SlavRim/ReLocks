using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;

namespace Locks
{
    /// <summary>Warns about pending lock changes no colonist is able to carry out.</summary>
    internal class Alert_LocksCantBeChanged : Alert
    {
        private readonly List<Thing> culprits = new List<Thing>();

        public Alert_LocksCantBeChanged()
        {
            defaultLabel = "Locks_AlertLocksCantBeChanged".Translate();
            defaultExplanation = "Locks_AlertLocksCantBeChangedDefaultDesc".Translate();
        }

        private List<Thing> UnchangeableDoors
        {
            get
            {
                culprits.Clear();
                var workType = LockUtility.WorkType;
                foreach (var map in Find.Maps)
                {
                    var workers = map.mapPawns.FreeColonistsSpawned
                        .Where(pawn => pawn.workSettings != null &&
                                       (workType == null || pawn.workSettings.WorkIsActive(workType)))
                        .ToList();
                    foreach (var designation in map.designationManager.SpawnedDesignationsOfDef(LockUtility.DesDef))
                    {
                        var data = LockUtility.GetData(designation.target.Thing as ThingWithComps);
                        if (data != null && !workers.Any(data.CanChangeLocks))
                        {
                            culprits.Add(designation.target.Thing);
                        }
                    }
                }

                return culprits;
            }
        }

        public override TaggedString GetExplanation()
        {
            var stringBuilder = new StringBuilder();
            foreach (var current in UnchangeableDoors)
            {
                stringBuilder.AppendLine("  - " + current.LabelCap);
            }

            return "Locks_AlertLocksCantBeChangedDesc".Translate(stringBuilder.ToString());
        }

        public override AlertReport GetReport()
        {
            return AlertReport.CulpritsAre(UnchangeableDoors);
        }
    }
}
