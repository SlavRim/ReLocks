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
        private const float ButtonWidth = 80f;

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

        protected override void FillTab()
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
            DrawSummary(listing, state, data.NeedChange);
            if (LockLinks.IsLinked(door))
            {
                listing.Label("Locks_LinkedWith".Translate(LockLinks.Members(door, includeSelf: false).Count),
                    tooltip: "Locks_LinkedTabDesc".Translate());
            }
            listing.End();

            var buttonsY = mainRect.height - ButtonsHeight;
            var totalWidth = 3 * ButtonWidth + 2 * Spacing;
            var startX = (mainRect.width - totalWidth) / 2f;
            var copyRect = new Rect(startX, buttonsY, ButtonWidth, ButtonsHeight);
            var pasteRect = new Rect(copyRect.xMax + Spacing, buttonsY, ButtonWidth, ButtonsHeight);
            var editRect = new Rect(pasteRect.xMax + Spacing, buttonsY, ButtonWidth, ButtonsHeight);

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

            if (Widgets.ButtonText(editRect, "Locks_Edit".Translate()))
            {
                Find.WindowStack.Add(new LockOptionsDialog(door));
            }

            Widgets.EndGroup();
        }

        private static void DrawSummary(Listing_Standard listing, LockState state, bool needChange)
        {
            var title = state.Locked ? "Locks_Locked".Translate() : "Locks_Unlocked".Translate();
            if (needChange)
            {
                title += $" ({"Locks_StateChanging".Translate()})";
            }

            listing.Label(title, tooltip: "Locks_ITabLockedDesc".Translate());
            if (state.Locked)
            {
                listing.Label(state.ChildLock
                    ? "Locks_ChildrenLockEnabled".Translate()
                    : "Locks_ChildrenLockDisabled".Translate());
                listing.Label(state.Mode == LockMode.Allies ? "Locks_Allies".Translate() : "Locks_ColonyOnly".Translate());
                DrawPawnSummary(listing, state.ColonistDoor, "Locks_AnyColonistAllowed", "Locks_ColonistNone",
                    "Locks_FewColonist", "Locks_AllowedColonist");

                if (ModsConfig.IdeologyActive)
                {
                    DrawPawnSummary(listing, state.SlaveAllowed, "Locks_AnySlaveAllowed", "Locks_SlaveNone",
                        "Locks_FewSlave", "Locks_AllowedSlaves");
                }
            }

            listing.Label(AnimalLabel(state.AnimalDoor));

            if (state.Locked && LockUtility.BiotechActive)
            {
                DrawMechSummary(listing, state.MechanoidDoor);
            }
        }

        private static void DrawPawnSummary(Listing_Standard listing, DoorAllowed allowed, string anyKey,
            string noneKey, string fewKey, string tooltipKey)
        {
            if (allowed.Any)
            {
                listing.Label(anyKey.Translate());
                return;
            }

            var pawns = allowed.AllowedPawns?.Where(pawn => pawn != null).ToList() ?? new List<Pawn>();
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
