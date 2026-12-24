using Locks.Options;
using Verse.Sound;

namespace Locks;

/// <summary>
///   Edits the lock settings of one door, or of several at once. Each change is applied to the doors right
///   away; a colonist then has to visit each door to make it take effect.
/// </summary>
public class LockOptionsDialog : Window
{
    private const float MenuWidth = 150f;
    private const float MenuRowHeight = 46f;
    private const float RowHeight = 30f;
    private const float ListRowHeight = 40f;
    private const float BottomButtonsHeight = 38f;
    private const float CloseButtonWidth = 160f;
    private const float HeaderHeight = 36f;
    private const float Gap = 10f;
    private const float SmallButtonWidth = 70f;
    private const float PresetsButtonWidth = 140f;
    private const float RoomOwnersCacheSeconds = 1f;

    private readonly ThingWithComps door;
    private readonly List<ThingWithComps> doors;
    private readonly QuickSearchWidget quickSearchWidget = new();

    // Selections set aside when a group is switched to "any" or "none", so switching back restores them.
    private readonly Dictionary<LockPage, List<Pawn>> stashedPawns = new();
    private List<string>? stashedMechs;

    private LockState lockData;

    // The settings last given to the doors. Only an edit since then is applied, so opening the dialog on doors
    // with different settings leaves them alone until something is changed.
    private LockState appliedData;
    private LockPage page;
    private AccessMode colonistMode;
    private AccessMode slaveMode;
    private AccessMode prisonerMode;
    private MechMode mechMode;
    private List<PawnKindDef>? mechKinds;
    private Vector2 scrollPosition;
    private Vector2 generalScrollPosition;
    private float generalHeight;

    private List<Pawn>? cachedRoomOwners;
    private float roomOwnersCachedAt = float.MinValue;

    public LockOptionsDialog(ThingWithComps door, IEnumerable<ThingWithComps>? doors = null,
        LockPage initialPage = LockPage.General)
    {
        this.door = door;
        this.doors =
        [
            .. (doors ?? [])
            .Where(d => d is not null && LockUtility.GetData(d) is not null)
            .Distinct()
        ];
        if (!this.doors.Contains(door))
        {
            this.doors.Insert(0, door);
        }

        lockData = (LockUtility.GetData(door)?.WantedState ?? LockState.DefaultConfiguration()).Clone();
        lockData.EnsureInitialized();
        appliedData = lockData.Clone();
        SyncModes();
        page = initialPage;

        doCloseX = true;
        doCloseButton = false;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = true;
        draggable = true;
        forcePause = false;
    }

    private enum AccessMode
    {
        Any,
        None,
        Selected,
        RoomOwners,
        Wardens
    }

    private enum MechMode
    {
        Any,
        None,
        Mechanitors,
        Selected
    }

    public override Vector2 InitialSize => new(680f, 580f);

    private List<PawnKindDef> MechKinds => mechKinds ??= LockUtility.MechKinds();

    public override void DoWindowContents(Rect inRect)
    {
        if (door is null || door.Destroyed || LockUtility.GetData(door) is null)
        {
            Close();
            return;
        }

        var pages = LockSummary.PagesFor(lockData);
        if (!pages.Contains(page))
        {
            SetPage(LockPage.General);
        }

        DrawHeader(inRect);

        var contentTop = HeaderHeight + Gap;
        var contentHeight = inRect.height - contentTop - BottomButtonsHeight - Gap;
        var menu = new Rect(0f, contentTop, MenuWidth, contentHeight);
        var body = new Rect(MenuWidth + Gap, contentTop, inRect.width - MenuWidth - Gap, contentHeight);

        DrawMenu(menu, pages);
        Widgets.DrawMenuSection(body);
        DrawBody(body.ContractedBy(Gap));
        DrawCloseButton(inRect);
        ApplyIfChanged();

        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
    }

    #region Header and menu

