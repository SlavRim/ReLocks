namespace Locks;

/// <summary>
///   Translation keys used by the mod. The English texts are in
///   <c>Assets/Languages/English/Keyed/Keys.xml</c>; every key here must exist there.
/// </summary>
internal static class Translations
{
    #region Mod settings
    public const string ModName = "Locks_ModName";
    public const string ChildrenLock = "Locks_ChildrenLock";
    public const string ChildrenLockDescription = "Lock_ChildrenLock_Description";
    public const string PrisonBreak = "Locks_PrisonBreak";
    public const string PrisonBreakDescription = "Locks_PrisonBreak_Description";
    public const string PrisonersEatBeyondDoors = "Locks_PrisonersEatBeyondDoors";
    public const string PrisonersEatBeyondDoorsDescription = "Locks_PrisonersEatBeyondDoors_Description";
    public const string SlaveRebel = "Locks_SlaveRebel";
    public const string SlaveRebelDescription = "Locks_SlaveRebel_Description";
    public const string AlwaysPensDoor = "Locks_AlwaysPensDoor";
    public const string AlwaysPensDoorDescription = "Locks_AlwaysPensDoor_Description";
    public const string AnomaliesIgnoreLocks = "Locks_AnomaliesIgnoreLocks";
    public const string AnomaliesIgnoreLocksDescription = "Locks_AnomaliesIgnoreLocks_Description";
    public const string OpenTabOnSelect = "Locks_OpenTabOnSelect";
    public const string OpenTabOnSelectDescription = "Locks_OpenTabOnSelect_Description";
    public const string DebugWidget = "Locks_DebugWidget";
    public const string DebugWidgetDescription = "Locks_DebugWidget_Description";
    public const string ResetSettings = "Locks_ResetSettings";
    #endregion

    #region Shared labels
    public const string Locked = "Locks_Locked";
    public const string Unlocked = "Locks_Unlocked";
    public const string Any = "Locks_Any";
    public const string None = "Locks_None";
    public const string Selected = "Locks_Selected";
    public const string Allowed = "Locks_Allowed";
    public const string RoomOwners = "Locks_RoomOwners";
    public const string MechanitorsOwned = "Locks_MechanitorsOwned";
    public const string PensDoor = "Locks_PensDoor";
    public const string PetDoor = "Locks_PetDoor";
    #endregion

    #region Door inspect string
    public const string StatePrefix = "Locks_StatePrefix";
    public const string StateLocked = "Locks_StateLocked";
    public const string StateUnlocked = "Locks_StateUnlocked";
    public const string LinkedWith = "Locks_LinkedWith";
    public const string EmergencyActive = "Locks_EmergencyActive";
    public const string DesignatedWorkActive = "Locks_DesignatedWorkActive";
    #endregion

    #region Pending changes
    public const string PendingLock = "Locks_PendingLock";
    public const string PendingUnlock = "Locks_PendingUnlock";
    public const string PendingSettings = "Locks_PendingSettings";
    public const string PendingBlocked = "Locks_PendingBlocked";
    public const string PendingDescription = "Locks_PendingDesc";
    public const string PendingBlockedDescription = "Locks_PendingBlockedDesc";
    #endregion

    #region Lock button
    public const string GizmoLockedDescription = "Locks_GizmoLockedDesc";
    public const string GizmoUnlockedDescription = "Locks_GizmoUnlockedDesc";
    public const string GizmoHint = "Locks_GizmoHint";
    #endregion

    #region Copy and paste
    public const string Copy = "Locks_Copy";
    public const string CopyDescription = "Locks_CopyDesc";
    public const string Paste = "Locks_Paste";
    public const string PasteDescription = "Locks_PasteDesc";
    public const string PasteTabDescription = "Locks_PasteTabDesc";
    public const string ClipboardEmpty = "Locks_ClipboardEmpty";
    public const string CopiedMessage = "Locks_CopiedMessage";
    #endregion

