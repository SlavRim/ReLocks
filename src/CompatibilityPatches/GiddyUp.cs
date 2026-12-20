namespace Locks;

/// <summary>
///   Giddy-up support without a reference to it: a ridden animal runs Giddy-up's "Mounted" job, whose first target is
///   the rider. Read only, so it is safe from path finding.
/// </summary>
internal static class GiddyUp
{
    private const string MountedDriver = "GiddyUp.Jobs.JobDriver_Mounted";

    private static JobDef? mountedJob;
    private static bool looked;

    private static JobDef? MountedJob
    {
        get
        {
            if (!looked)
            {
                var def = DefDatabase<JobDef>.GetNamedSilentFail("Mounted");
                mountedJob = def?.driverClass?.FullName == MountedDriver ? def : null;
                looked = true;
            }

            return mountedJob;
        }
    }

    /// <summary>The pawn riding <paramref name="animal" />, or null when no one rides it.</summary>
    public static Pawn? RiderOf(Pawn animal)
    {
        var mounted = MountedJob;
        if (mounted is null || animal.CurJob is not { } job || job.def != mounted)
        {
            return null;
        }

        return job.targetA.Thing is Pawn rider && rider != animal && rider.Spawned ? rider : null;
    }
}
