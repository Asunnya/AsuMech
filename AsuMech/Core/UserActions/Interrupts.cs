namespace AsuMech.Core.UserActions;

// The actions that stop an enemy's interruptible cast: the tanks' Interject, the physical ranged's Head Graze.
public static class Interrupts
{
    public const uint InterjectActionId = 7538;
    public const uint HeadGrazeActionId = 7551;

    public static bool KnownBy(byte classJob, uint actionId) => actionId switch
    {
        InterjectActionId => Enmity.KnowsProvoke(classJob),
        HeadGrazeActionId => (JobId)classJob is JobId.Archer or JobId.Bard or JobId.Machinist or JobId.Dancer,
        _ => false,
    };
}