    #region Linked doors
    public const string LinkSettings = "Locks_LinkSettings";
    public const string LinkSettingsDescription = "Locks_LinkSettingsDesc";
    public const string UnlinkSettings = "Locks_UnlinkSettings";
    public const string UnlinkSettingsDescription = "Locks_UnlinkSettingsDesc";
    public const string SelectLinked = "Locks_SelectLinked";
    public const string SelectLinkedDescription = "Locks_SelectLinkedDesc";
    public const string LinkSelectTwo = "Locks_LinkSelectTwo";
    public const string LinkedMessage = "Locks_LinkedMessage";
    public const string AlreadyLinked = "Locks_AlreadyLinked";
    public const string LinkedTabDescription = "Locks_LinkedTabDesc";
    public const string PlusLinked = "Locks_PlusLinked";
    #endregion

    #region Inspector tab
    public const string Label = "Locks_Label";
    public const string TabLocked = "Locks_ITabLocked";
    public const string LetTrappedOut = "Locks_LetTrappedOut";
    public const string LetTrappedOutDescription = "Locks_LetTrappedOutDesc";
    public const string TrappedStayIn = "Locks_TrappedStayIn";
    public const string LetTrappedHostilesOut = "Locks_LetTrappedHostilesOut";
    public const string LetTrappedHostilesOutDescription = "Locks_LetTrappedHostilesOutDesc";
    public const string TrappedHostilesLetOut = "Locks_TrappedHostilesLetOut";
    public const string EmergencyAccess = "Locks_EmergencyAccess";
    public const string EmergencyAccessDescription = "Locks_EmergencyAccessDesc";
    public const string NoEmergencyAccess = "Locks_NoEmergencyAccess";
    public const string DraftedIgnoreLock = "Locks_DraftedIgnoreLock";
    public const string DraftedIgnoreLockDescription = "Locks_DraftedIgnoreLockDesc";
    public const string DraftedFollowLock = "Locks_DraftedFollowLock";
    public const string AllowDesignatedWork = "Locks_AllowDesignatedWork";
    public const string AllowDesignatedWorkDescription = "Locks_AllowDesignatedWorkDesc";
    public const string NoDesignatedWork = "Locks_NoDesignatedWork";
    public const string Preference = "Locks_PathPreference";
    public const string PreferenceDescription = "Locks_PathPreferenceDesc";
    public const string PreferenceSummary = "Locks_PathPreferenceSummary";
    public const string PreferenceNormal = "Locks_PreferenceNormal";
    public const string PreferenceNormalDescription = "Locks_PreferenceNormalDesc";
    public const string PreferenceAvoid = "Locks_PreferenceAvoid";
    public const string PreferenceAvoidDescription = "Locks_PreferenceAvoidDesc";
    public const string PreferenceStronglyAvoid = "Locks_PreferenceStronglyAvoid";
    public const string PreferenceStronglyAvoidDescription = "Locks_PreferenceStronglyAvoidDesc";
    public const string PreferenceLastResort = "Locks_PreferenceLastResort";
    public const string PreferenceLastResortDescription = "Locks_PreferenceLastResortDesc";
    public const string TabLockedDescription = "Locks_ITabLockedDesc";
    public const string TabUnlockedDescription = "Locks_ITabUnlockedDesc";
    public const string TabPensDoorDescription = "Locks_ITabPensDoorDesc";
    public const string Edit = "Locks_Edit";
    public const string EditDescription = "Locks_EditDesc";
    public const string Presets = "Locks_Presets";
    public const string PresetsDescription = "Locks_PresetsDesc";
    public const string ApplySuggested = "Locks_ApplySuggested";
    public const string ApplySuggestedDescription = "Locks_ApplySuggestedDesc";
    public const string ClickToEdit = "Locks_ClickToEdit";
    #endregion

