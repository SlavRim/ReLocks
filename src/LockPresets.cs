using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Locks
{
    /// <summary>
    ///   A named set of lock settings. Applying one changes only the settings it is about: "No animals" keeps who
    ///   else may pass, "Bedroom" replaces everything.
    /// </summary>
    public class LockPreset
    {
        public delegate void Modifier(ref LockState state);

        private readonly Modifier modify;

        public LockPreset(string key, Modifier modify)
        {
            Key = key;
            this.modify = modify;
        }

        /// <summary>Translation key prefix: <c>{Key}</c> is the label, <c>{Key}Desc</c> the tooltip.</summary>
        public string Key { get; }

        public string Label => Key.Translate();

        public string Description => (Key + "Desc").Translate();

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
        public static readonly List<LockPreset> All = new List<LockPreset>
        {
            new LockPreset("Locks_PresetEveryone", (ref LockState state) =>
            {
                var pensDoor = state.AnimalDoor.PensDoor;
                state = LockState.DefaultConfiguration();
                state.AnimalDoor.PensDoor = pensDoor;
            }),
            new LockPreset("Locks_PresetUnlocked", (ref LockState state) => state.Locked = false),
            new LockPreset("Locks_PresetBedroom", (ref LockState state) =>
            {
                state.Locked = true;
                state.Mode = LockMode.Colony;
                state.ColonistDoor = KeepChildLock(state.ColonistDoor, new DoorAllowed(false, roomOwners: true));
                state.SlaveAllowed = KeepChildLock(state.SlaveAllowed, new DoorAllowed(false, roomOwners: true));
                state.MechanoidDoor = new MechanoidDoor(false, true, new List<string>());
                state.AnimalDoor = new AnimalDoor(false, false, false);
            }),
            new LockPreset("Locks_PresetColonistsOnly", (ref LockState state) =>
            {
                state.Locked = true;
                state.Mode = LockMode.Colony;
                state.ColonistDoor = KeepChildLock(state.ColonistDoor, new DoorAllowed(true));
                state.SlaveAllowed = KeepChildLock(state.SlaveAllowed, new DoorAllowed(false));
                state.PrisonerDoor = KeepChildLock(state.PrisonerDoor, new DoorAllowed(false));
                state.MechanoidDoor = new MechanoidDoor(false, false, new List<string>());
                state.AnimalDoor = new AnimalDoor(false, false, false);
            }),
            new LockPreset("Locks_PresetPrisonCell", (ref LockState state) =>
            {
                state.Locked = true;
                state.Mode = LockMode.Colony;
                state.ColonistDoor = KeepChildLock(state.ColonistDoor, new DoorAllowed(true));
                state.PrisonerDoor = KeepChildLock(state.PrisonerDoor, new DoorAllowed(false, roomOwners: true));
                state.AnimalDoor = new AnimalDoor(false, false, false);
            }),
            new LockPreset("Locks_PresetPrisonersAllowed", (ref LockState state) =>
            {
                state.Locked = true;
                state.PrisonerDoor = KeepChildLock(state.PrisonerDoor, new DoorAllowed(true));
            }),
            new LockPreset("Locks_PresetNoVisitors", (ref LockState state) =>
            {
                state.Locked = true;
                state.Mode = LockMode.Colony;
            }),
            new LockPreset("Locks_PresetNoSlaves", (ref LockState state) =>
            {
                state.Locked = true;
                state.SlaveAllowed = KeepChildLock(state.SlaveAllowed, new DoorAllowed(false));
            }),
            new LockPreset("Locks_PresetNoAnimals",
                (ref LockState state) => state.AnimalDoor = new AnimalDoor(false, false, false)),
            new LockPreset("Locks_PresetPetsOnly",
                (ref LockState state) => state.AnimalDoor = new AnimalDoor(true, true, false)),
            new LockPreset("Locks_PresetPenGate",
                (ref LockState state) => state.AnimalDoor = new AnimalDoor(true, false, true))
        };

        /// <summary>Presets choose who may pass; the child lock is a separate choice they leave alone.</summary>
        private static DoorAllowed KeepChildLock(DoorAllowed old, DoorAllowed replacement)
        {
            replacement.ChildLock = old.ChildLock;
            return replacement;
        }

        /// <summary>Presets that make sense with the active DLCs.</summary>
        public static IEnumerable<LockPreset> Available =>
            All.Where(preset => preset.Key != "Locks_PresetNoSlaves" || ModsConfig.IdeologyActive);

        /// <summary>One menu entry per preset; <paramref name="apply" /> gets the chosen one.</summary>
        public static List<FloatMenuOption> MenuOptions(LockState current, System.Action<LockPreset> apply)
        {
            return Available.Select(preset =>
            {
                var label = preset.Label;
                if (preset.Matches(current))
                {
                    label += " " + "Locks_PresetActive".Translate();
                }

                return new FloatMenuOption(label, () => apply(preset))
                {
                    tooltip = preset.Description
                };
            }).ToList();
        }
    }
}
