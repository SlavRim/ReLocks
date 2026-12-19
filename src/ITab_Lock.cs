using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Locks
{
    public class ITab_Lock : ITab
    {
        private const float ButtonsHeight = 30f;
        private const float WindowGap = 15f;
        private const float MainSettingsHeight = 9 * 26f;
        private const float Spacing = 4f;

        private static readonly Vector2 WinSize = new Vector2(320f,
            MainSettingsHeight + ButtonsHeight + 2 * WindowGap + Spacing);

        public ITab_Lock()
        {
            size = WinSize;
            labelKey = "Locks_Label";
            tutorTag = "Locks";
        }

        private ThingWithComps SelDoor => SelThing as ThingWithComps;

        private LockData Data => LockUtility.GetData(SelDoor);

        public override bool IsVisible => SelDoor != null && LockUtility.ShouldGizmoBeVisible(SelDoor);

        public override void FillTab()
        {
            var door = SelDoor;
            var data = Data;
            if (door == null || data == null)
            {
                return;
            }

            var mainRect = new Rect(0f, 0f, size.x, size.y).ContractedBy(WindowGap);
            Text.Font = GameFont.Small;
            Widgets.BeginGroup(mainRect);

            var state = data.WantedState;
            var listing = new Listing_Standard(GameFont.Small);
            listing.Begin(new Rect(0f, 0f, mainRect.width, MainSettingsHeight));
            DrawSummary(listing, state, data.NeedChange, data.RoomOwners);
            if (LockLinks.IsLinked(door))
            {
                listing.Label("Locks_LinkedWith".Translate(LockLinks.Members(door, includeSelf: false).Count),
                    tooltip: "Locks_LinkedTabDesc".Translate());
            }
            listing.End();

            var buttonsY = mainRect.height - ButtonsHeight;
            var buttonWidth = (mainRect.width - 3 * Spacing) / 4f;
            var copyRect = new Rect(0f, buttonsY, buttonWidth, ButtonsHeight);
            var pasteRect = new Rect(copyRect.xMax + Spacing, buttonsY, buttonWidth, ButtonsHeight);
            var presetsRect = new Rect(pasteRect.xMax + Spacing, buttonsY, buttonWidth, ButtonsHeight);
            var editRect = new Rect(presetsRect.xMax + Spacing, buttonsY, buttonWidth, ButtonsHeight);

            if (Widgets.ButtonText(copyRect, "Locks_Copy".Translate()))
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                Clipboard.StoredState = state;
            }

            if (Widgets.ButtonText(pasteRect, "Locks_Paste".Translate(), active: Clipboard.HasState))
            {
                var stored = Clipboard.StoredState;
                if (stored.HasValue)
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    CopyUtils.SetWantedStateData(door, stored.Value);
                }
            }

            if (Widgets.ButtonText(presetsRect, "Locks_Presets".Translate()))
            {
                Find.WindowStack.Add(new FloatMenu(LockPresets.MenuOptions(state, preset =>
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    var current = LockUtility.GetData(door)?.WantedState ?? state;
                    CopyUtils.SetWantedStateData(door, preset.ApplyTo(current));
                })));
            }

            TooltipHandler.TipRegion(presetsRect, "Locks_PresetsDesc".Translate());

            if (Widgets.ButtonText(editRect, "Locks_Edit".Translate()))
            {
                Find.WindowStack.Add(new LockOptionsDialog(door));
            }

            Widgets.EndGroup();
        }

        private static void DrawSummary(Listing_Standard listing, LockState state, bool needChange,
            IReadOnlyList<Pawn> roomOwners)
        {
            var title = state.Locked ? "Locks_Locked".Translate() : "Locks_Unlocked".Translate();
            if (needChange)
            {
                title += $" ({"Locks_StateChanging".Translate()})";
            }

            listing.Label(title, tooltip: "Locks_ITabLockedDesc".Translate());
            if (state.Locked)
            {
                listing.Label(ChildLockLabel(state));
                listing.Label(state.Mode == LockMode.Allies ? "Locks_Allies".Translate() : "Locks_ColonyOnly".Translate());
                DrawPawnSummary(listing, state.ColonistDoor, roomOwners, "Locks_AnyColonistAllowed",
                    "Locks_ColonistNone", "Locks_FewColonist", "Locks_AllowedColonist", "Locks_RoomOwnersColonist");

                if (ModsConfig.IdeologyActive)
                {
                    DrawPawnSummary(listing, state.SlaveAllowed, roomOwners, "Locks_AnySlaveAllowed",
                        "Locks_SlaveNone", "Locks_FewSlave", "Locks_AllowedSlaves", "Locks_RoomOwnersSlave");
                }

                DrawPawnSummary(listing, state.PrisonerDoor, roomOwners, "Locks_AnyPrisonerAllowed",
                    "Locks_PrisonerNone", "Locks_FewPrisoner", "Locks_AllowedPrisoners", "Locks_RoomOwnersPrisoner");
            }

            listing.Label(AnimalLabel(state.AnimalDoor));

            if (state.Locked && LockUtility.BiotechActive)
            {
                DrawMechSummary(listing, state.MechanoidDoor);
            }
        }

        private static void DrawPawnSummary(Listing_Standard listing, DoorAllowed allowed,
            IReadOnlyList<Pawn> roomOwners, string anyKey, string noneKey, string fewKey, string tooltipKey,
            string roomOwnersKey)
        {
            if (allowed.Any)
            {
                listing.Label(anyKey.Translate());
                return;
            }

            var pawns = allowed.AllowedPawns?.Where(pawn => pawn != null).ToList() ?? new List<Pawn>();
            if (allowed.RoomOwners)
            {
                var everyone = roomOwners.Where(pawn => pawn != null).Concat(pawns).Distinct().ToList();
                var ownerNames = everyone.Count > 0
                    ? string.Join("\n", everyone.Select(pawn => pawn.LabelShort))
                    : "Locks_RoomOwnersNone".Translate().ToString();
                listing.Label(roomOwnersKey.Translate(), tooltip: tooltipKey.Translate(ownerNames));
                return;
            }

            if (pawns.Count == 0)
            {
                listing.Label(noneKey.Translate());
                return;
            }

            var names = string.Join("\n", pawns.Select(pawn => pawn.LabelShort));
            listing.Label(fewKey.Translate(pawns.Count), tooltip: tooltipKey.Translate(names));
        }

        private static void DrawMechSummary(Listing_Standard listing, MechanoidDoor mechs)
        {
            if (mechs.Any)
            {
                listing.Label("Locks_AnyMechanoidAllowed".Translate());
                return;
            }

            if (mechs.OnlyMechanitorsMechs)
            {
                listing.Label("Locks_OnlyMechanitorsMechs".Translate());
                return;
            }

            var allowed = mechs.AllowedMechanoids ?? new List<string>();
            var names = string.Join("\n", allowed.Select(defName =>
                DefDatabase<PawnKindDef>.GetNamedSilentFail(defName)?.LabelCap.ToString() ?? defName));
            listing.Label("Locks_OnlyAllowedMechs".Translate(allowed.Count),
                tooltip: allowed.Count > 0 ? "Locks_AllowedMechsToolTip".Translate(names).ToString() : null);
        }

        private static string ChildLockLabel(LockState state)
        {
            var groups = new List<string>();
            if (state.ColonistDoor.ChildLock)
            {
                groups.Add("Locks_GroupColonists".Translate());
            }

            if (state.SlaveAllowed.ChildLock && ModsConfig.IdeologyActive)
            {
                groups.Add("Locks_GroupSlaves".Translate());
            }

            if (state.PrisonerDoor.ChildLock)
            {
                groups.Add("Locks_GroupPrisoners".Translate());
            }

            return groups.Count == 0
                ? "Locks_ChildrenLockDisabled".Translate().ToString()
                : "Locks_ChildLockFor".Translate(string.Join(", ", groups)).ToString();
        }

        private static string AnimalLabel(AnimalDoor animalDoor)
        {
            if (!animalDoor.Allowed)
            {
                return "Locks_NoneAnimalLabel".Translate();
            }

            if (animalDoor.PensDoor)
            {
                return "Locks_PensDoorLabel".Translate();
            }

            return animalDoor.OnlyPets ? "Locks_OnlyPetLabel".Translate() : "Locks_AnyAnimalLabel".Translate();
        }
    }
}