    #region Summary lines
    public const string GroupColonists = "Locks_GroupColonists";
    public const string GroupSlaves = "Locks_GroupSlaves";
    public const string GroupPrisoners = "Locks_GroupPrisoners";
    public const string AnyColonistAllowed = "Locks_AnyColonistAllowed";
    public const string ColonistNone = "Locks_ColonistNone";
    public const string FewColonist = "Locks_FewColonist";
    public const string AllowedColonist = "Locks_AllowedColonist";
    public const string RoomOwnersColonist = "Locks_RoomOwnersColonist";
    public const string AnySlaveAllowed = "Locks_AnySlaveAllowed";
    public const string SlaveNone = "Locks_SlaveNone";
    public const string FewSlave = "Locks_FewSlave";
    public const string AllowedSlaves = "Locks_AllowedSlaves";
    public const string RoomOwnersSlave = "Locks_RoomOwnersSlave";
    public const string AnyPrisonerAllowed = "Locks_AnyPrisonerAllowed";
    public const string PrisonerNone = "Locks_PrisonerNone";
    public const string FewPrisoner = "Locks_FewPrisoner";
    public const string AllowedPrisoners = "Locks_AllowedPrisoners";
    public const string RoomOwnersPrisoner = "Locks_RoomOwnersPrisoner";
    public const string RoomOwnersNone = "Locks_RoomOwnersNone";
    public const string SelectedCount = "Locks_SelectedCount";
    public const string ChildLockFor = "Locks_ChildLockFor";
    public const string ChildLockShort = "Locks_ChildLockShort";
    public const string ChildLockSummaryDescription = "Locks_ChildLockSummaryDesc";
    public const string ChildrenLockDisabled = "Locks_ChildrenLockDisabled";
    public const string Allies = "Locks_Allies";
    public const string ColonyOnly = "Locks_ColonyOnly";
    public const string VisitorsAnyDescription = "Locks_VisitorsAnyDesc";
    public const string VisitorsNoneDescription = "Locks_VisitorsNoneDesc";
    public const string AnyAnimalLabel = "Locks_AnyAnimalLabel";
    public const string NoneAnimalLabel = "Locks_NoneAnimalLabel";
    public const string OnlyPetLabel = "Locks_OnlyPetLabel";
    public const string PensDoorLabel = "Locks_PensDoorLabel";
    public const string AnimalsAnyDescription = "Locks_AnimalsAnyDesc";
    public const string AnimalsNoneDescription = "Locks_AnimalsNoneDesc";
    public const string AnimalsPetsDescription = "Locks_AnimalsPetsDesc";
    public const string AnyMechanoidAllowed = "Locks_AnyMechanoidAllowed";
    public const string OnlyMechanitorsMechs = "Locks_OnlyMechanitorsMechs";
    public const string OnlyAllowedMechs = "Locks_OnlyAllowedMechs";
    public const string AllowedMechsToolTip = "Locks_AllowedMechsToolTip";
    public const string MechanitorsHint = "Locks_MechanitorsHint";
    #endregion

    #region Settings dialog
    public const string GeneralRow = "Locks_GeneralRow";
    public const string ColonistRow = "Locks_ColonistRow";
    public const string SlavesRow = "Locks_SlavesRow";
    public const string PrisonersRow = "Locks_PrisonersRow";
    public const string VisitorsRow = "Locks_VisitorsRow";
    public const string AnimalsRow = "Locks_AnimalsRow";
    public const string MechsRow = "Locks_MechsRow";
    public const string MultipleDoors = "Locks_MultipleDoors";
    public const string SummaryHeader = "Locks_SummaryHeader";
    public const string GeneralLockedDescription = "Locks_GeneralLockedDesc";
    public const string MultipleDoorsNote = "Locks_MultipleDoorsNote";
    public const string ApplyNote = "Locks_ApplyNote";
    public const string PresetsDialogDescription = "Locks_PresetsDialogDesc";
    public const string AccessAnyDescription = "Locks_AccessAnyDesc";
    public const string AccessSelectedDescription = "Locks_AccessSelectedDesc";
    public const string AccessNoneDescription = "Locks_AccessNoneDesc";
    public const string ColonistChildLock = "Locks_ColonistChildLock";
    public const string ColonistChildLockDescription = "Locks_ColonistChildLockDesc";
    public const string SlaveChildLock = "Locks_SlaveChildLock";
    public const string SlaveChildLockDescription = "Locks_SlaveChildLockDesc";
    public const string PrisonerChildLock = "Locks_PrisonerChildLock";
    public const string PrisonerChildLockDescription = "Locks_PrisonerChildLockDesc";
    public const string RoomOwnersDescription = "Locks_RoomOwnersDesc";
    public const string RoomOwnersCurrent = "Locks_RoomOwnersCurrent";
    public const string RoomOwnersPerDoor = "Locks_RoomOwnersPerDoor";
    public const string RoomOwnersExtra = "Locks_RoomOwnersExtra";
    public const string AnimalsHint = "Locks_AnimalsHint";
    public const string MechsAnyDescription = "Locks_MechsAnyDesc";
    public const string MechsSelectedDescription = "Locks_MechsSelectedDesc";
    public const string MechsNoneDescription = "Locks_MechsNoneDesc";
    public const string SelectAll = "Locks_SelectAll";
    public const string SelectAllDescription = "Locks_SelectAllDesc";
    public const string SelectNone = "Locks_SelectNone";
    public const string SelectNoneDescription = "Locks_SelectNoneDesc";
    public const string NoCandidates = "Locks_NoCandidates";
    public const string RoomOwnerTag = "Locks_RoomOwnerTag";
    public const string WardenTag = "Locks_WardenTag";
    public const string Wardens = "Locks_Wardens";
    public const string WardensDescription = "Locks_WardensDesc";
    public const string WardensCurrent = "Locks_WardensCurrent";
    public const string WardensNone = "Locks_WardensNone";
    public const string WardensColonist = "Locks_WardensColonist";
    public const string DeadTag = "Locks_DeadTag";
    #endregion

