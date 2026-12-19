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
            defaultLabel = Translations.AlertLocksCantBeChanged.Translate();
            defaultExplanation = Translations.AlertLocksCantBeChangedDefaultDescription.Translate();
        }

        private List<Thing> UnchangeableDoors
        {
            get
            {
                culprits.Clear();
                foreach (var map in Find.Maps)
                {
                    List<Pawn> workers = null;
                    foreach (var designation in map.designationManager.SpawnedDesignationsOfDef(LockUtility.DesDef))
                    {
                        var data = LockUtility.GetData(designation.target.Thing as ThingWithComps);
                        if (data is null)
                        {
                            continue;
                        }

                        workers = workers ?? LockUtility.LockWorkers(map).ToList();
                        if (!workers.Any(data.CanChangeLocks))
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

            return Translations.AlertLocksCantBeChangedDescription.Translate(stringBuilder.ToString());
        }

        public override AlertReport GetReport()
        {
            return AlertReport.CulpritsAre(UnchangeableDoors);
        }
    }
}
