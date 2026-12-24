using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using Locks.Debug;
using Verse;

namespace Locks;

public enum LockMode
{
    Allies,
    Colony
}

/// <summary>
///   Who of a group (colonists, slaves, prisoners) may pass. Built with an object initializer:
///   <c>new DoorAllowed { Any = false, RoomOwners = true }</c>. The members are fields, not properties, because
///   saving, Multiplayer sync and the dialog's checkboxes pass them by <c>ref</c>.
/// </summary>
public struct DoorAllowed : IEquatable<DoorAllowed>, IMarkdown
{
    /// <summary>Everyone of the group may pass.</summary>
    public required bool Any;

    /// <summary>
    ///   Owners of the beds in the rooms next to the door may pass, see <see cref="LockData.RoomOwners" />.
    ///   Pawns in <see cref="AllowedPawns" /> may pass too.
    /// </summary>
    public bool RoomOwners;

    /// <summary>Children of this group (younger than the child lock age setting) may not pass.</summary>
    public bool ChildLock;

    /// <summary>
    ///   Pawns assigned to warden work may pass, see <see cref="IsWarden" />. Pawns in <see cref="AllowedPawns" /> may
    ///   pass too. Offered for colonists only.
    /// </summary>
    public bool Wardens;

    /// <summary>Pawns that may pass whatever the other settings say.</summary>
    public List<Pawn>? AllowedPawns = [];

    public DoorAllowed()
    {
    }

    /// <summary>A copy with its own <see cref="AllowedPawns" /> list.</summary>
    [SetsRequiredMembers]
    public DoorAllowed(DoorAllowed copy)
    {
        Any = copy.Any;
        RoomOwners = copy.RoomOwners;
        ChildLock = copy.ChildLock;
        Wardens = copy.Wardens;
        AllowedPawns = copy.AllowedPawns is not null ? [.. copy.AllowedPawns] : [];
    }

    /// <param name="pawn">The pawn that wants to pass.</param>
    /// <param name="roomOwners">Owners of the rooms next to the door, used when <see cref="RoomOwners" /> is set.</param>
    public bool IsAllowed(Pawn pawn, IReadOnlyList<Pawn>? roomOwners)
    {
        if (Any || (AllowedPawns?.Contains(pawn) ?? false) || (Wardens && IsWarden(pawn)))
        {
            return true;
        }

        if (!RoomOwners || roomOwners is null)
        {
            return false;
        }

        // Nobody owns the rooms (an unassigned bedroom, or no bedroom at all): nobody could ever get in, so the
        // door lets everyone of this group pass until someone claims a bed.
        if (roomOwners.Count == 0)
        {
            return true;
        }

        for (var i = 0; i < roomOwners.Count; i++)
        {
            if (roomOwners[i] == pawn)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///   Whether <paramref name="pawn" /> does warden work: it is turned on in the work tab, as for
    ///   <see cref="DesignatedWork" />. Changing work priorities clears the pawn's cached reachability.
    /// </summary>
    public static bool IsWarden(Pawn pawn)
    {
        var settings = pawn.workSettings;
        return settings is not null && settings.EverWork && WorkTypeDefOf.Warden is { } warden &&
               settings.WorkIsActive(warden);
    }

    /// <summary>
    ///   Replaces a missing list and drops entries that can't be used any more: null (a pawn that failed to load)
    ///   and discarded pawns. A discarded pawn is gone from the game, and saving a reference to it would log
    ///   errors on the next load.
    /// </summary>
    public void EnsureInitialized()
    {
        if (AllowedPawns is null)
        {
            AllowedPawns = [];
        }
        else
        {
            AllowedPawns.RemoveAll(pawn => pawn is null || pawn.Discarded);
        }
    }

    /// <summary>The allowed pawns that can still use a door: not dead, not destroyed.</summary>
    public IEnumerable<Pawn> LivingAllowedPawns =>
        AllowedPawns?.Where(pawn => pawn is not null && !pawn.Dead && !pawn.Destroyed) ?? [];

    public bool Equals(DoorAllowed other)
    {
        return Any == other.Any && RoomOwners == other.RoomOwners && ChildLock == other.ChildLock &&
               Wardens == other.Wardens && LockUtility.Equals(AllowedPawns, other.AllowedPawns);
    }

    public override bool Equals(object? obj)
    {
        return obj is DoorAllowed other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            var hashCode = Any.GetHashCode();
            hashCode = (hashCode * 397) ^ RoomOwners.GetHashCode();
            hashCode = (hashCode * 397) ^ ChildLock.GetHashCode();
            hashCode = (hashCode * 397) ^ Wardens.GetHashCode();
            hashCode = (hashCode * 397) ^ (AllowedPawns?.Count ?? 0);
            return hashCode;
        }
    }

    public StringBuilder ToMarkdown()
    {
        var builder = new StringBuilder();
        builder.AppendLine("|Name|Value|");
        builder.AppendLine("|----|----|");
        builder.AppendLine($"|Any|{Any}|");
        builder.AppendLine($"|RoomOwners|{RoomOwners}|");
        builder.AppendLine($"|ChildLock|{ChildLock}|");
        builder.AppendLine($"|Wardens|{Wardens}|");
        builder.AppendLine();
        builder.AppendLine("Allowed pawns:");
        AllowedPawns?.ForEach(pawn => builder.AppendLine($"- {pawn?.Name}({pawn})"));
        return builder;
    }
}

/// <summary>
///   Which mechanoids may pass. Built with an object initializer, e.g.
///   <c>new MechanoidDoor { Any = false, OnlyMechanitorsMechs = true }</c>. Fields, not properties: they are passed by
///   <c>ref</c>, as in <see cref="DoorAllowed" />.
/// </summary>
public struct MechanoidDoor : IEquatable<MechanoidDoor>, IMarkdown
{
    /// <summary>Every mechanoid may pass.</summary>
    public required bool Any;

