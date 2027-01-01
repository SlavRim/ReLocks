namespace Locks.Options;

internal class LocksMod : Mod
{
    private static readonly float GAP_HEIGHT = 12f;

    public LocksMod(ModContentPack content) : base(content)
    {
        GetSettings<LocksSettings>();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listingStandard = new Listing_Standard();

        listingStandard.Begin(inRect);
        listingStandard.Gap(GAP_HEIGHT);

        listingStandard.Label(Translations.ChildrenLock.Translate(LocksSettings.childLockAge),
            tooltip: Translations.ChildrenLockDescription.Translate());
        LocksSettings.childLockAge = (int)listingStandard.Slider(LocksSettings.childLockAge, 0, 18);
        listingStandard.Gap(GAP_HEIGHT);

        listingStandard.CheckboxLabeled(Translations.PrisonBreak.Translate(),
            ref LocksSettings.prisonerBreakRespectsLock,
            Translations.PrisonBreakDescription.Translate());
        listingStandard.Gap(GAP_HEIGHT);

        listingStandard.CheckboxLabeled(Translations.PrisonersEatBeyondDoors.Translate(),
            ref LocksSettings.prisonersEatBeyondDoors,
            Translations.PrisonersEatBeyondDoorsDescription.Translate());
        listingStandard.Gap(GAP_HEIGHT);

        listingStandard.CheckboxLabeled(Translations.SlaveRebel.Translate(), ref LocksSettings.revoltRespectsLocks,
            Translations.SlaveRebelDescription.Translate());
        listingStandard.Gap(GAP_HEIGHT);

        listingStandard.CheckboxLabeled(Translations.AlwaysPensDoor.Translate(), ref LocksSettings.alwaysPensDoor,
            Translations.AlwaysPensDoorDescription.Translate());
        listingStandard.Gap(GAP_HEIGHT);

        if (LockUtility.AnomalyActive)
        {
            listingStandard.CheckboxLabeled(Translations.AnomaliesIgnoreLocks.Translate(),
                ref LocksSettings.anomaliesIgnoreLocks,
                Translations.AnomaliesIgnoreLocksDescription.Translate());
            listingStandard.Gap(GAP_HEIGHT);
        }

        listingStandard.CheckboxLabeled(Translations.OpenTabOnSelect.Translate(), ref LocksSettings.openTabOnSelect,
            Translations.OpenTabOnSelectDescription.Translate());
        listingStandard.Gap(GAP_HEIGHT);

        listingStandard.CheckboxLabeled(Translations.DebugWidget.Translate(), ref LocksSettings.debugButton,
            Translations.DebugWidgetDescription.Translate());
        listingStandard.Gap(GAP_HEIGHT);

        if (listingStandard.ButtonText(Translations.ResetSettings.Translate()))
        {
            LocksSettings.ResetToDefaults();
        }

        listingStandard.End();
    }

    public override string SettingsCategory()
    {
        return Translations.ModName.Translate();
    }
}