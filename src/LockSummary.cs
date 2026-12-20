namespace Locks;

/// <summary>The pages of the lock settings dialog. Summary lines point at the page that edits them.</summary>
public enum LockPage
{
    General,
    Colonists,
    Slaves,
    Prisoners,
    Visitors,
    Animals,
    Mechs
}

/// <summary>One line of a lock summary: what it says, its tooltip and the dialog page that changes it.</summary>
public struct SummaryLine
{
    public LockPage Page;
    public string Label;
    public string? Tooltip;

    public SummaryLine(LockPage page, string label, string? tooltip = null)
    {
        Page = page;
        Label = label;
        Tooltip = tooltip;
    }
}

/// <summary>Human readable descriptions of lock settings, shared by the inspector tab and the settings dialog.</summary>
public static class LockSummary
{
    /// <summary>The dialog pages that matter for <paramref name="state" /> with the active DLCs.</summary>
    public static List<LockPage> PagesFor(LockState state)
    {
        var pages = new List<LockPage> { LockPage.General };
        if (!state.Locked)
        {
            // Animal rules apply to unlocked doors too; everything else only matters while the door is locked.
            pages.Add(LockPage.Animals);
            return pages;
        }

        pages.Add(LockPage.Colonists);
        if (ModsConfig.IdeologyActive)
        {
            pages.Add(LockPage.Slaves);
        }

        pages.Add(LockPage.Prisoners);
        pages.Add(LockPage.Visitors);
        pages.Add(LockPage.Animals);

        if (LockUtility.BiotechActive)
        {
            pages.Add(LockPage.Mechs);
        }

        return pages;
    }

    public static string PageLabel(LockPage page)
    {
        switch (page)
        {
            case LockPage.Colonists:
                return Translations.ColonistRow.Translate();
            case LockPage.Slaves:
                return Translations.SlavesRow.Translate();
            case LockPage.Prisoners:
                return Translations.PrisonersRow.Translate();
            case LockPage.Visitors:
                return Translations.VisitorsRow.Translate();
            case LockPage.Animals:
                return Translations.AnimalsRow.Translate();
            case LockPage.Mechs:
                return Translations.MechsRow.Translate();
            default:
                return Translations.GeneralRow.Translate();
        }
    }

    /// <summary>A word or two for the dialog menu, e.g. "Any" or "3 selected".</summary>
    public static string ShortStatus(LockState state, LockPage page)
    {
        switch (page)
        {
            case LockPage.Colonists:
                return ShortStatus(state.ColonistDoor);
            case LockPage.Slaves:
                return ShortStatus(state.SlaveAllowed);
            case LockPage.Prisoners:
                return ShortStatus(state.PrisonerDoor);
            case LockPage.Visitors:
                return (state.Mode == LockMode.Allies ? Translations.Any : Translations.None).Translate();
            case LockPage.Animals:
                return AnimalShortStatus(state.AnimalDoor);
            case LockPage.Mechs:
                return MechShortStatus(state.MechanoidDoor);
            default:
                return (state.Locked ? Translations.Locked : Translations.Unlocked).Translate();
        }
    }

    private static string ShortStatus(DoorAllowed allowed)
    {
        string status;
        if (allowed.Any)
        {
            status = Translations.Any.Translate();
        }
        else if (allowed.RoomOwners)
        {
            status = Translations.RoomOwners.Translate();
        }
        else if (allowed.Wardens)
        {
            status = Translations.Wardens.Translate();
        }
        else
        {
            var count = allowed.LivingAllowedPawns.Count();
            status = count == 0 ? Translations.None.Translate().ToString() : Translations.SelectedCount.Translate(count).ToString();
        }

        return allowed.ChildLock ? status + ", " + Translations.ChildLockShort.Translate() : status;
    }

    private static string AnimalShortStatus(AnimalDoor animals)
    {
        if (!animals.Allowed)
        {
            return Translations.None.Translate();
        }

        if (animals.PensDoor)
        {
            return Translations.PensDoor.Translate();
        }

        return (animals.OnlyPets ? Translations.PetDoor : Translations.Any).Translate();
    }

    private static string MechShortStatus(MechanoidDoor mechs)
    {
        if (mechs.Any)
        {
            return Translations.Any.Translate();
        }

        if (mechs.OnlyMechanitorsMechs)
        {
            return Translations.MechanitorsOwned.Translate();
        }

        var count = mechs.AllowedMechanoids?.Count ?? 0;
        return count == 0 ? Translations.None.Translate().ToString() : Translations.SelectedCount.Translate(count).ToString();
    }

