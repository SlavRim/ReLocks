namespace Locks;

/// <summary>
///   A named set of lock settings. Applying one changes only the settings it is about: "No animals" keeps who
///   else may pass, "Bedroom" replaces everything.
/// </summary>
public class LockPreset
{
    public delegate void Modifier(ref LockState state);

    private readonly Modifier modify;

    public LockPreset(string key, string descriptionKey, Modifier modify)
    {
        Key = key;
        DescriptionKey = descriptionKey;
        this.modify = modify;
    }

    /// <summary>Translation key of the label; also identifies the preset.</summary>
    public string Key { get; }

    /// <summary>Translation key of the tooltip.</summary>
    public string DescriptionKey { get; }

    public string Label => Key.Translate();

    public string Description => DescriptionKey.Translate();

    /// <summary>Returns <paramref name="state" /> with the preset applied. The input is not changed.</summary>
    public LockState ApplyTo(LockState state)
    {
        var result = state.Clone();
        result.EnsureInitialized();
        modify(ref result);
        result.EnsureInitialized();
        return result;
    }

    public bool Matches(LockState state)
    {
        return ApplyTo(state) == state;
    }
}

public static class LockPresets
{
    public static readonly List<LockPreset> All =
    [

        new LockPreset(Translations.PresetEveryone, Translations.PresetEveryoneDescription, (ref LockState state) =>
        {
            var pensDoor = state.AnimalDoor.PensDoor;
            var letTrappedOut = state.LetTrappedOut;
            var letTrappedHostilesOut = state.LetTrappedHostilesOut;
            var emergencyAccess = state.EmergencyAccess;
            var draftedIgnoreLock = state.DraftedIgnoreLock;
            var allowDesignatedWork = state.AllowDesignatedWork;
            var preference = state.Preference;
            state = LockState.DefaultConfiguration();
            state.AnimalDoor.PensDoor = pensDoor;
            state.LetTrappedOut = letTrappedOut;
            state.LetTrappedHostilesOut = letTrappedHostilesOut;
            state.EmergencyAccess = emergencyAccess;
            state.DraftedIgnoreLock = draftedIgnoreLock;
            state.AllowDesignatedWork = allowDesignatedWork;
            state.Preference = preference;
        }),

        new LockPreset(Translations.PresetUnlocked, Translations.PresetUnlockedDescription,
            (ref LockState state) => state.Locked = false),

        new LockPreset(Translations.PresetBedroom, Translations.PresetBedroomDescription, (ref LockState state) =>
        {
            state.Locked = true;
            state.Mode = LockMode.Colony;
            state.ColonistDoor = KeepChildLock(state.ColonistDoor, new DoorAllowed { Any = false, RoomOwners = true });
            state.SlaveAllowed = KeepChildLock(state.SlaveAllowed, new DoorAllowed { Any = false, RoomOwners = true });
            state.MechanoidDoor = new MechanoidDoor { Any = false, OnlyMechanitorsMechs = true };
            state.AnimalDoor = new AnimalDoor { Allowed = false };
        }),

        new LockPreset(Translations.PresetColonistsOnly, Translations.PresetColonistsOnlyDescription,
            (ref LockState state) =>
            {
                state.Locked = true;
                state.Mode = LockMode.Colony;
                state.ColonistDoor = KeepChildLock(state.ColonistDoor, new DoorAllowed { Any = true });
                state.SlaveAllowed = KeepChildLock(state.SlaveAllowed, new DoorAllowed { Any = false });
                state.PrisonerDoor = KeepChildLock(state.PrisonerDoor, new DoorAllowed { Any = false });
                state.MechanoidDoor = new MechanoidDoor { Any = false };
                state.AnimalDoor = new AnimalDoor { Allowed = false };
            }),

        new LockPreset(Translations.PresetPrisonCell, Translations.PresetPrisonCellDescription,
            (ref LockState state) =>
            {
                state.Locked = true;
                state.Mode = LockMode.Colony;
                state.ColonistDoor = KeepChildLock(state.ColonistDoor, new DoorAllowed { Any = true });
                state.PrisonerDoor = KeepChildLock(state.PrisonerDoor, new DoorAllowed { Any = false, RoomOwners = true });
                state.AnimalDoor = new AnimalDoor { Allowed = false };
            }),

        new LockPreset(Translations.PresetPrisonersAllowed, Translations.PresetPrisonersAllowedDescription,
            (ref LockState state) =>
            {
                state.Locked = true;
                state.PrisonerDoor = KeepChildLock(state.PrisonerDoor, new DoorAllowed { Any = true });
            }),

        new LockPreset(Translations.PresetNoVisitors, Translations.PresetNoVisitorsDescription,
            (ref LockState state) =>
            {
                state.Locked = true;
                state.Mode = LockMode.Colony;
            }),

        new LockPreset(Translations.PresetNoSlaves, Translations.PresetNoSlavesDescription, (ref LockState state) =>
        {
            state.Locked = true;
            state.SlaveAllowed = KeepChildLock(state.SlaveAllowed, new DoorAllowed { Any = false });
        }),

        new LockPreset(Translations.PresetNoAnimals, Translations.PresetNoAnimalsDescription,
            (ref LockState state) => state.AnimalDoor = new AnimalDoor { Allowed = false }),

        new LockPreset(Translations.PresetPetsOnly, Translations.PresetPetsOnlyDescription,
            (ref LockState state) => state.AnimalDoor = new AnimalDoor { Allowed = true, OnlyPets = true }),

        new LockPreset(Translations.PresetPenGate, Translations.PresetPenGateDescription,
            (ref LockState state) => state.AnimalDoor = new AnimalDoor { Allowed = true, PensDoor = true })
    ];