    private void DrawHeader(Rect inRect)
    {
        var title = doors.Count > 1
            ? Translations.MultipleDoors.Translate(doors.Count).ToString()
            : door.LabelCap.ToString();
        var linkedCount = doors.SelectMany(d => LockLinks.Members(d, includeSelf: true)).Distinct().Count() -
                          doors.Count;
        if (linkedCount > 0)
        {
            title += " " + Translations.PlusLinked.Translate(linkedCount);
        }

        var presetsRect = new Rect(inRect.width - 30f - PresetsButtonWidth, (HeaderHeight - RowHeight) / 2f,
            PresetsButtonWidth, RowHeight);
        // Suggestions depend on where one door leads, so several doors at once get none.
        var suggested = doors.Count == 1 ? LockPresets.SuggestedFor(door) : [];
        if (suggested.Count > 0 && LockPresets.ApplyAll(suggested, lockData).Equals(lockData))
        {
            suggested = [];
        }

        var label = suggested.Count > 0
            ? Translations.ApplySuggested.Translate(LockPresets.Labels(suggested)).ToString()
            : "";
        Text.Font = GameFont.Small;
        var suggestedWidth = Mathf.Clamp(Text.CalcSize(label).x + 20f, PresetsButtonWidth, 2 * PresetsButtonWidth);
        var suggestedRect = new Rect(presetsRect.x - Gap - suggestedWidth, presetsRect.y, suggestedWidth, RowHeight);
        var titleRight = suggested.Count > 0 ? suggestedRect.x : presetsRect.x;
        var iconRect = new Rect(0f, (HeaderHeight - 28f) / 2f, 28f, 28f);
        GUI.DrawTexture(iconRect, LockTextures.For(lockData.Locked));

        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        var titleRect = new Rect(iconRect.xMax + 8f, 0f, titleRight - iconRect.xMax - 8f - Gap, HeaderHeight);
        Widgets.Label(titleRect, title.Truncate(titleRect.width));
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;

        if (Widgets.ButtonText(presetsRect, Translations.Presets.Translate()))
        {
            Find.WindowStack.Add(new FloatMenu(LockPresets.MenuOptions(lockData, ApplyPreset)));
        }

        TooltipHandler.TipRegion(presetsRect, Translations.PresetsDialogDescription.Translate());

        if (suggested.Count == 0)
        {
            return;
        }

        if (Widgets.ButtonText(suggestedRect, label.Truncate(suggestedRect.width - 12f)))
        {
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            lockData = LockPresets.ApplyAll(suggested, lockData);
            SyncModes();
            SetPage(page);
        }

        TooltipHandler.TipRegion(suggestedRect, label + "\n\n" + Translations.ApplySuggestedDescription.Translate());
    }

    private void DrawMenu(Rect rect, List<LockPage> pages)
    {
        for (var i = 0; i < pages.Count; i++)
        {
            var entry = pages[i];
            var row = new Rect(rect.x, rect.y + i * MenuRowHeight, rect.width, MenuRowHeight).ContractedBy(2f);
            Widgets.DrawOptionBackground(row, page == entry);
            var inner = new Rect(row.x + Gap, row.y + 3f, row.width - Gap - 4f, row.height - 6f);

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f),
                LockSummary.PageLabel(entry).Truncate(inner.width));