    /// <summary>Mechanoids whose overseer may pass as a colonist.</summary>
    public bool OnlyMechanitorsMechs;

    /// <summary>Mechanoid kinds (<see cref="PawnKindDef" /> names) that may pass.</summary>
    public List<string>? AllowedMechanoids = [];

    public MechanoidDoor()
    {
    }

    /// <summary>A copy with its own <see cref="AllowedMechanoids" /> list.</summary>
    [SetsRequiredMembers]
    public MechanoidDoor(MechanoidDoor copy)
    {
        Any = copy.Any;
        OnlyMechanitorsMechs = copy.OnlyMechanitorsMechs;
        AllowedMechanoids = copy.AllowedMechanoids is not null ? [.. copy.AllowedMechanoids] : [];
    }

    public void EnsureInitialized()
    {
        if (AllowedMechanoids is null)
        {
            AllowedMechanoids = [];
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

    public override bool Equals(object? obj)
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

/// <summary>
///   Which animals may pass. Built with an object initializer, e.g. <c>new AnimalDoor { Allowed = true, OnlyPets = true }</c>.
///   Fields, not properties: they are passed by <c>ref</c>, as in <see cref="DoorAllowed" />.
/// </summary>
public struct AnimalDoor : IEquatable<AnimalDoor>, IMarkdown
{
    /// <summary>Animals may pass at all.</summary>
    public required bool Allowed;

    /// <summary>A pet door: only the door faction's small animals may pass (<c>LockUtility.MaxPetSize</c>).</summary>
    public bool OnlyPets;

    /// <summary>A pen gate: animals that stay in pens (roamers) may not pass, as with vanilla fence gates.</summary>
    public bool PensDoor;

    public AnimalDoor()
    {
    }

    [SetsRequiredMembers]
    public AnimalDoor(AnimalDoor copy)
    {
        Allowed = copy.Allowed;
        OnlyPets = copy.OnlyPets;
        PensDoor = copy.PensDoor;
    }

    public bool Equals(AnimalDoor other)
    {
        return Allowed == other.Allowed && OnlyPets == other.OnlyPets && PensDoor == other.PensDoor;
    }

    public override bool Equals(object? obj)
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
    public AnimalDoor AnimalDoor;
    public MechanoidDoor MechanoidDoor;
    public DoorAllowed ColonistDoor;
    public DoorAllowed SlaveAllowed;

    /// <summary>The colony's prisoners. They follow the physical lock (current state), like before a change.</summary>
    public DoorAllowed PrisonerDoor;

    /// <summary>
    ///   Pawns that got through while the door stood open for someone else may use it to get back out. See
    ///   <see cref="ExitPasses" />.
    /// </summary>
    public bool LetTrappedOut;

    /// <summary>The same as <see cref="LetTrappedOut" />, for pawns hostile to the door. Off by default.</summary>
    public bool LetTrappedHostilesOut;

    /// <summary>
    ///   Colonists and slaves may pass while a room next to the door has a fire or someone downed to rescue. See
    ///   <see cref="Locks.EmergencyAccess" />. On by default.
    /// </summary>
    public bool EmergencyAccess;

    /// <summary>Drafted pawns of the door's faction pass whatever the other settings. On by default.</summary>
    public bool DraftedIgnoreLock;

    /// <summary>
    ///   The colony's workers may pass to do ordered work (repairs, designations...) in a room next to the door. See
    ///   <see cref="DesignatedWork" />. On by default.
    /// </summary>
    public bool AllowDesignatedWork;

    /// <summary>How much pawns avoid this door on their way somewhere. See <see cref="DoorPreferenceUtility" />.</summary>
    public DoorPreference Preference;

    /// <summary>The settings of a new door: locked, but open to everyone of the colony and its allies.</summary>
    public static LockState DefaultConfiguration()
    {
        return new LockState
        {
            Mode = LockMode.Allies,
            Locked = true,
            AnimalDoor = new AnimalDoor { Allowed = true },
            ColonistDoor = new DoorAllowed { Any = true },
            SlaveAllowed = new DoorAllowed { Any = true },
            PrisonerDoor = new DoorAllowed { Any = false },
            MechanoidDoor = new MechanoidDoor { Any = true },
            LetTrappedOut = true,
            LetTrappedHostilesOut = false,
            EmergencyAccess = true,
            DraftedIgnoreLock = true,
            AllowDesignatedWork = true,
            Preference = default
        };
    }

    public bool Private => !ColonistDoor.Any;

    public bool UsesRoomOwners => ColonistDoor.RoomOwners || SlaveAllowed.RoomOwners || PrisonerDoor.RoomOwners;

    /// <summary>
    ///   The rules of the group a member of the door's faction belongs to: slaves follow
    ///   <see cref="SlaveAllowed" />, everyone else <see cref="ColonistDoor" />.
    /// </summary>
    public DoorAllowed RulesForMember(Pawn? pawn)
    {
        return pawn is not null && pawn.IsSlave ? SlaveAllowed : ColonistDoor;
    }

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
        LetTrappedOut = copy.LetTrappedOut;
        LetTrappedHostilesOut = copy.LetTrappedHostilesOut;
        EmergencyAccess = copy.EmergencyAccess;
        DraftedIgnoreLock = copy.DraftedIgnoreLock;
        AllowDesignatedWork = copy.AllowDesignatedWork;
        Preference = copy.Preference;

        ColonistDoor = new DoorAllowed(copy.ColonistDoor);
        SlaveAllowed = new DoorAllowed(copy.SlaveAllowed);
        PrisonerDoor = new DoorAllowed(copy.PrisonerDoor);
        AnimalDoor = new AnimalDoor(copy.AnimalDoor);
        MechanoidDoor = new MechanoidDoor(copy.MechanoidDoor);
    }

    public void EnsureInitialized()
    {
        ColonistDoor.EnsureInitialized();
        SlaveAllowed.EnsureInitialized();
        PrisonerDoor.EnsureInitialized();
        MechanoidDoor.EnsureInitialized();
    }

    public bool Equals(LockState other)
    {
        return Mode == other.Mode && Locked == other.Locked && LetTrappedOut == other.LetTrappedOut &&
               LetTrappedHostilesOut == other.LetTrappedHostilesOut && EmergencyAccess == other.EmergencyAccess &&
               DraftedIgnoreLock == other.DraftedIgnoreLock && AllowDesignatedWork == other.AllowDesignatedWork &&
               Preference == other.Preference &&
               AnimalDoor.Equals(other.AnimalDoor) && MechanoidDoor.Equals(other.MechanoidDoor) &&
               ColonistDoor.Equals(other.ColonistDoor) && SlaveAllowed.Equals(other.SlaveAllowed) &&
               PrisonerDoor.Equals(other.PrisonerDoor);
    }

    public override bool Equals(object? obj)
    {
        return obj is LockState other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            var hashCode = (int)Mode;
            hashCode = (hashCode * 397) ^ Locked.GetHashCode();
            hashCode = (hashCode * 397) ^ LetTrappedOut.GetHashCode();
            hashCode = (hashCode * 397) ^ LetTrappedHostilesOut.GetHashCode();
            hashCode = (hashCode * 397) ^ EmergencyAccess.GetHashCode();
            hashCode = (hashCode * 397) ^ DraftedIgnoreLock.GetHashCode();
            hashCode = (hashCode * 397) ^ AllowDesignatedWork.GetHashCode();
            hashCode = (hashCode * 397) ^ (int)Preference;
            hashCode = (hashCode * 397) ^ AnimalDoor.GetHashCode();
            hashCode = (hashCode * 397) ^ MechanoidDoor.GetHashCode();
            hashCode = (hashCode * 397) ^ ColonistDoor.GetHashCode();
            hashCode = (hashCode * 397) ^ SlaveAllowed.GetHashCode();
            hashCode = (hashCode * 397) ^ PrisonerDoor.GetHashCode();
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
        builder.AppendLine($"|LetTrappedOut|{LetTrappedOut}|");
        builder.AppendLine($"|LetTrappedHostilesOut|{LetTrappedHostilesOut}|");
        builder.AppendLine($"|EmergencyAccess|{EmergencyAccess}|");
        builder.AppendLine($"|DraftedIgnoreLock|{DraftedIgnoreLock}|");
        builder.AppendLine($"|AllowDesignatedWork|{AllowDesignatedWork}|");
        builder.AppendLine($"|Preference|{Preference}|");
        builder.AppendLine("### AnimalDoor");
        builder.Append(AnimalDoor.ToMarkdown());
        builder.AppendLine("### ColonistDoor");
        builder.Append(ColonistDoor.ToMarkdown());
        builder.AppendLine("### SlaveAllowed");
        builder.Append(SlaveAllowed.ToMarkdown());
        builder.AppendLine("### PrisonerDoor");
        builder.Append(PrisonerDoor.ToMarkdown());
        builder.AppendLine("### MechanoidDoor");
        builder.Append(MechanoidDoor.ToMarkdown());
        return builder;
    }

    /// <summary>
    ///   Saves or loads a pawn list. Pawns the game has discarded are left out of the save: a reference to them
    ///   could not be resolved on the next load. The list itself is not changed while saving, so every
    ///   Multiplayer client keeps the same state.
    /// </summary>
    private static void LookPawns(ref List<Pawn>? pawns, string label)
    {
        if (Scribe.mode == LoadSaveMode.Saving && pawns is not null &&
            pawns.Any(pawn => pawn is null || pawn.Discarded))
        {
            var kept = pawns.Where(pawn => pawn is not null && !pawn.Discarded).ToList();
            Scribe_Collections.Look(ref kept, label, LookMode.Reference);
            return;
        }

        Scribe_Collections.Look(ref pawns, label, LookMode.Reference);
    }

    public void ExposeData(string postfix)
    {
        Scribe_Values.Look(ref Mode, $"{ScribePrefix.LockData}{nameof(Mode)}_{postfix}");
        Scribe_Values.Look(ref Locked, $"{ScribePrefix.LockData}{nameof(Locked)}_{postfix}", true);
        Scribe_Values.Look(ref LetTrappedOut, $"{ScribePrefix.LockData}{nameof(LetTrappedOut)}_{postfix}", true);
        Scribe_Values.Look(ref LetTrappedHostilesOut,
            $"{ScribePrefix.LockData}{nameof(LetTrappedHostilesOut)}_{postfix}");
        Scribe_Values.Look(ref EmergencyAccess, $"{ScribePrefix.LockData}{nameof(EmergencyAccess)}_{postfix}",
            true);
        Scribe_Values.Look(ref DraftedIgnoreLock, $"{ScribePrefix.LockData}{nameof(DraftedIgnoreLock)}_{postfix}",
            true);
        Scribe_Values.Look(ref AllowDesignatedWork,
            $"{ScribePrefix.LockData}{nameof(AllowDesignatedWork)}_{postfix}", true);
        Scribe_Values.Look(ref Preference, $"{ScribePrefix.LockData}{nameof(Preference)}_{postfix}");

        // Saves before the split had one child lock for everyone; it becomes the default of both groups.
        var legacyChildLock = false;
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            Scribe_Values.Look(ref legacyChildLock, $"{ScribePrefix.LockData}ChildLock_{postfix}");
        }

        Scribe_Values.Look(ref ColonistDoor.ChildLock, $"{ScribePrefix.LockData}ColonistChildLock_{postfix}",
            legacyChildLock);
        Scribe_Values.Look(ref SlaveAllowed.ChildLock, $"{ScribePrefix.LockData}SlaveChildLock_{postfix}",
            legacyChildLock);

        Scribe_Values.Look(ref AnimalDoor.Allowed, $"{ScribePrefix.LockData}NonAnimalDoor_{postfix}", true);
        Scribe_Values.Look(ref AnimalDoor.OnlyPets, $"{ScribePrefix.LockData}PetDoor_{postfix}");
        Scribe_Values.Look(ref AnimalDoor.PensDoor,
            $"{ScribePrefix.LockData}{nameof(AnimalDoor.PensDoor)}_{postfix}");

        Scribe_Values.Look(ref SlaveAllowed.Any, $"{ScribePrefix.LockData}SlaveDoor_{postfix}", true);
        Scribe_Values.Look(ref SlaveAllowed.RoomOwners, $"{ScribePrefix.LockData}SlaveRoomOwners_{postfix}");
        LookPawns(ref SlaveAllowed.AllowedPawns, $"{ScribePrefix.LockData}AllowedSlaves_{postfix}");

        // Saves from before this setting load as "no prisoners", which is how locked doors always behaved.
        Scribe_Values.Look(ref PrisonerDoor.Any, $"{ScribePrefix.LockData}AnyPrisoner_{postfix}");
        Scribe_Values.Look(ref PrisonerDoor.RoomOwners, $"{ScribePrefix.LockData}PrisonerRoomOwners_{postfix}");
        Scribe_Values.Look(ref PrisonerDoor.ChildLock, $"{ScribePrefix.LockData}PrisonerChildLock_{postfix}");
        LookPawns(ref PrisonerDoor.AllowedPawns, $"{ScribePrefix.LockData}AllowedPrisoners_{postfix}");

        Scribe_Values.Look(ref ColonistDoor.Any, $"{ScribePrefix.LockData}AnyColonist_{postfix}", true);
        Scribe_Values.Look(ref ColonistDoor.RoomOwners, $"{ScribePrefix.LockData}ColonistRoomOwners_{postfix}");
        Scribe_Values.Look(ref ColonistDoor.Wardens, $"{ScribePrefix.LockData}ColonistWardens_{postfix}");
        LookPawns(ref ColonistDoor.AllowedPawns, $"{ScribePrefix.LockData}Owners_{postfix}");

        Scribe_Values.Look(ref MechanoidDoor.Any, $"{ScribePrefix.LockData}AnyMech_{postfix}", true);
        Scribe_Values.Look(ref MechanoidDoor.OnlyMechanitorsMechs,
            $"{ScribePrefix.LockData}{nameof(MechanoidDoor.OnlyMechanitorsMechs)}_{postfix}", true);
        Scribe_Collections.Look(ref MechanoidDoor.AllowedMechanoids,
            $"{ScribePrefix.LockData}AllowedMechs_{postfix}", LookMode.Value);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            // Lists missing from older saves load as null, and pawns that no longer exist load as null entries.
            EnsureInitialized();
        }
    }
}