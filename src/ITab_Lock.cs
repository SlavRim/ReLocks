using Verse.Sound;

namespace Locks;

public class ITab_Lock : ITab
{
    private const float Width = 330f;
    private const float WindowGap = 15f;
    private const float HeaderHeight = 32f;
    private const float IconSize = 24f;
    private const float ButtonsHeight = 30f;
    private const float Spacing = 4f;
    private const float LinePadding = 2f;
    private const float PreferenceButtonHeight = 26f;

    // Keeps the preference button clear of the tab's close button in the corner.
    private const float CloseButtonMargin = 18f;

    public ITab_Lock()
    {
        size = new Vector2(Width, 300f);
        labelKey = Translations.Label;
        tutorTag = "Locks";
    }

    /// <summary>The selected door, or the first of several selected doors that are linked together.</summary>
    private static ThingWithComps? SelDoor => LockLinks.SelectedTabDoor();

    public override bool IsVisible => SelDoor is not null && LockUtility.ShouldGizmoBeVisible(SelDoor);

    public override void FillTab()
    {
        var door = SelDoor;
        var data = LockUtility.GetData(door);
        if (door is null || data is null)
        {
            return;
        }

        var state = data.WantedState;
        var outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(WindowGap);
        var width = outer.width;
        Text.Font = GameFont.Small;
        Widgets.BeginGroup(outer);

        var y = DrawHeader(door, state, width);
        y = DrawPending(door, width, y);

        var linked = LockSummary.LinkedCount(door);
        if (linked > 0)
        {
            y = DrawLine(new Rect(0f, y, width, 0f), Translations.LinkedWith.Translate(linked),
                Translations.LinkedTabDescription.Translate(), LockColors.Muted);
        }

        Widgets.DrawLineHorizontal(0f, y + Spacing, width);
        y += 2 * Spacing;

        foreach (var line in LockSummary.Lines(state, data.RoomOwners))
        {
            var tooltip = LockSummary.WithEditHint(line.Tooltip);
            var rowRect = new Rect(0f, y, width, 0f);
            var bottom = DrawLine(rowRect, line.Label, tooltip, Color.white);
            rowRect.height = bottom - y;
            Widgets.DrawHighlightIfMouseover(rowRect);
            if (Widgets.ButtonInvisible(rowRect))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Find.WindowStack.Add(new LockOptionsDialog(door, null, line.Page));
            }

            y = bottom;
        }

        y += Spacing * 2;
        y = DrawSuggested(door, state, width, y);
        DrawButtons(door, state, new Rect(0f, y, width, ButtonsHeight));
        y += ButtonsHeight;

        Widgets.EndGroup();
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;

