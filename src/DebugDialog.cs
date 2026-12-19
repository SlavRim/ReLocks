using System;
using System.IO;
using System.Text;
using Locks.Debug;
using Locks.Options;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Locks
{
    internal struct PawnDebug : IMarkdown
    {
        private readonly string FullnameNotColored;

        public PawnDebug(Pawn targetPawn)
        {
            Fullname = $"{targetPawn.NameFullColored}({targetPawn})";
            FullnameNotColored = $"{targetPawn.Name}({targetPawn})";
            KindDef = $"{targetPawn.kindDef?.defName}";
            Faction = $"{targetPawn.Faction}";
            Intelligence = $"{targetPawn.RaceProps?.intelligence}";
            IsColonist = $"{targetPawn.IsColonist}";
            IsSlave = $"{targetPawn.IsSlave}";
            IsPrisoner = $"{targetPawn.IsPrisoner}";
            HostFaction = $"{targetPawn.HostFaction}";
            Size = $"{targetPawn.BodySize}";
            BioAge = $"{targetPawn.ageTracker?.AgeBiologicalYears}";
            FenceBlocked = $"{targetPawn.RaceProps?.FenceBlocked}";
            IsRoped = $"{targetPawn.roping?.IsRopedByPawn}";
            LordJob = $"{targetPawn.GetLord()?.LordJob?.GetType().Name}";
            LordJobOpenAnyDoor = $"{targetPawn.GetLord()?.LordJob?.CanOpenAnyDoor(targetPawn) ?? false}";
#if RW_1_5_OR_GREATER
            IsMutant = $"{targetPawn.IsMutant}";
            MutantDef = $"{targetPawn.mutant?.Def.defName}";
            MutantOpenAnyDoor = $"{targetPawn.mutant?.Def.canOpenAnyDoor}";
#else
            IsMutant = "False";
            MutantDef = "";
            MutantOpenAnyDoor = "";
#endif
        }

        public string Fullname { get; }
        public string KindDef { get; }
        public string Faction { get; }
        public string Intelligence { get; }
        public string IsColonist { get; }
        public string IsSlave { get; }
        public string IsPrisoner { get; }
        public string HostFaction { get; }
        public string Size { get; }
        public string BioAge { get; }
        public string FenceBlocked { get; }
        public string IsRoped { get; }
        public string LordJob { get; }
        public string LordJobOpenAnyDoor { get; }
        public string IsMutant { get; }
        public string MutantDef { get; }
        public string MutantOpenAnyDoor { get; }

        public StringBuilder ToMarkdown()
        {
            var builder = new StringBuilder();
            builder.AppendLine("|Name|Value|");
            builder.AppendLine("|----|----|");
            builder.AppendLine($"|Fullname|{FullnameNotColored}|");
            builder.AppendLine($"|KindDef|{KindDef}|");
            builder.AppendLine($"|Faction|{Faction}|");
            builder.AppendLine($"|Intelligence|{Intelligence}|");
            builder.AppendLine($"|IsColonist|{IsColonist}|");
            builder.AppendLine($"|IsSlave|{IsSlave}|");
            builder.AppendLine($"|IsPrisoner|{IsPrisoner}|");
            builder.AppendLine($"|HostFaction|{HostFaction}|");
            builder.AppendLine($"|Size|{Size}|");
            builder.AppendLine($"|BioAge|{BioAge}|");
            builder.AppendLine($"|FenceBlocked|{FenceBlocked}|");
            builder.AppendLine($"|IsRoped|{IsRoped}|");
            builder.AppendLine($"|LordJob|{LordJob}|");
            builder.AppendLine($"|IsMutant|{IsMutant}|");
            builder.AppendLine($"|MutantDef|{MutantDef}|");
            builder.AppendLine($"|MutantOpenAnyDoor|{MutantOpenAnyDoor}|");
            return builder;
        }
    }

    public class DebugDialog : Window
    {
        private const float ButtonHeight = 40f;
        private const float Gap = 10f;
        private readonly StringBuilder builder;
        private readonly ThingWithComps parent;
        private readonly Pawn pawn;
        private readonly bool result;
        private readonly PawnDebug targetPawn;
        private Vector2 leftScroll;
        private Vector2 rightScroll;

        public DebugDialog(ThingWithComps parent, Pawn pawn, StringBuilder builder, bool result)
        {
            this.parent = parent;
            this.pawn = pawn;
            targetPawn = new PawnDebug(pawn);
            this.builder = builder;
            this.result = result;
            doCloseX = true;
            draggable = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(UI.screenWidth * 0.5f, UI.screenHeight * 0.7f);

        private bool FinalResult => parent.IsHackable() ? result && parent.IsHacked() : result;

        public override void DoWindowContents(Rect inRect)
        {
            var height = inRect.height - ButtonHeight - Gap;
            var half = (inRect.width - Gap) / 2f;
            DrawScrollingText(new Rect(0f, 0f, half, height), LeftText(), ref leftScroll);
            DrawScrollingText(new Rect(half + Gap, 0f, half, height), RightText(), ref rightScroll);
            DoButtons(inRect);
        }

        private static void DrawScrollingText(Rect outRect, string text, ref Vector2 scroll)
        {
            Widgets.DrawMenuSection(outRect);
            outRect = outRect.ContractedBy(Gap);
            var width = outRect.width - 16f;
            var viewRect = new Rect(0f, 0f, width, Text.CalcHeight(text, width));
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            Widgets.Label(viewRect, text);
            Widgets.EndScrollView();
        }

        private string LeftText()
        {
            var text = new StringBuilder();
            text.AppendLine($"Player faction: {Faction.OfPlayer}");
            text.AppendLine();
            text.AppendLine($"Pawn Name: {targetPawn.Fullname}");
            text.AppendLine($"Pawn KindDef: {targetPawn.KindDef}");
            text.AppendLine($"Pawn Faction: {targetPawn.Faction}");
            text.AppendLine($"Intelligence: {targetPawn.Intelligence}");
            text.AppendLine($"IsColonist: {targetPawn.IsColonist}");
            text.AppendLine($"IsPrisoner: {targetPawn.IsPrisoner}");
            text.AppendLine($"IsSlave: {targetPawn.IsSlave}");
            text.AppendLine($"Pawn Host faction: {targetPawn.HostFaction}");
            text.AppendLine($"Pawn size: {targetPawn.Size}");
            text.AppendLine($"Pawn bioAge: {targetPawn.BioAge}");
            text.AppendLine($"Pawn FenceBlocked: {targetPawn.FenceBlocked}");
            text.AppendLine($"Pawn is roped: {targetPawn.IsRoped}");
            text.AppendLine($"Pawn LordJob: {targetPawn.LordJob}");
            text.AppendLine($"Pawn LordJob can open any door: {targetPawn.LordJobOpenAnyDoor}");
            if (LockUtility.AnomalyActive)
            {
                text.AppendLine($"IsMutant: {targetPawn.IsMutant}");
                text.AppendLine($"Mutant def: {targetPawn.MutantDef}");
                text.AppendLine($"Mutant can open anyDoor: {targetPawn.MutantOpenAnyDoor}");
            }

            text.AppendLine();
            text.AppendLine($"Door def: {parent.def.defName}");
            text.AppendLine($"Door faction: {parent.Faction}");
            text.AppendLine();
            text.AppendLine($"ChildLock age: {LocksSettings.childLockAge}");
            text.AppendLine($"Anomalies ignore doors: {LocksSettings.anomaliesIgnoreLocks}");
            text.AppendLine($"Prisoner break respect doors: {LocksSettings.prisonerBreakRespectsLock}");
            text.AppendLine($"Revolt respect doors: {LocksSettings.revoltRespectsLocks}");
            return text.ToString();
        }

        private string RightText()
        {
            var verdict = parent.IsHackable()
                ? $"Pawn can use doors: {FinalResult}. Door hacked: {parent.IsHacked()}"
                : $"Pawn can use doors: {FinalResult}";
            return verdict + "\n\nDebug logic flow:\n" + builder;
        }

        private void DoButtons(Rect inRect)
        {
            var width = inRect.width * 0.25f;
            var y = inRect.height - ButtonHeight;
            var saveRect = new Rect(inRect.width / 2f - width - Gap / 2f, y, width, ButtonHeight);
            var closeRect = new Rect(inRect.width / 2f + Gap / 2f, y, width, ButtonHeight);
            if (Widgets.ButtonText(saveRect, Translations.SaveDebug.Translate()))
            {
                Save();
            }

            if (Widgets.ButtonText(closeRect, Translations.Close.Translate()))
            {
                Close();
            }
        }

        private void Save()
        {
            var name = GenFile.SanitizedFileName($"{parent.def.defName}-vs-{pawn.Name?.ToStringShort ?? pawn.ThingID}");
            try
            {
                var folder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                if (folder.NullOrEmpty() || !Directory.Exists(folder))
                {
                    folder = GenFilePaths.SaveDataFolderPath;
                }

                var filePath = Path.Combine(folder, name + ".md");
                File.WriteAllText(filePath, BuildMarkdown(name));
                Messages.Message(Translations.DebugSaved.Translate(filePath), MessageTypeDefOf.TaskCompletion, false);
                Close();
            }
            catch (Exception e)
            {
                Log.Error($"Locks: could not save the debug report: {e}");
                Messages.Message(Translations.DebugSaveFailed.Translate(e.Message), MessageTypeDefOf.RejectInput, false);
            }
        }

        private string BuildMarkdown(string title)
        {
            var mdBuilder = new StringBuilder();
            mdBuilder.AppendLine($"# {title}");
            mdBuilder.AppendLine($"Locks {Initialization.VERSION}");
            mdBuilder.AppendLine("## Player faction");
            mdBuilder.AppendLine($"{Faction.OfPlayer}");
            mdBuilder.AppendLine("## Pawn");
            mdBuilder.Append(targetPawn.ToMarkdown());
            mdBuilder.AppendLine("## Door");
            mdBuilder.AppendLine("|Name|Value|");
            mdBuilder.AppendLine("|----|----|");
            mdBuilder.AppendLine($"|Door def|{parent.def.defName}|");
            mdBuilder.AppendLine($"|Door faction|{parent.Faction}|");
            if (parent.IsHackable())
            {
                mdBuilder.AppendLine($"|Door hacked|{parent.IsHacked()}|");
            }

            mdBuilder.AppendLine("## Door settings");
            mdBuilder.Append(LockUtility.GetRespectedState(parent, pawn).ToMarkdown());
            mdBuilder.AppendLine("## Mod settings");
            mdBuilder.Append(LocksSettings.ToMarkdown());
            mdBuilder.AppendLine($"|Anomaly Active|{LockUtility.AnomalyActive}|");
            mdBuilder.AppendLine(parent.IsHackable()
                ? $"## Debug logic flow for result {FinalResult}. Doors are hacked: {parent.IsHacked()}"
                : $"## Debug logic flow for result {FinalResult}");
            foreach (var line in builder.ToString().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                mdBuilder.AppendLine($"- {line}");
            }

            return mdBuilder.ToString();
        }
    }
}