    /// <summary>
    ///   Every line of the summary of <paramref name="state" />, without the locked state itself.
    ///   <paramref name="roomOwners" /> fills the tooltip of "room owners" lines.
    /// </summary>
    public static List<SummaryLine> Lines(LockState state, IReadOnlyList<Pawn> roomOwners)
    {
        var lines = new List<SummaryLine>();
        if (state.Locked)
        {
            lines.Add(new SummaryLine(LockPage.Visitors,
                (state.Mode == LockMode.Allies ? Translations.Allies : Translations.ColonyOnly).Translate(),
                (state.Mode == LockMode.Allies ? Translations.VisitorsAnyDescription : Translations.VisitorsNoneDescription)
                .Translate()));
            lines.Add(PawnLine(LockPage.Colonists, state.ColonistDoor, roomOwners, Translations.AnyColonistAllowed,
                Translations.ColonistNone, Translations.FewColonist, Translations.AllowedColonist,
                Translations.RoomOwnersColonist));

            if (ModsConfig.IdeologyActive)
            {
                lines.Add(PawnLine(LockPage.Slaves, state.SlaveAllowed, roomOwners, Translations.AnySlaveAllowed,
                    Translations.SlaveNone, Translations.FewSlave, Translations.AllowedSlaves,
                    Translations.RoomOwnersSlave));
            }

            lines.Add(PawnLine(LockPage.Prisoners, state.PrisonerDoor, roomOwners, Translations.AnyPrisonerAllowed,
                Translations.PrisonerNone, Translations.FewPrisoner, Translations.AllowedPrisoners,
                Translations.RoomOwnersPrisoner));
            lines.Add(ChildLockLine(state));
        }

        lines.Add(new SummaryLine(LockPage.Animals, AnimalLabel(state.AnimalDoor), AnimalDescription(state.AnimalDoor)));

        if (state.Locked && LockUtility.BiotechActive)
        {
            lines.Add(MechLine(state.MechanoidDoor));
        }

        if (!state.LetTrappedOut)
        {
            lines.Add(new SummaryLine(LockPage.General, Translations.TrappedStayIn.Translate(),
                Translations.LetTrappedOutDescription.Translate()));
        }

        // Off is the default for hostiles, so only the exception is worth a line.
        if (state.LetTrappedHostilesOut)
        {
            lines.Add(new SummaryLine(LockPage.General, Translations.TrappedHostilesLetOut.Translate(),
                Translations.LetTrappedHostilesOutDescription.Translate()));
        }

        if (state.Locked && !state.EmergencyAccess)
        {
            lines.Add(new SummaryLine(LockPage.General, Translations.NoEmergencyAccess.Translate(),
                Translations.EmergencyAccessDescription.Translate()));
        }

        if (state.Locked && !state.DraftedIgnoreLock)
        {
            lines.Add(new SummaryLine(LockPage.General, Translations.DraftedFollowLock.Translate(),
                Translations.DraftedIgnoreLockDescription.Translate()));
        }

        if (state.Locked && !state.AllowDesignatedWork)
        {
            lines.Add(new SummaryLine(LockPage.General, Translations.NoDesignatedWork.Translate(),
                Translations.AllowDesignatedWorkDescription.Translate()));
        }

        if (state.Preference != DoorPreference.Normal)
        {
            lines.Add(new SummaryLine(LockPage.General,
                Translations.PreferenceSummary.Translate(state.Preference.LabelKey().Translate()),
                state.Preference.DescriptionKey().Translate()));
        }

        return lines;
    }

    private static SummaryLine PawnLine(LockPage page, DoorAllowed allowed, IReadOnlyList<Pawn>? roomOwners,
        string anyKey, string noneKey, string fewKey, string tooltipKey, string roomOwnersKey)
    {
        if (allowed.Any)
        {
            return new SummaryLine(page, anyKey.Translate());
        }

        var pawns = allowed.LivingAllowedPawns.ToList();
        if (allowed.RoomOwners)
        {
            var everyone = (roomOwners ?? new List<Pawn>()).Where(pawn => pawn is not null).Concat(pawns).Distinct()
                .ToList();
            var ownerNames = everyone.Count > 0
                ? string.Join("\n", everyone.Select(pawn => pawn.LabelShort))
                : Translations.RoomOwnersNone.Translate().ToString();
            return new SummaryLine(page, roomOwnersKey.Translate(), tooltipKey.Translate(ownerNames));
        }

        if (allowed.Wardens)
        {
            // Only colonists get this choice.
            var tooltip = Translations.WardensDescription.Translate().ToString();
            if (pawns.Count > 0)
            {
                tooltip += "\n\n" + Translations.RoomOwnersExtra.Translate() + "\n" +
                           string.Join("\n", pawns.Select(pawn => pawn.LabelShort));
            }

            return new SummaryLine(page, Translations.WardensColonist.Translate(), tooltip);
        }

        if (pawns.Count == 0)
        {
            return new SummaryLine(page, noneKey.Translate());
        }

        var names = string.Join("\n", pawns.Select(pawn => pawn.LabelShort));
        return new SummaryLine(page, fewKey.Translate(pawns.Count), tooltipKey.Translate(names));
    }

