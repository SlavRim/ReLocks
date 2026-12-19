using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Locks
{
    /// <summary>
    ///   Makes sure every door has exactly one lock component and one lock tab. The XML patches only reach defs whose
    ///   thingClass is spelled out in XML, which misses door subclasses inherited from other defs (blast doors, vac
    ///   barriers, ...) and can add duplicates when a def inherits the comp and is also patched directly.
    /// </summary>
    public static class LockDefsSetup
    {
        public static void Run()
        {
            var added = 0;
            foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                try
                {
                    if (ShouldHaveLock(def) && !def.comps.Any(props => props is CompProperties_Lock))
                    {
                        def.comps.Add(new CompProperties_Lock());
                        added++;
                    }

                    if (!def.comps.Any(props => props is CompProperties_Lock))
                    {
                        continue;
                    }

                    RemoveDuplicateComps(def);
                    EnsureLockTab(def);
                }
                catch (Exception e)
                {
                    Log.Error($"Locks: could not set up lock for {def.defName}: {e}");
                }
            }

            if (added > 0)
            {
                Log.Message($"Locks: added locks to {added} door types");
            }
        }

        private static bool ShouldHaveLock(ThingDef def)
        {
            var thingClass = def.thingClass;
            if (def.IsBlueprint || def.IsFrame || thingClass == null || !typeof(Building_Door).IsAssignableFrom(thingClass))
            {
                return false;
            }

#if RW_1_5_OR_GREATER
            // Jammed doors can't be opened at all, so a lock means nothing there.
            if (typeof(Building_JammedDoor).IsAssignableFrom(thingClass))
            {
                return false;
            }
#endif

#if RW_1_6_OR_GREATER
            // Hackable doors defer to the base check once hacked.
            if (typeof(Building_HackableDoor).IsAssignableFrom(thingClass))
            {
                return true;
            }
#endif

            // Door classes that replace the access check entirely would ignore the lock settings.
            var method = thingClass.GetMethod(nameof(Building_Door.PawnCanOpen), new[] { typeof(Pawn) });
            return method != null && method.DeclaringType == typeof(Building_Door);
        }

        private static void RemoveDuplicateComps(ThingDef def)
        {
            var first = true;
            def.comps.RemoveAll(props =>
            {
                if (!(props is CompProperties_Lock))
                {
                    return false;
                }

                if (first)
                {
                    first = false;
                    return false;
                }

                return true;
            });
        }

        private static void EnsureLockTab(ThingDef def)
        {
            if (def.inspectorTabs == null)
            {
                def.inspectorTabs = new List<Type>();
            }

            def.inspectorTabs.RemoveAll(type => type == typeof(ITab_Lock));
            def.inspectorTabs.Add(typeof(ITab_Lock));

            if (def.inspectorTabsResolved == null)
            {
                def.inspectorTabsResolved = new List<InspectTabBase>();
            }

            def.inspectorTabsResolved.RemoveAll(tab => tab is ITab_Lock);
            def.inspectorTabsResolved.Add(InspectTabManager.GetSharedInstance(typeof(ITab_Lock)));
        }
    }
}
