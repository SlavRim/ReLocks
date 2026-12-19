namespace Locks.CompatibilityPatches;

internal class DoorsExpanded
{
    public static void Init()
    {
        var mod = LoadedModManager.RunningMods.FirstOrDefault(m => m.Name.Contains("Doors Expanded"));
        if (mod is null)
            return;
        Log.Message("Locks: Doors expanded found");
    }
}