            Text.Font = GameFont.Tiny;
            GUI.color = LockColors.Muted;
            var status = LockSummary.ShortStatus(lockData, entry);
            Widgets.Label(new Rect(inner.x, inner.y + 20f, inner.width, 18f), status.Truncate(inner.width));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            TooltipHandler.TipRegion(row, LockSummary.PageLabel(entry) + ": " + status);
            if (Widgets.ButtonInvisible(row) && page != entry)
            {
                SetPage(entry);
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
        }
    }

    private void SetPage(LockPage newPage)
    {
        page = newPage;
        scrollPosition = Vector2.zero;
        quickSearchWidget.Reset();
    }

    private void ApplyPreset(LockPreset preset)
    {
        lockData = preset.ApplyTo(lockData);
        SyncModes();
        SetPage(page);
    }

    /// <summary>Reads the dropdown modes back from <see cref="lockData" />.</summary>
    private void SyncModes()
    {
        colonistMode = ModeOf(lockData.ColonistDoor);
        slaveMode = ModeOf(lockData.SlaveAllowed);
        prisonerMode = ModeOf(lockData.PrisonerDoor);
        mechMode = ModeOf(lockData.MechanoidDoor);
    }

    #endregion

    #region Body

    private void DrawBody(Rect body)
    {
        switch (page)
        {
            case LockPage.General:
                DrawGeneral(body);
                break;
            case LockPage.Colonists:
            case LockPage.Slaves:
            case LockPage.Prisoners:
                DrawPawnPage(body, page);
                break;
            case LockPage.Visitors:
                DrawVisitorPage(body);
                break;
            case LockPage.Animals:
                DrawAnimalPage(body);
                break;
            case LockPage.Mechs:
                DrawMechPage(body);
                break;
        }
    }

    /// <summary>The General page in a scroll view: it has more rows than fit once the summary gets long.</summary>
    private void DrawGeneral(Rect body)
    {
        // The height is known only after drawing, so the last frame's height sizes the view.
        var scrolls = generalHeight > body.height + 1f;
        var viewRect = new Rect(0f, 0f, scrolls ? body.width - 16f : body.width,
            Mathf.Max(generalHeight, body.height));
        Widgets.BeginScrollView(body, ref generalScrollPosition, viewRect);
        generalHeight = DrawGeneralContent(viewRect, body.height);
        Widgets.EndScrollView();
    }

    /// <returns>The height of the content.</returns>
    private float DrawGeneralContent(Rect body, float visibleHeight)
    {
        var y = body.y;
        var lockedRect = new Rect(body.x, y, body.width, RowHeight);
        var locked = lockData.Locked;
        Widgets.CheckboxLabeled(lockedRect, Translations.TabLocked.Translate(), ref locked);
        if (locked != lockData.Locked)
        {
            lockData.Locked = locked;
        }

        TooltipHandler.TipRegion(lockedRect, Translations.TabLockedDescription.Translate());
        y += RowHeight;

        y = DrawText(body.x, y, body.width,
            (lockData.Locked ? Translations.GeneralLockedDescription : Translations.TabUnlockedDescription)
            .Translate(), LockColors.Muted);

        var letOutRect = new Rect(body.x, y, body.width, RowHeight);
        Widgets.CheckboxLabeled(letOutRect, Translations.LetTrappedOut.Translate(), ref lockData.LetTrappedOut);
        TooltipHandler.TipRegion(letOutRect, Translations.LetTrappedOutDescription.Translate());
        y += RowHeight;

        var letHostilesOutRect = new Rect(body.x, y, body.width, RowHeight);
        Widgets.CheckboxLabeled(letHostilesOutRect, Translations.LetTrappedHostilesOut.Translate(),
            ref lockData.LetTrappedHostilesOut);
        TooltipHandler.TipRegion(letHostilesOutRect, Translations.LetTrappedHostilesOutDescription.Translate());
        y += RowHeight;

        var emergencyRect = new Rect(body.x, y, body.width, RowHeight);
        Widgets.CheckboxLabeled(emergencyRect, Translations.EmergencyAccess.Translate(), ref lockData.EmergencyAccess);
        TooltipHandler.TipRegion(emergencyRect, Translations.EmergencyAccessDescription.Translate());
        y += RowHeight;

        var draftedRect = new Rect(body.x, y, body.width, RowHeight);
        Widgets.CheckboxLabeled(draftedRect, Translations.DraftedIgnoreLock.Translate(),
            ref lockData.DraftedIgnoreLock);
        TooltipHandler.TipRegion(draftedRect, Translations.DraftedIgnoreLockDescription.Translate());
        y += RowHeight;

        var workRect = new Rect(body.x, y, body.width, RowHeight);
        Widgets.CheckboxLabeled(workRect, Translations.AllowDesignatedWork.Translate(),
            ref lockData.AllowDesignatedWork);
        TooltipHandler.TipRegion(workRect, Translations.AllowDesignatedWorkDescription.Translate());
        y += RowHeight;

        var preferenceRect = new Rect(body.x, y, body.width, RowHeight);
        DrawDropdown(preferenceRect, Translations.Preference.Translate(),
            lockData.Preference.LabelKey().Translate(), () => DoorPreferenceUtility.All
                .Select(preference => new FloatMenuOption(preference.LabelKey().Translate(),
                    () => lockData.Preference = preference))
                .ToList());
        TooltipHandler.TipRegion(preferenceRect,
            $"{Translations.PreferenceDescription.Translate()}\n\n{lockData.Preference.DescriptionKey().Translate()}");
        y += RowHeight;
        y += Gap / 2f;
        Widgets.DrawLineHorizontal(body.x, y, body.width);
        y += Gap / 2f;

        // The summary: each line opens the page that changes it.
        Text.Font = GameFont.Tiny;
        GUI.color = LockColors.Muted;
        Widgets.Label(new Rect(body.x, y, body.width, 18f), Translations.SummaryHeader.Translate());
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        y += 20f;

        foreach (var line in LockSummary.Lines(lockData, RoomOwners()))
        {
            var height = Text.CalcHeight(line.Label, body.width - 8f) + 2f;
            var row = new Rect(body.x, y, body.width, height);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.Label(new Rect(row.x + 4f, row.y + 1f, row.width - 8f, height), line.Label);
            var tooltip = LockSummary.WithEditHint(line.Tooltip);
            TooltipHandler.TipRegion(row, tooltip);
            if (Widgets.ButtonInvisible(row))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                SetPage(line.Page);
            }

            y += height;
        }

        // Notes about the doors being edited.
        var notes = new List<KeyValuePair<string, Color>>();
        if (doors.Count > 1)
        {
            notes.Add(new KeyValuePair<string, Color>(
                Translations.MultipleDoorsNote.Translate(door.LabelShort, doors.Count), LockColors.Muted));
        }

        var pending = LockSummary.PendingChange(door, out var blocked);
        if (pending is not (null or "") && doors.Count == 1)
        {
            notes.Add(new KeyValuePair<string, Color>(pending, blocked ? LockColors.Blocked : LockColors.Pending));
        }

        notes.Add(new KeyValuePair<string, Color>(Translations.ApplyNote.Translate(), LockColors.Muted));

        // Pinned to the bottom while everything fits, right after the summary once the page scrolls.
        var notesHeight = notes.Sum(note => Text.CalcHeight(note.Key, body.width) + 4f);
        var notesY = Mathf.Max(y + Gap, body.y + visibleHeight - notesHeight);
        foreach (var note in notes)
        {
            notesY = DrawText(body.x, notesY, body.width, note.Key, note.Value) + 4f;
        }

        return notesY - body.y;
    }

    private void DrawVisitorPage(Rect body)
    {
        var allies = lockData.Mode == LockMode.Allies;
        DrawDropdown(new Rect(body.x, body.y, body.width, RowHeight), Translations.Allowed.Translate(),
            (allies ? Translations.Any : Translations.None).Translate(), () =>
            [
                new(Translations.Any.Translate(), () => lockData.Mode = LockMode.Allies),
                new(Translations.None.Translate(), () => lockData.Mode = LockMode.Colony)
            ]);

        DrawText(body.x, body.y + RowHeight + Gap, body.width,
            (allies ? Translations.VisitorsAnyDescription : Translations.VisitorsNoneDescription).Translate(),
            LockColors.Muted);
    }

    private void DrawAnimalPage(Rect body)
    {
        DrawDropdown(new Rect(body.x, body.y, body.width, RowHeight), Translations.Allowed.Translate(),
            GetAnimalLabel().Translate(), () =>
            [
                new(Translations.Any.Translate(), () => ModifyAnimalsData(true, false, false)),
                new(Translations.None.Translate(), () => ModifyAnimalsData(false, false, false)),
                new(Translations.PetDoor.Translate(), () => ModifyAnimalsData(true, true, false)),
                new(Translations.PensDoor.Translate(), () => ModifyAnimalsData(true, false, true))
            ]);

        var y = DrawText(body.x, body.y + RowHeight + Gap, body.width,
            LockSummary.AnimalDescription(lockData.AnimalDoor), Color.white);
        DrawText(body.x, y + Gap, body.width, Translations.AnimalsHint.Translate(), LockColors.Muted);
    }

    private void DrawPawnPage(Rect body, LockPage pawnPage)
    {
        var mode = ModeFor(pawnPage);
        DrawDropdown(new Rect(body.x, body.y, body.width, RowHeight), Translations.Allowed.Translate(),
            LabelOf(mode), () =>
            {
                List<FloatMenuOption> options =
                [
                    new(Translations.Any.Translate(), () => SetAccessMode(pawnPage, AccessMode.Any)),
                    new(Translations.None.Translate(), () => SetAccessMode(pawnPage, AccessMode.None)),
                    new(Translations.Selected.Translate(),
                        () => SetAccessMode(pawnPage, AccessMode.Selected)),

                    new(Translations.RoomOwners.Translate(),
                        () => SetAccessMode(pawnPage, AccessMode.RoomOwners))
                    {
                        tooltip = Translations.RoomOwnersDescription.Translate()
                    }
                ];

                // Wardens look after prisoners and slaves, so only colonists get the choice.
                if (pawnPage == LockPage.Colonists)
                {
                    options.Add(new FloatMenuOption(Translations.Wardens.Translate(),
                        () => SetAccessMode(pawnPage, AccessMode.Wardens))
                    {
                        tooltip = Translations.WardensDescription.Translate()
                    });
                }

                return options;
            });

        var childRect = new Rect(body.x, body.y + RowHeight + Gap / 2f, body.width, RowHeight);
        string childLockDescriptionKey;
        switch (pawnPage)
        {
            case LockPage.Colonists:
                childLockDescriptionKey = Translations.ColonistChildLockDescription;
                Widgets.CheckboxLabeled(childRect, Translations.ColonistChildLock.Translate(),
                    ref lockData.ColonistDoor.ChildLock);
                break;
            case LockPage.Slaves:
                childLockDescriptionKey = Translations.SlaveChildLockDescription;
                Widgets.CheckboxLabeled(childRect, Translations.SlaveChildLock.Translate(),
                    ref lockData.SlaveAllowed.ChildLock);
                break;
            default:
                childLockDescriptionKey = Translations.PrisonerChildLockDescription;
                Widgets.CheckboxLabeled(childRect, Translations.PrisonerChildLock.Translate(),
                    ref lockData.PrisonerDoor.ChildLock);
                break;
        }

        TooltipHandler.TipRegion(childRect, childLockDescriptionKey.Translate(LocksSettings.childLockAge));

        var top = childRect.yMax + Gap / 2f;
        if (mode == AccessMode.RoomOwners)
        {
            top = DrawText(body.x, top, body.width, RoomOwnersHint(), LockColors.Muted) + Gap / 2f;
        }
        else if (mode == AccessMode.Wardens)
        {
            top = DrawText(body.x, top, body.width, WardensHint(), LockColors.Muted) + Gap / 2f;
        }
        else
        {
            top = DrawText(body.x, top, body.width, AccessModeDescription(mode), LockColors.Muted) + Gap / 2f;
        }

        if (!UsesList(mode))
        {
            return;
        }

        List<Pawn> candidates;
        List<Pawn> selected;
        switch (pawnPage)
        {
            case LockPage.Colonists:
                candidates = ColonistCandidates();
                selected = lockData.ColonistDoor.AllowedPawns ??= [];
                break;
            case LockPage.Slaves:
                candidates = SlaveCandidates();
                selected = lockData.SlaveAllowed.AllowedPawns ??= [];
                break;
            default:
                candidates = PrisonerCandidates();
                selected = lockData.PrisonerDoor.AllowedPawns ??= [];
                break;
        }

        var owners = mode == AccessMode.RoomOwners ? RoomOwners() : null;
        var shown = candidates.Where(pawn => quickSearchWidget.filter.Matches(pawn.LabelShort) ||
                                             quickSearchWidget.filter.Matches(pawn.Name?.ToStringFull ?? ""))
            .ToList();
        var listRect = DrawSearchWidget(new Rect(body.x, top, body.width, body.yMax - top),
            () => selected.AddRange(shown.Where(pawn => !selected.Contains(pawn))),
            () => selected.RemoveAll(shown.Contains));

        if (candidates.Count == 0)
        {
            DrawText(listRect.x, listRect.y + Gap, listRect.width, Translations.NoCandidates.Translate(), LockColors.Muted);
            return;
        }

        DrawScrollList(listRect, shown, (row, pawn) =>
        {
            var isSelected = selected.Contains(pawn);
            var label = pawn.LabelShort;
            if (owners is not null && owners.Contains(pawn))
            {
                label += " " + Translations.RoomOwnerTag.Translate().Colorize(LockColors.Muted);
            }

            if (mode == AccessMode.Wardens && DoorAllowed.IsWarden(pawn))
            {
                label += " " + Translations.WardenTag.Translate().Colorize(LockColors.Muted);
            }

            if (pawn.Dead)
            {
                label += " " + Translations.DeadTag.Translate().Colorize(LockColors.Blocked);
            }

            if (DrawSelectableRow(row, isSelected, label, iconRect => Widgets.ThingIcon(iconRect, pawn)))
            {
                if (isSelected)
                    selected.Remove(pawn);
                else
                    selected.Add(pawn);
            }

            TooltipHandler.TipRegion(row, pawn.Name?.ToStringFull ?? pawn.LabelShort);
        });
    }

    private AccessMode ModeFor(LockPage pawnPage)
    {
        switch (pawnPage)
        {
            case LockPage.Colonists:
                return colonistMode;
            case LockPage.Slaves:
                return slaveMode;
            default:
                return prisonerMode;
        }
    }

    private void SetAccessMode(LockPage pawnPage, AccessMode mode)
    {
        switch (pawnPage)
        {
            case LockPage.Colonists:
                colonistMode = mode;
                ApplyAccessMode(pawnPage, ref lockData.ColonistDoor, mode);
                break;
            case LockPage.Slaves:
                slaveMode = mode;
                ApplyAccessMode(pawnPage, ref lockData.SlaveAllowed, mode);
                break;
            default:
                prisonerMode = mode;
                ApplyAccessMode(pawnPage, ref lockData.PrisonerDoor, mode);
                break;
        }
    }

    private void ApplyAccessMode(LockPage pawnPage, ref DoorAllowed allowed, AccessMode mode)
    {
        allowed.Any = mode == AccessMode.Any;
        allowed.RoomOwners = mode == AccessMode.RoomOwners;
        allowed.Wardens = mode == AccessMode.Wardens;
        var pawns = allowed.AllowedPawns ??= [];
        if (!UsesList(mode))
        {
            // "Any" ignores the list and "none" means an empty one. Keep the picks in case the player switches back.
            if (pawns.Count > 0)
            {
                stashedPawns[pawnPage] = [.. pawns];
            }

            pawns.Clear();
        }
        else if (pawns.Count == 0 && stashedPawns.TryGetValue(pawnPage, out var stash))
        {
            pawns.AddRange(stash);
        }
    }

    private void DrawMechPage(Rect body)
    {
        DrawDropdown(new Rect(body.x, body.y, body.width, RowHeight), Translations.Allowed.Translate(),
            LabelOf(mechMode), () =>
            [
                new(Translations.Any.Translate(), () => SetMechMode(MechMode.Any)),
                new(Translations.None.Translate(), () => SetMechMode(MechMode.None)),
                new(Translations.MechanitorsOwned.Translate(), () => SetMechMode(MechMode.Mechanitors)),
                new(Translations.Selected.Translate(), () => SetMechMode(MechMode.Selected))
            ]);

        var top = DrawText(body.x, body.y + RowHeight + Gap / 2f, body.width, MechModeDescription(mechMode),
            LockColors.Muted) + Gap / 2f;

        if (mechMode != MechMode.Selected)
        {
            return;
        }

        var selected = lockData.MechanoidDoor.AllowedMechanoids ??= [];
        var shown = MechKinds.Where(kind =>
                quickSearchWidget.filter.Matches(kind.LabelCap) || quickSearchWidget.filter.Matches(kind.defName))
            .ToList();
        var listRect = DrawSearchWidget(new Rect(body.x, top, body.width, body.yMax - top),
            () => selected.AddRange(shown.Select(kind => kind.defName).Where(defName => !selected.Contains(defName))),
            () => selected.RemoveAll(defName => shown.Any(kind => kind.defName == defName)));
        DrawScrollList(listRect, shown, (row, kind) =>
        {
            var isSelected = selected.Contains(kind.defName);
            if (DrawSelectableRow(row, isSelected, kind.LabelCap, iconRect => Widgets.DefIcon(iconRect, kind)))
            {
                if (isSelected)
                    selected.Remove(kind.defName);
                else
                    selected.Add(kind.defName);
            }
        });
    }

    private void SetMechMode(MechMode mode)
    {
        mechMode = mode;
        lockData.MechanoidDoor.Any = mode == MechMode.Any;
        lockData.MechanoidDoor.OnlyMechanitorsMechs = mode == MechMode.Mechanitors;
        var allowed = lockData.MechanoidDoor.AllowedMechanoids ??= [];
        if (mode != MechMode.Selected)
        {
            if (allowed.Count > 0)
            {
                stashedMechs = [.. allowed];
            }

            allowed.Clear();
        }
        else if (allowed.Count == 0 && stashedMechs is not null)
        {
            allowed.AddRange(stashedMechs);
        }
    }

    #endregion

    #region Widgets

    /// <summary>Draws wrapping text at <paramref name="y" /> and returns the y below it.</summary>
    private static float DrawText(float x, float y, float width, string text, Color color)
    {
        var height = Text.CalcHeight(text, width);
        GUI.color = color;
        Widgets.Label(new Rect(x, y, width, height), text);
        GUI.color = Color.white;
        return y + height;
    }

    private static void DrawDropdown(Rect row, string label, string current, Func<List<FloatMenuOption>> options)
    {
        var half = row.width / 2f;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(row.x, row.y, half, row.height), label);
        Text.Anchor = TextAnchor.UpperLeft;
        if (Widgets.ButtonText(new Rect(row.x + half, row.y, half, row.height), current))
        {
            Find.WindowStack.Add(new FloatMenu(options()));
        }
    }

    /// <summary>
    ///   The search field with "all" and "none" buttons that tick or untick every row shown. Returns the room
    ///   left for the list.
    /// </summary>
    private Rect DrawSearchWidget(Rect rect, Action selectShown, Action clearShown)
    {
        var height = QuickSearchWidget.WidgetHeight;
        var noneRect = new Rect(rect.xMax - SmallButtonWidth, rect.y, SmallButtonWidth, height);
        var allRect = new Rect(noneRect.x - 4f - SmallButtonWidth, rect.y, SmallButtonWidth, height);
        quickSearchWidget.OnGUI(new Rect(rect.x, rect.y, allRect.x - rect.x - Gap, height),
            () => scrollPosition = Vector2.zero);

        if (Widgets.ButtonText(allRect, Translations.SelectAll.Translate()))
        {
            SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
            selectShown();
        }

        TooltipHandler.TipRegion(allRect, Translations.SelectAllDescription.Translate());

        if (Widgets.ButtonText(noneRect, Translations.SelectNone.Translate()))
        {
            SoundDefOf.Checkbox_TurnedOff.PlayOneShotOnCamera();
            clearShown();
        }

        TooltipHandler.TipRegion(noneRect, Translations.SelectNoneDescription.Translate());

        var top = height + 4f;
        return new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
    }

    private void DrawScrollList<T>(Rect outRect, List<T> items, Action<Rect, T> drawRow)
    {
        var viewRect = new Rect(0f, 0f, outRect.width - 16f, items.Count * ListRowHeight);
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
        for (var i = 0; i < items.Count; i++)
        {
            var row = new Rect(0f, i * ListRowHeight, viewRect.width, ListRowHeight);
            if (row.yMax < scrollPosition.y || row.y > scrollPosition.y + outRect.height)
            {
                continue;
            }

            if (i % 2 == 1)
            {
                Widgets.DrawLightHighlight(row);
            }

            drawRow(row, items[i]);
        }

        Widgets.EndScrollView();
    }

    /// <summary>One clickable row: checkbox, icon and label. Returns true when clicked.</summary>
    private static bool DrawSelectableRow(Rect row, bool selected, string label, Action<Rect> drawIcon)
    {
        Widgets.DrawHighlightIfMouseover(row);
        const float checkboxSize = 24f;
        GUI.DrawTexture(new Rect(row.x + 4f, row.y + (row.height - checkboxSize) / 2f, checkboxSize, checkboxSize),
            selected ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
        var iconRect = new Rect(row.x + checkboxSize + 12f, row.y + 2f, row.height - 4f, row.height - 4f);
        drawIcon(iconRect);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(iconRect.xMax + 8f, row.y, row.xMax - iconRect.xMax - 8f, row.height), label);
        Text.Anchor = TextAnchor.UpperLeft;
        if (!Widgets.ButtonInvisible(row))
        {
            return false;
        }

        (selected ? SoundDefOf.Checkbox_TurnedOff : SoundDefOf.Checkbox_TurnedOn).PlayOneShotOnCamera();
        return true;
    }

    private void DrawCloseButton(Rect inRect)
    {
        var closeRect = new Rect((inRect.width - CloseButtonWidth) / 2f, inRect.height - BottomButtonsHeight,
            CloseButtonWidth, BottomButtonsHeight);
        if (Widgets.ButtonText(closeRect, Translations.CloseButton.Translate()))
        {
            Close();
        }
    }

    public override void OnAcceptKeyPressed()
    {
        // Enter in the search field confirms the search, not the dialog.
        if (quickSearchWidget.CurrentlyFocused())
        {
            quickSearchWidget.Unfocus();
            Event.current?.Use();
            return;
        }

        base.OnAcceptKeyPressed();
    }

    public override void PreClose()
    {
        base.PreClose();
        ApplyIfChanged();
    }

    /// <summary>
    ///   Gives the doors the dialog's settings when they changed since the last time. Runs every frame, which also
    ///   catches changes made from float menus and the presets menu between frames.
    /// </summary>
    private void ApplyIfChanged()
    {
        if (lockData == appliedData)
        {
            return;
        }

        appliedData = lockData.Clone();
        foreach (var target in doors.Where(target => !target.Destroyed))
        {
            CopyUtils.SetWantedStateData(target, lockData);
        }
    }

    #endregion

    #region Data helpers

    /// <summary>The current owners of the rooms next to the door, re-read once a second while drawing.</summary>
    private List<Pawn> RoomOwners()
    {
        var now = Time.realtimeSinceStartup;
        if (cachedRoomOwners is null || now - roomOwnersCachedAt > RoomOwnersCacheSeconds)
        {
            cachedRoomOwners = LockUtility.AdjacentRoomOwners(door);
            roomOwnersCachedAt = now;
        }

        return cachedRoomOwners;
    }

    private List<Pawn> ColonistCandidates()
    {
        var map = door.MapHeld;
        var pawns = map is not null
            ? map.mapPawns.FreeColonists.Where(pawn => pawn.IsFreeNonSlaveColonist)
            : [];
        return Candidates(pawns, lockData.ColonistDoor.AllowedPawns);
    }

    private List<Pawn> SlaveCandidates()
    {
        var map = door.MapHeld;
        var pawns = map is not null ? map.mapPawns.SlavesOfColonySpawned : Enumerable.Empty<Pawn>();
        return Candidates(pawns, lockData.SlaveAllowed.AllowedPawns);
    }

    private List<Pawn> PrisonerCandidates()
    {
        var map = door.MapHeld;
        var pawns = map is not null ? map.mapPawns.PrisonersOfColonySpawned : Enumerable.Empty<Pawn>();
        return Candidates(pawns, lockData.PrisonerDoor.AllowedPawns);
    }

    /// <summary>The pawns on the map plus the already selected ones (so they can be unticked), by name.</summary>
    private static List<Pawn> Candidates(IEnumerable<Pawn> onMap, List<Pawn>? selected)
    {
        return
        [
            .. onMap.Concat(selected ?? Enumerable.Empty<Pawn>()).Where(pawn => pawn is not null && !pawn.Destroyed)
                .Distinct().OrderBy(pawn => pawn.LabelShort)
        ];
    }

    private static AccessMode ModeOf(DoorAllowed allowed)
    {
        if (allowed.Any)
            return AccessMode.Any;
        if (allowed.RoomOwners)
            return AccessMode.RoomOwners;
        if (allowed.Wardens)
            return AccessMode.Wardens;
        return allowed.AllowedPawns?.Count > 0 ? AccessMode.Selected : AccessMode.None;
    }

    private static MechMode ModeOf(MechanoidDoor mechs)
    {
        if (mechs.Any)
            return MechMode.Any;
        if (mechs.OnlyMechanitorsMechs)
            return MechMode.Mechanitors;
        return mechs.AllowedMechanoids?.Count > 0 ? MechMode.Selected : MechMode.None;
    }

    private static string LabelOf(AccessMode mode)
    {
        switch (mode)
        {
            case AccessMode.Any:
                return Translations.Any.Translate();
            case AccessMode.Selected:
                return Translations.Selected.Translate();
            case AccessMode.RoomOwners:
                return Translations.RoomOwners.Translate();
            case AccessMode.Wardens:
                return Translations.Wardens.Translate();
            default:
                return Translations.None.Translate();
        }
    }

    private static string AccessModeDescription(AccessMode mode)
    {
        switch (mode)
        {
            case AccessMode.Any:
                return Translations.AccessAnyDescription.Translate();
            case AccessMode.Selected:
                return Translations.AccessSelectedDescription.Translate();
            default:
                return Translations.AccessNoneDescription.Translate();
        }
    }

    private static string MechModeDescription(MechMode mode)
    {
        switch (mode)
        {
            case MechMode.Any:
                return Translations.MechsAnyDescription.Translate();
            case MechMode.Mechanitors:
                return Translations.MechanitorsHint.Translate();
            case MechMode.Selected:
                return Translations.MechsSelectedDescription.Translate();
            default:
                return Translations.MechsNoneDescription.Translate();
        }
    }

    /// <summary>Modes that also let in the pawns ticked in the list.</summary>
    private static bool UsesList(AccessMode mode)
    {
        return mode is AccessMode.Selected or AccessMode.RoomOwners or AccessMode.Wardens;
    }

    private string WardensHint()
    {
        var map = door.MapHeld;
        var wardens = map is not null
            ? map.mapPawns.FreeColonists.Where(pawn => pawn.IsFreeNonSlaveColonist && DoorAllowed.IsWarden(pawn))
                .Select(pawn => pawn.LabelShort).ToList()
            : [];
        var hint = wardens.Count == 0
            ? Translations.WardensNone.Translate().ToString()
            : Translations.WardensCurrent.Translate(string.Join(", ", wardens)).ToString();
        return Translations.WardensDescription.Translate() + "\n" + hint + "\n" +
               Translations.RoomOwnersExtra.Translate();
    }

    private string RoomOwnersHint()
    {
        var owners = RoomOwners();
        var hint = owners.Count == 0
            ? Translations.RoomOwnersNone.Translate().ToString()
            : Translations.RoomOwnersCurrent.Translate(string.Join(", ", owners.Select(pawn => pawn.LabelShort)))
                .ToString();
        if (doors.Count > 1)
        {
            hint += "\n" + Translations.RoomOwnersPerDoor.Translate();
        }

        return hint + "\n" + Translations.RoomOwnersExtra.Translate();
    }

    private static string LabelOf(MechMode mode)
    {
        switch (mode)
        {
            case MechMode.Any:
                return Translations.Any.Translate();
            case MechMode.Mechanitors:
                return Translations.MechanitorsOwned.Translate();
            case MechMode.Selected:
                return Translations.Selected.Translate();
            default:
                return Translations.None.Translate();
        }
    }

    private string GetAnimalLabel()
    {
        if (!lockData.AnimalDoor.Allowed)
        {
            return Translations.None;
        }

        if (lockData.AnimalDoor.PensDoor)
        {
            return Translations.PensDoor;
        }

        return lockData.AnimalDoor.OnlyPets ? Translations.PetDoor : Translations.Any;
    }

    private void ModifyAnimalsData(bool allowed, bool onlyPets, bool onlyPen)
    {
        lockData.AnimalDoor.Allowed = allowed;
        lockData.AnimalDoor.PensDoor = onlyPen;
        lockData.AnimalDoor.OnlyPets = onlyPets;
    }

    #endregion
}