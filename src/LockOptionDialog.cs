using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks
{
    public class LockOptionsDialog : Window
    {
        private const float MenuWidth = 140f;
        private const float MenuRowHeight = 36f;
        private const float RowHeight = 30f;
        private const float ListRowHeight = 40f;
        private const float BottomButtonsHeight = 38f;
        private const float HeaderHeight = 36f;
        private const float Gap = 10f;

        private const string SELECTED_LABEL = "Locks_Selected";
        private const string ANY_LABEL = "Locks_Any";
        private const string NONE_LABEL = "Locks_None";
        private const string MECHANITOR_OWNS_LABEL = "Locks_MechanitorsOwned";
        private const string ALLOWED_LABEL = "Locks_Allowed";
        private const string CANCEL_BUTTON_LABEL = "Locks_CancelButton";
        private const string PENS_DOOR_LABEL = "Locks_PensDoor";
        private const string PET_DOOR_LABEL = "Locks_PetDoor";

        private readonly ThingWithComps door;
        private readonly List<ThingWithComps> doors;
        private readonly QuickSearchWidget quickSearchWidget = new QuickSearchWidget();

        private LockState lockData;
        private Page page = Page.General;
        private AccessMode colonistMode;
        private AccessMode slaveMode;
        private MechMode mechMode;
        private List<PawnKindDef> mechKinds;
        private Vector2 scrollPosition;

        public LockOptionsDialog(ThingWithComps door, IEnumerable<ThingWithComps> doors = null)
        {
            this.door = door;
            this.doors = (doors ?? Enumerable.Empty<ThingWithComps>())
                .Where(d => d != null && LockUtility.GetData(d) != null)
                .Distinct()
                .ToList();
            if (!this.doors.Contains(door))
            {
                this.doors.Insert(0, door);
            }

            lockData = (LockUtility.GetData(door)?.WantedState ?? LockState.DefaultConfiguration()).Clone();
            lockData.EnsureInitialized();
            colonistMode = ModeOf(lockData.ColonistDoor);
            slaveMode = ModeOf(lockData.SlaveAllowed);
            mechMode = ModeOf(lockData.MechanoidDoor);

            doCloseX = true;
            doCloseButton = false;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            draggable = true;
            forcePause = false;
        }

        private enum Page
        {
            General,
            Colonists,
            Slaves,
            Mechs
        }

        private enum AccessMode
        {
            Any,
            None,
            Selected
        }

        private enum MechMode
        {
            Any,
            None,
            Mechanitors,
            Selected
        }

        public override Vector2 InitialSize => new Vector2(640f, 560f);

        private List<PawnKindDef> MechKinds => mechKinds ?? (mechKinds = LockUtility.MechKinds());

        private bool HasChanges => doors.Any(d =>
        {
            var data = LockUtility.GetData(d);
            return data != null && data.WantedState != lockData;
        });

        public override void DoWindowContents(Rect inRect)
        {
            if (door == null || door.Destroyed || LockUtility.GetData(door) == null)
            {
                Close();
                return;
            }

            var pages = AvailablePages();
            if (!pages.Contains(page))
            {
                SetPage(Page.General);
            }

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            var title = doors.Count > 1
                ? "Locks_MultipleDoors".Translate(doors.Count).ToString()
                : door.LabelCap.ToString();
            var linkedCount = doors.SelectMany(d => LockLinks.Members(d, includeSelf: true)).Distinct().Count() -
                              doors.Count;
            if (linkedCount > 0)
            {
                title += " " + "Locks_PlusLinked".Translate(linkedCount);
            }
            Widgets.Label(new Rect(0f, 0f, inRect.width - 30f, HeaderHeight), title);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            var contentTop = HeaderHeight + Gap;
            var contentHeight = inRect.height - contentTop - BottomButtonsHeight - Gap;
            var menu = new Rect(0f, contentTop, MenuWidth, contentHeight);
            var body = new Rect(MenuWidth + Gap, contentTop, inRect.width - MenuWidth - Gap, contentHeight);

            DrawMenu(menu, pages);
            Widgets.DrawMenuSection(body);
            DrawBody(body.ContractedBy(Gap));
            DrawBottomButtons(inRect);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        #region Menu

        private List<Page> AvailablePages()
        {
            var pages = new List<Page> { Page.General };
            if (!lockData.Locked)
            {
                return pages;
            }

            pages.Add(Page.Colonists);
            if (ModsConfig.IdeologyActive)
            {
                pages.Add(Page.Slaves);
            }

            if (LockUtility.BiotechActive)
            {
                pages.Add(Page.Mechs);
            }

            return pages;
        }

        private static string PageLabel(Page entry)
        {
            switch (entry)
            {
                case Page.Colonists:
                    return "Locks_ColonistRow".Translate();
                case Page.Slaves:
                    return "Locks_SlavesRow".Translate();
                case Page.Mechs:
                    return "Locks_MechsRow".Translate();
                default:
                    return "Locks_GeneralRow".Translate();
            }
        }

        private void DrawMenu(Rect rect, List<Page> pages)
        {
            for (var i = 0; i < pages.Count; i++)
            {
                var row = new Rect(rect.x, rect.y + i * MenuRowHeight, rect.width, MenuRowHeight).ContractedBy(2f);
                Widgets.DrawOptionBackground(row, page == pages[i]);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(row.x + Gap, row.y, row.width - Gap, row.height), PageLabel(pages[i]));
                Text.Anchor = TextAnchor.UpperLeft;
                if (Widgets.ButtonInvisible(row) && page != pages[i])
                {
                    SetPage(pages[i]);
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
            }
        }

        private void SetPage(Page newPage)
        {
            page = newPage;
            scrollPosition = Vector2.zero;
            quickSearchWidget.Reset();
        }

        #endregion

        #region Body

        private void DrawBody(Rect body)
        {
            switch (page)
            {
                case Page.General:
                    DrawGeneral(body);
                    break;
                case Page.Colonists:
                case Page.Slaves:
                    DrawPawnPage(body, page);
                    break;
                case Page.Mechs:
                    DrawMechPage(body);
                    break;
            }
        }

        private void DrawGeneral(Rect body)
        {
            var listing = new Listing_Standard();
            listing.Begin(body);

            listing.CheckboxLabeled("Locks_ITabLocked".Translate(), ref lockData.Locked,
                "Locks_ITabLockedDesc".Translate());
            if (lockData.Locked)
            {
                var allies = lockData.Mode == LockMode.Allies;
                listing.CheckboxLabeled("Locks_ITabVisitorsAllowed".Translate(), ref allies,
                    "Locks_ITabVisitorsAllowedDesc".Translate());
                lockData.Mode = allies ? LockMode.Allies : LockMode.Colony;

                listing.CheckboxLabeled("Locks_ITabChildrenLock".Translate(), ref lockData.ChildLock,
                    "Locks_ITabChildrenLockDesc".Translate());
            }

            listing.Gap();
            var animalRow = listing.GetRect(RowHeight);
            DrawDropdown(animalRow, "Locks_AnimalMode".Translate(), GetAnimalLabel().Translate(), () =>
                new List<FloatMenuOption>
                {
                    new FloatMenuOption(ANY_LABEL.Translate(), () => ModifyAnimalsData(true, false, false)),
                    new FloatMenuOption(NONE_LABEL.Translate(), () => ModifyAnimalsData(false, false, false)),
                    new FloatMenuOption(PET_DOOR_LABEL.Translate(), () => ModifyAnimalsData(true, true, false)),
                    new FloatMenuOption(PENS_DOOR_LABEL.Translate(), () => ModifyAnimalsData(true, false, true))
                });
            TooltipHandler.TipRegion(animalRow, AnimalTooltip());

            listing.End();
        }

        private void DrawPawnPage(Rect body, Page pawnPage)
        {
            var mode = pawnPage == Page.Colonists ? colonistMode : slaveMode;
            DrawDropdown(new Rect(body.x, body.y, body.width, RowHeight), ALLOWED_LABEL.Translate(),
                LabelOf(mode), () => new List<FloatMenuOption>
                {
                    new FloatMenuOption(ANY_LABEL.Translate(), () => SetAccessMode(pawnPage, AccessMode.Any)),
                    new FloatMenuOption(NONE_LABEL.Translate(), () => SetAccessMode(pawnPage, AccessMode.None)),
                    new FloatMenuOption(SELECTED_LABEL.Translate(),
                        () => SetAccessMode(pawnPage, AccessMode.Selected))
                });

            if (mode != AccessMode.Selected)
            {
                return;
            }

            var candidates = pawnPage == Page.Colonists ? ColonistCandidates() : SlaveCandidates();
            var selected = pawnPage == Page.Colonists
                ? lockData.ColonistDoor.AllowedPawns
                : lockData.SlaveAllowed.AllowedPawns;
            var listRect = DrawSearchWidget(new Rect(body.x, body.y + RowHeight + Gap, body.width,
                body.height - RowHeight - Gap));
            var shown = candidates.Where(pawn => quickSearchWidget.filter.Matches(pawn.LabelShort) ||
                                                 quickSearchWidget.filter.Matches(pawn.Name?.ToStringFull ?? ""))
                .ToList();
            DrawScrollList(listRect, shown, (row, pawn) =>
            {
                var isSelected = selected.Contains(pawn);
                if (DrawSelectableRow(row, isSelected, pawn.LabelShort,
                        iconRect => Widgets.ThingIcon(iconRect, pawn)))
                {
                    if (isSelected)
                        selected.Remove(pawn);
                    else
                        selected.Add(pawn);
                }
            });
        }

        private void SetAccessMode(Page pawnPage, AccessMode mode)
        {
            if (pawnPage == Page.Colonists)
            {
                colonistMode = mode;
                ApplyAccessMode(ref lockData.ColonistDoor, mode);
            }
            else
            {
                slaveMode = mode;
                ApplyAccessMode(ref lockData.SlaveAllowed, mode);
            }
        }

        private static void ApplyAccessMode(ref DoorAllowed allowed, AccessMode mode)
        {
            allowed.Any = mode == AccessMode.Any;
            if (mode != AccessMode.Selected)
            {
                allowed.AllowedPawns.Clear();
            }
        }

        private void DrawMechPage(Rect body)
        {
            DrawDropdown(new Rect(body.x, body.y, body.width, RowHeight), ALLOWED_LABEL.Translate(),
                LabelOf(mechMode), () => new List<FloatMenuOption>
                {
                    new FloatMenuOption(ANY_LABEL.Translate(), () => SetMechMode(MechMode.Any)),
                    new FloatMenuOption(NONE_LABEL.Translate(), () => SetMechMode(MechMode.None)),
                    new FloatMenuOption(MECHANITOR_OWNS_LABEL.Translate(), () => SetMechMode(MechMode.Mechanitors)),
                    new FloatMenuOption(SELECTED_LABEL.Translate(), () => SetMechMode(MechMode.Selected))
                });

            if (mechMode == MechMode.Mechanitors)
            {
                Widgets.Label(new Rect(body.x, body.y + RowHeight + Gap, body.width, body.height - RowHeight - Gap),
                    "Locks_MechanitorsHint".Translate());
                return;
            }

            if (mechMode != MechMode.Selected)
            {
                return;
            }

            var listRect = DrawSearchWidget(new Rect(body.x, body.y + RowHeight + Gap, body.width,
                body.height - RowHeight - Gap));
            var selected = lockData.MechanoidDoor.AllowedMechanoids;
            var shown = MechKinds.Where(kind =>
                quickSearchWidget.filter.Matches(kind.LabelCap) || quickSearchWidget.filter.Matches(kind.defName)).ToList();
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
            if (mode != MechMode.Selected)
            {
                lockData.MechanoidDoor.AllowedMechanoids.Clear();
            }
        }

        #endregion

        #region Widgets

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

        private Rect DrawSearchWidget(Rect rect)
        {
            quickSearchWidget.OnGUI(new Rect(rect.x, rect.y, rect.width, QuickSearchWidget.WidgetHeight),
                () => scrollPosition = Vector2.zero);
            var top = QuickSearchWidget.WidgetHeight + 4f;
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

        private void DrawBottomButtons(Rect inRect)
        {
            var width = inRect.width * 0.25f;
            var y = inRect.height - BottomButtonsHeight;
            var changed = HasChanges;
            var applyRect = new Rect(inRect.width / 2f - width - Gap / 2f, y, width, BottomButtonsHeight);
            var closeRect = new Rect(inRect.width / 2f + Gap / 2f, y, width, BottomButtonsHeight);

            if (Widgets.ButtonText(applyRect, "Locks_UpdateButton".Translate(), active: changed) && changed)
            {
                Apply();
                Close();
            }

            if (Widgets.ButtonText(closeRect, CANCEL_BUTTON_LABEL.Translate()))
            {
                Close();
            }
        }

        public override void OnAcceptKeyPressed()
        {
            if (HasChanges)
            {
                Apply();
            }

            base.OnAcceptKeyPressed();
        }

        private void Apply()
        {
            foreach (var target in doors)
            {
                CopyUtils.SetWantedStateData(target, lockData);
            }
        }

        #endregion

        #region Data helpers

        private List<Pawn> ColonistCandidates()
        {
            var map = door.MapHeld;
            var pawns = map != null
                ? map.mapPawns.FreeColonists.Where(pawn => pawn.IsFreeNonSlaveColonist)
                : Enumerable.Empty<Pawn>();
            return pawns.Concat(lockData.ColonistDoor.AllowedPawns).Where(pawn => pawn != null && !pawn.Destroyed)
                .Distinct().OrderBy(pawn => pawn.LabelShort).ToList();
        }

        private List<Pawn> SlaveCandidates()
        {
            var map = door.MapHeld;
            var pawns = map != null ? map.mapPawns.SlavesOfColonySpawned : Enumerable.Empty<Pawn>();
            return pawns.Concat(lockData.SlaveAllowed.AllowedPawns).Where(pawn => pawn != null && !pawn.Destroyed)
                .Distinct().OrderBy(pawn => pawn.LabelShort).ToList();
        }

        private static AccessMode ModeOf(DoorAllowed allowed)
        {
            if (allowed.Any)
                return AccessMode.Any;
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
                    return ANY_LABEL.Translate();
                case AccessMode.Selected:
                    return SELECTED_LABEL.Translate();
                default:
                    return NONE_LABEL.Translate();
            }
        }

        private static string LabelOf(MechMode mode)
        {
            switch (mode)
            {
                case MechMode.Any:
                    return ANY_LABEL.Translate();
                case MechMode.Mechanitors:
                    return MECHANITOR_OWNS_LABEL.Translate();
                case MechMode.Selected:
                    return SELECTED_LABEL.Translate();
                default:
                    return NONE_LABEL.Translate();
            }
        }

        private string GetAnimalLabel()
        {
            if (!lockData.AnimalDoor.Allowed)
            {
                return NONE_LABEL;
            }

            if (lockData.AnimalDoor.PensDoor)
            {
                return PENS_DOOR_LABEL;
            }

            return lockData.AnimalDoor.OnlyPets ? PET_DOOR_LABEL : ANY_LABEL;
        }

        private string AnimalTooltip()
        {
            if (!lockData.AnimalDoor.Allowed)
            {
                return "Locks_ITabAnimalAllowedDesc".Translate();
            }

            if (lockData.AnimalDoor.PensDoor)
            {
                return "Locks_ITabPensDoorDesc".Translate();
            }

            return lockData.AnimalDoor.OnlyPets ? "Locks_ITabPetDoorDesc".Translate() : "Locks_ITabAnimalAllowedDesc".Translate();
        }

        private void ModifyAnimalsData(bool allowed, bool onlyPets, bool onlyPen)
        {
            lockData.AnimalDoor.Allowed = allowed;
            lockData.AnimalDoor.PensDoor = onlyPen;
            lockData.AnimalDoor.OnlyPets = onlyPets;
        }

        #endregion
    }
}
