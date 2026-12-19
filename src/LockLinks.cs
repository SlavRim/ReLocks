using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Locks
{
    /// <summary>
    ///   Doors can be linked so they share lock settings. A link is a group id saved on each door's lock comp;
    ///   members are the player doors on the same map with the same id. Doors in other places (minified, in a
    ///   caravan, on another map) keep their id and pick the group's settings up again when they are installed.
    /// </summary>
    public static class LockLinks
    {
        public const int None = 0;

        public static int GroupOf(ThingWithComps door)
        {
            return door?.GetComp<CompLock>()?.LinkGroup ?? None;
        }

        public static bool IsLinked(ThingWithComps door)
        {
            return GroupOf(door) != None;
        }

        /// <summary>The spawned doors on the door's map that share its link group, optionally including the door.</summary>
        public static List<ThingWithComps> Members(ThingWithComps door, bool includeSelf)
        {
            var result = new List<ThingWithComps>();
            if (door == null)
            {
                return result;
            }

            var group = GroupOf(door);
            if (group == None || !door.Spawned)
            {
                if (includeSelf)
                {
                    result.Add(door);
                }

                return result;
            }

            if (includeSelf)
            {
                result.Add(door);
            }

            result.AddRange(MembersOf(door.Map, group).Where(member => member != door));
            return result;
        }

        public static IEnumerable<ThingWithComps> MembersOf(Map map, int group)
        {
            if (map == null || group == None)
            {
                yield break;
            }

            var buildings = map.listerBuildings.allBuildingsColonist;
            for (var i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] is ThingWithComps door && GroupOf(door) == group)
                {
                    yield return door;
                }
            }
        }

        /// <summary>A link group id no door is using. Ids are never reused, so an old door can't join a new group.</summary>
        public static int NewGroup()
        {
            var highest = None;
            if (Find.Maps != null)
            {
                foreach (var map in Find.Maps)
                {
                    foreach (var building in map.listerBuildings.allBuildingsColonist)
                    {
                        highest = Math.Max(highest, GroupOf(building as ThingWithComps));
                    }
                }
            }

            var component = Current.Game?.GetComponent<LocksGameComponent>();
            var id = Math.Max(component?.nextLinkGroup ?? 1, highest + 1);
            if (component != null)
            {
                component.nextLinkGroup = id + 1;
            }

            return id;
        }
    }

    public class LocksGameComponent : GameComponent
    {
        public int nextLinkGroup = 1;

        public LocksGameComponent(Game game)
        {
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref nextLinkGroup, ScribePrefix.Locks + "NextLinkGroup", 1);
        }
    }
}
