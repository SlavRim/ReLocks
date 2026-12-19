using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks
{
    public class ITab_Lock : ITab
    {
        private const float Width = 330f;
        private const float WindowGap = 15f;
        private const float HeaderHeight = 32f;
        private const float IconSize = 24f;
        private const float ButtonsHeight = 30f;
        private const float Spacing = 4f;
        private const float LinePadding = 2f;

        public ITab_Lock()
        {
            size = new Vector2(Width, 300f);
            labelKey = Translations.Label;
            tutorTag = "Locks";
        }

        private ThingWithComps SelDoor => SelThing as ThingWithComps;

        public override bool IsVisible => SelDoor != null && LockUtility.ShouldGizmoBeVisible(SelDoor);

        public override void FillTab()
        {
            var door = SelDoor;
            var data = LockUtility.GetData(door);
            if (door == null || data == null)
            {
                return;
            }

            var state = data.WantedState;
            var outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(WindowGap);
            var width = outer.width;
            Text.Font = GameFont.Small;
            Widgets.BeginGroup(outer);

            var y = DrawHeader(width, state.Locked);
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
            DrawButtons(door, state, new Rect(0f, y, width, ButtonsHeight));
            y += ButtonsHeight;

            Widgets.EndGroup();
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;

            // Fit the tab to its content from the next frame on: long translations or many lines need more room.
            size.y = y + 2 * WindowGap;
        }

        private static float DrawHeader(float width, bool locked)
        {
            var rect = new Rect(0f, 0f, width, HeaderHeight);
            GUI.DrawTexture(new Rect(0f, (HeaderHeight - IconSize) / 2f, IconSize, IconSize),
                LockTextures.For(locked));
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(IconSize + 8f, 0f, width - IconSize - 8f, HeaderHeight),
                (locked ? Translations.Locked : Translations.Unlocked).Translate());
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            TooltipHandler.TipRegion(rect,
                (locked ? Translations.TabLockedDescription : Translations.TabUnlockedDescription).Translate());
            return HeaderHeight + Spacing;
        }

        private static float DrawPending(ThingWithComps door, float width, float y)
        {
            var pending = LockSummary.PendingChange(door, out var blocked);
            if (pending.NullOrEmpty())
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
}