    /// <summary>Presets choose who may pass; the child lock is a separate choice they leave alone.</summary>
    private static DoorAllowed KeepChildLock(DoorAllowed old, DoorAllowed replacement)
    {
        replacement.ChildLock = old.ChildLock;
        return replacement;
    }

    /// <summary>
    ///   Presets that fit where <paramref name="door" /> leads, in the order they apply: "Bedroom" for a door into a
    ///   bedroom or barracks; otherwise "No visitors" for a door into a storeroom and "No animals" for a door into
    ///   an animal pen. Reads regions and rooms, so main thread only.
    /// </summary>
    public static List<LockPreset> SuggestedFor(Thing door)
    {
        if (!door.Spawned)
        {
            return [];
        }

        if (LockUtility.LeadsToBedroom(door))
        {
            return [ByKey(Translations.PresetBedroom)];
        }

        var suggested = new List<LockPreset>();
        if (LockUtility.LeadsToStoreroom(door))
        {
            suggested.Add(ByKey(Translations.PresetNoVisitors));
        }

        // A pens door (a fence gate) already keeps the pen animals in and lets pets through; "No animals" would
        // switch its pens rule off.
        var pensDoor = LockUtility.GetData(door as ThingWithComps)?.WantedState.AnimalDoor.PensDoor ?? false;
        if (!pensDoor && LockUtility.LeadsToPen(door))
        {
            suggested.Add(ByKey(Translations.PresetNoAnimals));
        }

        return suggested;
    }

    /// <summary>Returns <paramref name="state" /> with every preset in <paramref name="presets" /> applied.</summary>
    public static LockState ApplyAll(IEnumerable<LockPreset> presets, LockState state)
    {
        return presets.Aggregate(state, (current, preset) => preset.ApplyTo(current));
    }

    /// <summary>Label for a list of presets, such as the suggested ones.</summary>
    public static string Labels(IEnumerable<LockPreset> presets)
    {
        return string.Join(", ", presets.Select(preset => preset.Label));
    }

    private static LockPreset ByKey(string key)
    {
        return All.First(preset => preset.Key == key);
    }

    /// <summary>Presets that make sense with the active DLCs.</summary>
    public static IEnumerable<LockPreset> Available =>
        All.Where(preset => preset.Key != Translations.PresetNoSlaves || ModsConfig.IdeologyActive);

    /// <summary>One menu entry per preset; <paramref name="apply" /> gets the chosen one.</summary>
    public static List<FloatMenuOption> MenuOptions(LockState current, System.Action<LockPreset> apply)
    {
        return
        [
            .. Available.Select(preset =>
            {
                var label = preset.Label;
                if (preset.Matches(current))
                {
                    label += " " + Translations.PresetActive.Translate();
                }

                return new FloatMenuOption(label, () => apply(preset))
                {
                    tooltip = preset.Description
                };
            })
        ];
    }
}