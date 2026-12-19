using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Locks.Debug;
using Verse;

namespace Locks
{
    public enum LockMode
    {
        Allies,
        Colony
    }

    public struct DoorAllowed : IEquatable<DoorAllowed>, IMarkdown
    {
        public bool Any;
        public List<Pawn> AllowedPawns;

        public DoorAllowed(bool any, List<Pawn> allowedPawns = null)
        {
            Any = any;
            AllowedPawns = allowedPawns ?? new List<Pawn>();
        }

        public DoorAllowed(DoorAllowed copy) : this(copy.Any,
            copy.AllowedPawns != null ? new List<Pawn>(copy.AllowedPawns) : new List<Pawn>())
        {
        }

        public bool IsAllowed(Pawn pawn)
        {
            return Any || (AllowedPawns?.Contains(pawn) ?? false);
        }

        public void EnsureInitialized()
        {
            if (AllowedPawns == null)
            {
                AllowedPawns = new List<Pawn>();
            }
            else
            {
                AllowedPawns.RemoveAll(pawn => pawn == null);
            }
        }

        public bool Equals(DoorAllowed other)
        {
            return Any == other.Any && LockUtility.Equals(AllowedPawns, other.AllowedPawns);
        }

        public override bool Equals(object obj)
        {
            return obj is DoorAllowed other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Any.GetHashCode() * 397) ^ (AllowedPawns?.Count ?? 0);
            }
        }

        public StringBuilder ToMarkdown()
        {
            var builder = new StringBuilder();
            builder.AppendLine("|Name|Value|");
            builder.AppendLine("|----|----|");
            builder.AppendLine($"|Any|{Any}|");
            builder.AppendLine();
            builder.AppendLine("Allowed pawns:");
            AllowedPawns?.ForEach(pawn => builder.AppendLine($"- {pawn?.Name}({pawn})"));
            return builder;
        }
    }

    public struct MechanoidDoor : IEquatable<MechanoidDoor>, IMarkdown
    {
        public bool Any;
        public bool OnlyMechanitorsMechs;
        public List<string> AllowedMechanoids;

        public MechanoidDoor(bool any, bool onlyMechanitorsMechs, List<string> allowedMechanoids)
        {
            Any = any;
            OnlyMechanitorsMechs = onlyMechanitorsMechs;
            AllowedMechanoids = allowedMechanoids ?? new List<string>();
        }

        public MechanoidDoor(MechanoidDoor copy) : this(copy.Any, copy.OnlyMechanitorsMechs,
            copy.AllowedMechanoids != null ? new List<string>(copy.AllowedMechanoids) : new List<string>())
        {
        }

        public void EnsureInitialized()
        {
            if (AllowedMechanoids == null)
            {
                AllowedMechanoids = new List<string>();
            }
            else
            {
                AllowedMechanoids.RemoveAll(def => def.NullOrEmpty());
            }
        }

        public bool Equals(MechanoidDoor other)
        {
            return Any == other.Any && OnlyMechanitorsMechs == other.OnlyMechanitorsMechs &&
                   LockUtility.Equals(AllowedMechanoids, other.AllowedMechanoids);
        }

        public override bool Equals(object obj)
        {
            return obj is MechanoidDoor other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = Any.GetHashCode();
                hashCode = (hashCode * 397) ^ OnlyMechanitorsMechs.GetHashCode();
                hashCode = (hashCode * 397) ^ (AllowedMechanoids?.Count ?? 0);
                return hashCode;
            }
        }

        public StringBuilder ToMarkdown()
        {
            var builder = new StringBuilder();
            builder.AppendLine("|Name|Value|");
            builder.AppendLine("|----|----|");
            builder.AppendLine($"|Any|{Any}|");
            builder.AppendLine($"|OnlyMechanitorsMechs|{OnlyMechanitorsMechs}|");
            builder.AppendLine();
            builder.AppendLine("AllowedMechanoids:");
            AllowedMechanoids?.ForEach(def => builder.AppendLine($"- {def}"));
            return builder;
        }
    }

    public struct AnimalDoor : IEquatable<AnimalDoor>, IMarkdown
    {
        public bool Allowed;
        public bool OnlyPets;
        public bool PensDoor;

        public AnimalDoor(bool allowed, bool onlyPets, bool pensDoor)
        {
            Allowed = allowed;
            OnlyPets = onlyPets;
            PensDoor = pensDoor;
        }

        public AnimalDoor(AnimalDoor copy) : this(copy.Allowed, copy.OnlyPets, copy.PensDoor)
        {
        }

        public bool Equals(AnimalDoor other)
        {
            return Allowed == other.Allowed && OnlyPets == other.OnlyPets && PensDoor == other.PensDoor;
        }

        public override bool Equals(object obj)
        {
            return obj is AnimalDoor other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = Allowed.GetHashCode();
                hashCode = (hashCode * 397) ^ OnlyPets.GetHashCode();
                hashCode = (hashCode * 397) ^ PensDoor.GetHashCode();
                return hashCode;
            }
        }

        public StringBuilder ToMarkdown()
        {
            var builder = new StringBuilder();
            builder.AppendLine("|Name|Value|");
            builder.AppendLine("|----|----|");
            builder.AppendLine($"|Allowed|{Allowed}|");
            builder.AppendLine($"|OnlyPets|{OnlyPets}|");
            builder.AppendLine($"|PensDoor|{PensDoor}|");
            return builder;
        }
    }

    public struct LockState : IEquatable<LockState>, IMarkdown
    {
        public LockMode Mode;
        public bool Locked;
        public bool ChildLock;
        public AnimalDoor AnimalDoor;
        public MechanoidDoor MechanoidDoor;
        public DoorAllowed ColonistDoor;
        public DoorAllowed SlaveAllowed;

        public static LockState DefaultConfiguration()
        {
            return new LockState(LockMode.Allies, true, false, new AnimalDoor(true, false, false),
                new DoorAllowed(true, new List<Pawn>()), new DoorAllowed(true, new List<Pawn>()),
                new MechanoidDoor(true, false, new List<string>()));
        }

        public LockState(LockMode mode, bool locked, bool childLock, AnimalDoor animalDoor, DoorAllowed colonistDoor,
            DoorAllowed slaveAllowed, MechanoidDoor mechanoidDoor)
        {
            Mode = mode;
            Locked = locked;
            ChildLock = childLock;
            AnimalDoor = animalDoor;
            ColonistDoor = colonistDoor;
            SlaveAllowed = slaveAllowed;
            MechanoidDoor = mechanoidDoor;
        }

        public bool Private => !ColonistDoor.Any;

        /// <summary>Deep copy: the returned state shares no lists with this one.</summary>
        public LockState Clone()
        {
            var copy = new LockState();
            copy.CopyFrom(this);
            return copy;
        }

        public void CopyFrom(LockState copy)
        {
            Mode = copy.Mode;
            Locked = copy.Locked;
            ChildLock = copy.ChildLock;

            ColonistDoor = new DoorAllowed(copy.ColonistDoor);
            SlaveAllowed = new DoorAllowed(copy.SlaveAllowed);
            AnimalDoor = new AnimalDoor(copy.AnimalDoor);
            MechanoidDoor = new MechanoidDoor(copy.MechanoidDoor);
        }

        public void EnsureInitialized()
        {
            ColonistDoor.EnsureInitialized();
            SlaveAllowed.EnsureInitialized();
            MechanoidDoor.EnsureInitialized();
        }

        public bool Equals(LockState other)
        {
            return Mode == other.Mode && Locked == other.Locked && ChildLock == other.ChildLock &&
                   AnimalDoor.Equals(other.AnimalDoor) && MechanoidDoor.Equals(other.MechanoidDoor) &&
                   ColonistDoor.Equals(other.ColonistDoor) && SlaveAllowed.Equals(other.SlaveAllowed);
        }

        public override bool Equals(object obj)
        {
            return obj is LockState other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = (int)Mode;
                hashCode = (hashCode * 397) ^ Locked.GetHashCode();
                hashCode = (hashCode * 397) ^ ChildLock.GetHashCode();
                hashCode = (hashCode * 397) ^ AnimalDoor.GetHashCode();
                hashCode = (hashCode * 397) ^ MechanoidDoor.GetHashCode();
                hashCode = (hashCode * 397) ^ ColonistDoor.GetHashCode();
                hashCode = (hashCode * 397) ^ SlaveAllowed.GetHashCode();
                return hashCode;
            }
        }

        public static bool operator ==(LockState a, LockState b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(LockState a, LockState b)
        {
            return !a.Equals(b);
        }

        public StringBuilder ToMarkdown()
        {
            var builder = new StringBuilder();
            builder.AppendLine("|Name|Value|");
            builder.AppendLine("|----|----|");
            builder.AppendLine($"|Mode|{Mode}|");
            builder.AppendLine($"|Locked|{Locked}|");
            builder.AppendLine($"|ChildLock|{ChildLock}|");
            builder.AppendLine("### AnimalDoor");
            builder.Append(AnimalDoor.ToMarkdown());
            builder.AppendLine("### ColonistDoor");
            builder.Append(ColonistDoor.ToMarkdown());
            builder.AppendLine("### SlaveAllowed");
            builder.Append(SlaveAllowed.ToMarkdown());
            builder.AppendLine("### MechanoidDoor");
            builder.Append(MechanoidDoor.ToMarkdown());
            return builder;
        }

        public void ExposeData(string postfix)
        {
            Scribe_Values.Look(ref Mode, $"Locks_LockData_Mode_{postfix}");
            Scribe_Values.Look(ref Locked, $"Locks_LockData_Locked_{postfix}", true);
            Scribe_Values.Look(ref ChildLock, $"Locks_LockData_ChildLock_{postfix}");

            Scribe_Values.Look(ref AnimalDoor.Allowed, $"Locks_LockData_NonAnimalDoor_{postfix}", true);
            Scribe_Values.Look(ref AnimalDoor.OnlyPets, $"Locks_LockData_PetDoor_{postfix}");
            Scribe_Values.Look(ref AnimalDoor.PensDoor, $"Locks_LockData_PensDoor_{postfix}");

            Scribe_Values.Look(ref SlaveAllowed.Any, $"Locks_LockData_SlaveDoor_{postfix}", true);
            Scribe_Collections.Look(ref SlaveAllowed.AllowedPawns, $"Locks_LockData_AllowedSlaves_{postfix}",
                LookMode.Reference);

            Scribe_Values.Look(ref ColonistDoor.Any, $"Locks_LockData_AnyColonist_{postfix}", true);
            Scribe_Collections.Look(ref ColonistDoor.AllowedPawns, $"Locks_LockData_Owners_{postfix}",
                LookMode.Reference);

            Scribe_Values.Look(ref MechanoidDoor.Any, $"Locks_LockData_AnyMech_{postfix}", true);
            Scribe_Values.Look(ref MechanoidDoor.OnlyMechanitorsMechs,
                $"Locks_LockData_OnlyMechanitorsMechs_{postfix}", true);
            Scribe_Collections.Look(ref MechanoidDoor.AllowedMechanoids, $"Locks_LockData_AllowedMechs_{postfix}",
                LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Lists missing from older saves load as null, and pawns that no longer exist load as null entries.
                EnsureInitialized();
            }
        }
    }
}
