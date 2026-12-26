using Locks.Commands;
using Locks.Options;

namespace Locks;

public class CompProperties_Lock : CompProperties
{
    public CompProperties_Lock()
    {
        compClass = typeof(CompLock);
    }
}

public class CompLock : ThingComp
{
    private bool initialized;
    private int linkGroup;

    /// <summary>
    ///   Set for a newly built door until its first tick, when the map's regions include the door and
    ///   <see cref="ApplySurroundingsDefaults" /> can tell whether it leads to a pen, a bedroom or a storeroom.
    ///   Not saved.
    /// </summary>
    private bool checkSurroundings;

    /// <summary>Link group shared with other doors, or <see cref="LockLinks.None" />. See <see cref="LockLinks" />.</summary>
    public int LinkGroup
    {
        get => linkGroup;
        internal set => linkGroup = value;
    }

    /// <summary>Pawns this door lets out of a room the lock would keep them in. See <see cref="Locks.ExitPasses" />.</summary>
    public ExitPasses ExitPasses { get; } = new();

    /// <summary>Whether a room next to the door has a fire or someone to rescue. See <see cref="EmergencyAccess" />.</summary>
    public EmergencyAccess Emergency { get; } = new();

    /// <summary>Ordered work in a room next to the door. See <see cref="Locks.DesignatedWork" />.</summary>
    public DesignatedWork DesignatedWork { get; } = new();

    public LockData LockData
    {
        get => field ??= new LockData();
        set;
    } = new();

    public override string? CompInspectStringExtra()
    {
        if (parent.Faction != Faction.OfPlayer)
        {
            return null;
        }

        string text = Translations.StatePrefix.Translate() + " " +
                      (LockData.CurrentState.Locked ? Translations.StateLocked : Translations.StateUnlocked).Translate();

        var pending = LockSummary.PendingChange(parent, out _);
        if (!pending.NullOrEmpty())
        {
            text += "\n" + pending;
        }

        var linked = LockSummary.LinkedCount(parent);
        if (linked > 0)
        {
            text += "\n" + Translations.LinkedWith.Translate(linked);
        }

        if (Emergency.Active && LockData.WantedState is { Locked: true, EmergencyAccess: true })
        {
            text += "\n" + Translations.EmergencyActive.Translate();
        }
        else if (DesignatedWork.Active && LockData.WantedState is { Locked: true, AllowDesignatedWork: true })
        {
            text += "\n" + Translations.DesignatedWorkActive.Translate();
        }

        return text;
    }

    public override void CompTick()
    {
        base.CompTick();
        if (checkSurroundings)
        {
            checkSurroundings = false;
            ApplySurroundingsDefaults();
        }

        var data = LockData;
        if (data.UsesRoomOwners || data.RoomOwners.Count > 0)
        {
            // Bed assignments change without telling the door, so the owners are re-read every few seconds.
            LockUtility.RefreshRoomOwners(parent, force: false);
        }

        ExitPasses.Tick(parent);
        Emergency.Tick(parent);
        DesignatedWork.Tick(parent);
    }

    public override void PostExposeData()
    {
        LockData.ExposeData();
        Scribe_Values.Look(ref initialized, ScribePrefix.Locks + "Initialized");
        Scribe_Values.Look(ref linkGroup, ScribePrefix.Locks + "LinkGroup", LockLinks.None);
        ExitPasses.ExposeData();
    }

    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (mode == DestroyMode.KillFinalize && previousMap is not null && parent.Faction == Faction.OfPlayer)
        {
            // The game may place a blueprint to rebuild the door; its link and settings wait for the new door. The
            // link group is dissolved later if no blueprint came.
            RebuiltDoors.Remember(parent, this, previousMap);
            return;
        }

        if (linkGroup == LockLinks.None || previousMap is null)
        {
            return;
        }

        // A group of one is no link at all.
        var remaining = LockLinks.MembersOf(previousMap, linkGroup).Where(door => door != parent).ToList();
        if (remaining.Count == 1)
        {
            remaining[0].GetComp<CompLock>().LinkGroup = LockLinks.None;
        }
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (linkGroup == LockLinks.None || !parent.Spawned)
        {
            return;
        }

        var from = parent.TrueCenter();
        foreach (var other in LockLinks.Members(parent, includeSelf: false))
        {
            GenDraw.DrawLineBetween(from, other.TrueCenter(), SimpleColor.Green);
        }
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (!LockUtility.ShouldGizmoBeVisible(parent))
        {
            yield break;
        }

        yield return new LockGizmo(parent);
        yield return new CopySettingsGizmo(parent);
        var pasteSettingsGizmo = new PasteSettingsGizmo(parent);
        if (!Clipboard.HasState)
        {
            pasteSettingsGizmo.Disable(Translations.ClipboardEmpty.Translate());
        }

        yield return pasteSettingsGizmo;

        yield return LinkSettingsGizmo.For(parent);
        if (linkGroup != LockLinks.None)
        {
            yield return new UnlinkSettingsGizmo(parent);
            yield return new SelectLinkedGizmo(parent);
        }

        if (LocksSettings.debugButton)
        {
            yield return new DebugButtonGizmo(parent);
            yield return new ResetButtonGizmo(parent);
        }
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (!respawningAfterLoad && !initialized && RebuiltDoors.Take(parent) is { } rebuilt)
        {
            // The door built in place of a destroyed one gets back its link and settings.
            rebuilt.Data!.NextRoomOwnersRefresh = -1;
            LockData = rebuilt.Data;
            linkGroup = rebuilt.LinkGroup;
            initialized = true;
            parent.Map.reachability.ClearCache();
        }

        if (!respawningAfterLoad && linkGroup != LockLinks.None)
        {
            // A reinstalled door takes the settings its link group has now.
            var memberData = LockUtility.GetData(LockLinks.Members(parent, includeSelf: false).FirstOrDefault());
            if (memberData is not null)
            {
                CopyUtils.CopySharedSettings(parent, memberData.WantedState);
            }
        }

        if (initialized)
        {
            return;
        }

        // Saves made before this flag existed already hold the player's settings.
        initialized = true;
        if (respawningAfterLoad)
        {
            return;
        }

        // Defaults for a newly built door. Reinstalled (minified) doors keep their settings.
        if (LocksSettings.alwaysPensDoor || (LocksDefsOf.Locks_AllFenceDoors?.IsFenceGate(parent.def.defName) ?? false))
        {
            LockData.CurrentState.AnimalDoor.PensDoor = true;
            LockData.WantedState.AnimalDoor.PensDoor = true;
        }

        checkSurroundings = parent.Faction == Faction.OfPlayer && linkGroup == LockLinks.None;
    }

    /// <summary>
    ///   Defaults that depend on where a newly built door leads: the presets of
    ///   <see cref="LockPresets.SuggestedFor" />.
    /// </summary>
    private void ApplySurroundingsDefaults()
    {
        if (!parent.Spawned)
        {
            return;
        }

        var suggested = LockPresets.SuggestedFor(parent);
        if (suggested.Count == 0)
        {
            return;
        }

        var data = LockData;
        data.CurrentState = LockPresets.ApplyAll(suggested, data.CurrentState);
        data.WantedState = LockPresets.ApplyAll(suggested, data.WantedState);
        LockUtility.RefreshRoomOwners(parent, force: true);

        // Who may pass changed, so cached paths through the door are stale.
        parent.Map.reachability.ClearCache();
    }
}
