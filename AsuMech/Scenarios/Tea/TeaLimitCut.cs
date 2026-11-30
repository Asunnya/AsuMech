using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Scenarios.Tea;

public static class TeaLimitCut
{
    // Cruise Chaser's numbers going out take every Limit Cut vulnerability with them.
    public static void End(SimWorld world, SimEnemy? cruiseChaser)
    {
        cruiseChaser?.SetAnimationState(1, 0);
        foreach (var member in world.Party.ActiveMembers())
        {
            member.RemoveStatus(StatusId.MagicVulnerabilityUp);
            member.RemoveStatus(StatusId.PhysicalVulnerabilityUp);
        }
    }
}