        // Fit the tab to its content from the next frame on: long translations or many lines need more room.
        size.y = y + 2 * WindowGap;
    }

    private static float DrawHeader(ThingWithComps door, LockState state, float width)
    {
        var locked = state.Locked;
        var preferenceWidth = DrawPreferenceButton(door, state, width - CloseButtonMargin);
        var rect = new Rect(0f, 0f, width - CloseButtonMargin - preferenceWidth - Spacing, HeaderHeight);
        GUI.DrawTexture(new Rect(0f, (HeaderHeight - IconSize) / 2f, IconSize, IconSize),
            LockTextures.For(locked));
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(IconSize + 8f, 0f, rect.width - IconSize - 8f, HeaderHeight),
            (locked ? Translations.Locked : Translations.Unlocked).Translate());
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        TooltipHandler.TipRegion(rect,
            (locked ? Translations.TabLockedDescription : Translations.TabUnlockedDescription).Translate());
        return HeaderHeight + Spacing;
    }

    /// <summary>
    ///   Draws the path preference selector so it ends at <paramref name="right" /> and returns its width.
    /// </summary>
    private static float DrawPreferenceButton(ThingWithComps door, LockState state, float right)
    {
        var label = state.Preference.LabelKey().Translate().ToString();
        Text.Font = GameFont.Small;
        var buttonWidth = Mathf.Max(Text.CalcSize(label).x + 24f, 90f);
        var rect = new Rect(right - buttonWidth, (HeaderHeight - PreferenceButtonHeight) / 2f, buttonWidth,
            PreferenceButtonHeight);
        if (Widgets.ButtonText(rect, label))
        {
            Find.WindowStack.Add(new FloatMenu(DoorPreferenceUtility.All.Select(preference =>
                new FloatMenuOption(preference.LabelKey().Translate(), () =>
                {
                    // Start from the door's settings as they are now: the menu may stay open a while.
                    var current = LockUtility.GetData(door)?.WantedState ?? state;
                    if (current.Preference == preference)
                    {
                        return;
                    }

                    var changed = current.Clone();
                    changed.Preference = preference;
                    CopyUtils.SetWantedStateData(door, changed);
                })).ToList()));
        }

        TooltipHandler.TipRegion(rect,
            $"{Translations.PreferenceSummary.Translate(label)}\n\n{Translations.PreferenceDescription.Translate()}" +
            $"\n\n{state.Preference.DescriptionKey().Translate()}");
        return buttonWidth;
    }

    private static float DrawPending(ThingWithComps door, float width, float y)
    {
        var pending = LockSummary.PendingChange(door, out var blocked);
        if (pending is null or "")
        {
            return y;
        }

        var tooltip = (blocked ? Translations.PendingBlockedDescription : Translations.PendingDescription)
            .Translate();
        return DrawLine(new Rect(0f, y, width, 0f), pending, tooltip,
            blocked ? LockColors.Blocked : LockColors.Pending);
    }

    /// <summary>Draws a wrapping label at the top of <paramref name="rect" /> and returns its bottom.</summary>
    private static float DrawLine(Rect rect, string label, string tooltip, Color color)
    {
        var height = Text.CalcHeight(label, rect.width - 2 * LinePadding) + LinePadding;
        var labelRect = new Rect(rect.x, rect.y, rect.width, height);
        GUI.color = color;
        Widgets.Label(new Rect(labelRect.x + LinePadding, labelRect.y + LinePadding / 2f,
            labelRect.width - 2 * LinePadding, height), label);
        GUI.color = Color.white;
        if (!tooltip.NullOrEmpty())
        {
            TooltipHandler.TipRegion(labelRect, tooltip);
        }

        return labelRect.yMax;
    }

    /// <summary>A button that applies the presets suggested for where the door leads, when they change anything.</summary>
    private static float DrawSuggested(ThingWithComps door, LockState state, float width, float y)
    {
        var suggested = LockPresets.SuggestedFor(door);
        if (suggested.Count == 0 || LockPresets.ApplyAll(suggested, state).Equals(state))
        {
            return y;
        }

        var rect = new Rect(0f, y, width, ButtonsHeight);
        var label = Translations.ApplySuggested.Translate(LockPresets.Labels(suggested)).ToString();
        if (Widgets.ButtonText(rect, label.Truncate(rect.width - 12f)))
        {
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            var current = LockUtility.GetData(door)?.WantedState ?? state;
            CopyUtils.SetWantedStateData(door, LockPresets.ApplyAll(suggested, current));
        }

        TooltipHandler.TipRegion(rect, label + "\n\n" + Translations.ApplySuggestedDescription.Translate());
        return rect.yMax + Spacing;
    }

    private static void DrawButtons(ThingWithComps door, LockState state, Rect rect)
    {
        var buttonWidth = (rect.width - 3 * Spacing) / 4f;
        var copyRect = new Rect(rect.x, rect.y, buttonWidth, rect.height);
        var pasteRect = new Rect(copyRect.xMax + Spacing, rect.y, buttonWidth, rect.height);
        var presetsRect = new Rect(pasteRect.xMax + Spacing, rect.y, buttonWidth, rect.height);
        var editRect = new Rect(presetsRect.xMax + Spacing, rect.y, buttonWidth, rect.height);

        if (Widgets.ButtonText(copyRect, Translations.Copy.Translate()))
        {
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            Clipboard.StoredState = state;
            Messages.Message(Translations.CopiedMessage.Translate(), MessageTypeDefOf.SilentInput, false);
        }

        TooltipHandler.TipRegion(copyRect, Translations.CopyDescription.Translate());

        if (Widgets.ButtonText(pasteRect, Translations.Paste.Translate(), active: Clipboard.HasState))
        {
            var stored = Clipboard.StoredState;
            if (stored.HasValue)
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                CopyUtils.SetWantedStateData(door, stored.Value);
            }
        }

        TooltipHandler.TipRegion(pasteRect,
            (Clipboard.HasState ? Translations.PasteTabDescription : Translations.ClipboardEmpty).Translate());

        if (Widgets.ButtonText(presetsRect, Translations.Presets.Translate()))
        {
            Find.WindowStack.Add(new FloatMenu(LockPresets.MenuOptions(state, preset =>
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                var current = LockUtility.GetData(door)?.WantedState ?? state;
                CopyUtils.SetWantedStateData(door, preset.ApplyTo(current));
            })));
        }

        TooltipHandler.TipRegion(presetsRect, Translations.PresetsDescription.Translate());

        if (Widgets.ButtonText(editRect, Translations.Edit.Translate()))
        {
            Find.WindowStack.Add(new LockOptionsDialog(door));
        }

        TooltipHandler.TipRegion(editRect, Translations.EditDescription.Translate());
    }
}