    #region Presets
    public const string PresetActive = "Locks_PresetActive";
    public const string PresetEveryone = "Locks_PresetEveryone";
    public const string PresetEveryoneDescription = "Locks_PresetEveryoneDesc";
    public const string PresetUnlocked = "Locks_PresetUnlocked";
    public const string PresetUnlockedDescription = "Locks_PresetUnlockedDesc";
    public const string PresetBedroom = "Locks_PresetBedroom";
    public const string PresetBedroomDescription = "Locks_PresetBedroomDesc";
    public const string PresetColonistsOnly = "Locks_PresetColonistsOnly";
    public const string PresetColonistsOnlyDescription = "Locks_PresetColonistsOnlyDesc";
    public const string PresetPrisonCell = "Locks_PresetPrisonCell";
    public const string PresetPrisonCellDescription = "Locks_PresetPrisonCellDesc";
    public const string PresetPrisonersAllowed = "Locks_PresetPrisonersAllowed";
    public const string PresetPrisonersAllowedDescription = "Locks_PresetPrisonersAllowedDesc";
    public const string PresetNoVisitors = "Locks_PresetNoVisitors";
    public const string PresetNoVisitorsDescription = "Locks_PresetNoVisitorsDesc";
    public const string PresetNoSlaves = "Locks_PresetNoSlaves";
    public const string PresetNoSlavesDescription = "Locks_PresetNoSlavesDesc";
    public const string PresetNoAnimals = "Locks_PresetNoAnimals";
    public const string PresetNoAnimalsDescription = "Locks_PresetNoAnimalsDesc";
    public const string PresetPetsOnly = "Locks_PresetPetsOnly";
    public const string PresetPetsOnlyDescription = "Locks_PresetPetsOnlyDesc";
    public const string PresetPenGate = "Locks_PresetPenGate";
    public const string PresetPenGateDescription = "Locks_PresetPenGateDesc";
    #endregion

    #region Alerts and jobs
    public const string AlertLocksCantBeChanged = "Locks_AlertLocksCantBeChanged";
    public const string AlertLocksCantBeChangedDescription = "Locks_AlertLocksCantBeChangedDesc";
    public const string AlertLocksCantBeChangedDefaultDescription = "Locks_AlertLocksCantBeChangedDefaultDesc";
    public const string FailOnWrongUser = "Locks_FailOnWrongUser";
    #endregion

    #region Debug
    public const string DebugCheck = "Locks_DebugCheck";
    public const string DebugCheckDescription = "Locks_DebugCheck_Desc";
    public const string DebugNoPawn = "Locks_DebugNoPawn";
    public const string ForceReset = "Locks_ForceReset";
    public const string ForceResetDescription = "Locks_ForceReset_Desc";
    public const string SaveDebug = "Locks_SaveDebug";
    public const string Close = "Locks_Close";
    /// <summary>The game's own "Close" label.</summary>
    public const string CloseButton = nameof(CloseButton);
    public const string DebugSaved = "Locks_DebugSaved";
    public const string DebugSaveFailed = "Locks_DebugSaveFailed";
    #endregion

    #region Vanilla
    public const string CommandCopyZoneSettingsLabel = "CommandCopyZoneSettingsLabel";
    public const string CommandPasteZoneSettingsLabel = "CommandPasteZoneSettingsLabel";
    #endregion
}