    private static SummaryLine MechLine(MechanoidDoor mechs)
    {
        if (mechs.Any)
        {
            return new SummaryLine(LockPage.Mechs, Translations.AnyMechanoidAllowed.Translate());
        }

        if (mechs.OnlyMechanitorsMechs)
        {
            return new SummaryLine(LockPage.Mechs, Translations.OnlyMechanitorsMechs.Translate(),
                Translations.MechanitorsHint.Translate());
        }

        var allowed = mechs.AllowedMechanoids ?? [];
        var names = string.Join("\n", allowed.Select(defName =>
            DefDatabase<PawnKindDef>.GetNamedSilentFail(defName)?.LabelCap.ToString() ?? defName));
        return new SummaryLine(LockPage.Mechs, Translations.OnlyAllowedMechs.Translate(allowed.Count),
            allowed.Count > 0 ? Translations.AllowedMechsToolTip.Translate(names).ToString() : null);
    }

    private static SummaryLine ChildLockLine(LockState state)
    {
        var groups = new List<string>();
        var page = LockPage.Colonists;
        if (state.ColonistDoor.ChildLock)
        {
            groups.Add(Translations.GroupColonists.Translate());
        }

        if (state.SlaveAllowed.ChildLock && ModsConfig.IdeologyActive)
        {
            page = groups.Count == 0 ? LockPage.Slaves : page;
            groups.Add(Translations.GroupSlaves.Translate());
        }

        if (state.PrisonerDoor.ChildLock)
        {
            page = groups.Count == 0 ? LockPage.Prisoners : page;
            groups.Add(Translations.GroupPrisoners.Translate());
        }

        var label = groups.Count == 0
            ? Translations.ChildrenLockDisabled.Translate().ToString()
            : Translations.ChildLockFor.Translate(string.Join(", ", groups)).ToString();
        return new SummaryLine(page, label, Translations.ChildLockSummaryDescription.Translate(Options.LocksSettings.childLockAge));
    }

    public static string AnimalLabel(AnimalDoor animalDoor)
    {
        if (!animalDoor.Allowed)
        {
            return Translations.NoneAnimalLabel.Translate();
        }

        if (animalDoor.PensDoor)
        {
            return Translations.PensDoorLabel.Translate();
        }

        return animalDoor.OnlyPets ? Translations.OnlyPetLabel.Translate() : Translations.AnyAnimalLabel.Translate();
    }

    public static string AnimalDescription(AnimalDoor animalDoor)
    {
        if (!animalDoor.Allowed)
        {
            return Translations.AnimalsNoneDescription.Translate();
        }

        if (animalDoor.PensDoor)
        {
            return Translations.TabPensDoorDescription.Translate();
        }

        return animalDoor.OnlyPets ? Translations.AnimalsPetsDescription.Translate() : Translations.AnimalsAnyDescription.Translate();
    }

    /// <summary>
    ///   The pending-change line: empty when nothing is pending. <paramref name="blocked" /> is set when no
    ///   colonist on the map can carry the change out.
    /// </summary>
    public static string? PendingChange(ThingWithComps? door, out bool blocked)
    {
        blocked = false;
        var data = LockUtility.GetData(door);
        if (door is null || data is null || !data.NeedChange)
        {
            return null;
        }

        blocked = !LockUtility.AnyoneCanApplyChange(door);
        if (blocked)
        {
            return Translations.PendingBlocked.Translate();
        }

        return data.CurrentState.Locked != data.WantedState.Locked
            ? (data.WantedState.Locked ? Translations.PendingLock : Translations.PendingUnlock).Translate()
            : Translations.PendingSettings.Translate();
    }

    /// <summary>A summary line's tooltip followed by the "click to edit" hint.</summary>
    public static string WithEditHint(string? tooltip)
    {
        string hint = Translations.ClickToEdit.Translate();
        return tooltip.NullOrEmpty() ? hint : tooltip + "\n\n" + hint;
    }

    /// <summary>The number of doors linked with <paramref name="door" /> on its map, not counting itself.</summary>
    public static int LinkedCount(ThingWithComps door)
    {
        return LockLinks.IsLinked(door) ? LockLinks.Members(door, includeSelf: false).Count : 0;
    }
}