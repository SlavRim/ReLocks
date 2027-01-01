using System.Text;

namespace Locks.Options;

public class LocksSettings : ModSettings
{
    public const int DefaultChildLockAge = 6;

    public static int childLockAge = DefaultChildLockAge;
    public static bool prisonerBreakRespectsLock = true;
    public static bool prisonersEatBeyondDoors = true;
    public static bool revoltRespectsLocks = true;
    public static bool alwaysPensDoor;
    public static bool anomaliesIgnoreLocks = true;
    public static bool openTabOnSelect = true;
    public static bool debugButton;

    public static void ResetToDefaults()
    {
        childLockAge = DefaultChildLockAge;
        prisonerBreakRespectsLock = true;
        prisonersEatBeyondDoors = true;
        revoltRespectsLocks = true;
        alwaysPensDoor = false;
        anomaliesIgnoreLocks = true;
        openTabOnSelect = true;
        debugButton = false;
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref childLockAge, ScribePrefix.Locks + nameof(childLockAge), DefaultChildLockAge, true);

        Scribe_Values.Look(ref prisonerBreakRespectsLock, ScribePrefix.Locks + "BreakRespectsLocks", true, true);
        Scribe_Values.Look(ref prisonersEatBeyondDoors, ScribePrefix.Locks + nameof(prisonersEatBeyondDoors), true, true);
        Scribe_Values.Look(ref revoltRespectsLocks, ScribePrefix.Locks + "RevoltRespectLocks", true, true);

        Scribe_Values.Look(ref alwaysPensDoor, ScribePrefix.Locks + "AlwaysPensDoor", false, true);
        Scribe_Values.Look(ref anomaliesIgnoreLocks, ScribePrefix.Locks + "AnomaliesIgnoreLocks", true, true);
        Scribe_Values.Look(ref openTabOnSelect, ScribePrefix.Locks + "OpenTabOnSelect", true, true);
        Scribe_Values.Look(ref debugButton, ScribePrefix.Locks + "DebugButton", false, true);
    }

    public static StringBuilder ToMarkdown()
    {
        var builder = new StringBuilder();
        builder.AppendLine("|Name|Value|");
        builder.AppendLine("|----|----|");
        builder.AppendLine($"|childLockAge|{childLockAge}|");
        builder.AppendLine($"|prisonerBreakRespectsLock|{prisonerBreakRespectsLock}|");
        builder.AppendLine($"|prisonersEatBeyondDoors|{prisonersEatBeyondDoors}|");
        builder.AppendLine($"|revoltRespectsLocks|{revoltRespectsLocks}|");
        builder.AppendLine($"|alwaysPensDoor|{alwaysPensDoor}|");
        builder.AppendLine($"|anomaliesIgnoreLocks|{anomaliesIgnoreLocks}|");
        builder.AppendLine($"|openTabOnSelect|{openTabOnSelect}|");
        builder.AppendLine($"|debugButton|{debugButton}|");
        return builder;
    }
}