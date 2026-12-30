using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.M9s;

// Where a strat sends each seat for the stomp, and the radius it wants while each bat ring explodes.
public sealed record M9sStompHomes(
    IReadOnlyList<float> Bearings, IReadOnlyList<float> StompRadii, Func<int, int, float> RadiusAfterStomp,
    IReadOnlyList<float> Radii, float BlastMargin)
{
    private const float MiddleRadius = 2f;

    public static M9sStompHomes Toxic(IReadOnlyList<float> radii) => new(
        [0f, 180f, 225f, 135f, 270f, 90f, 315f, 45f], Enumerable.Repeat(12f, 8).ToArray(), ToxicRadiusAfterStomp, radii, BlastMargin: 1.5f);

    private static float ToxicRadiusAfterStomp(int slot, int ringIndex)
        => (PartyRole)slot is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB
            ? ringIndex > 0 ? MiddleRadius : 12f
            : ringIndex < 2 ? 17f : 12f;

    private const float KrOutsideTheStomp = 11.4f;
    private const float KrTankBesideTheInnerBats = 6.5f;
    private const float KrUnderTheBoss = 5f;
    private const float KrMeleeFromTank = 45f;
    private const float KrMeleeFromMelee = 60f;
    private const float KrFirstMelee = 216f;
    private const float KrSecondMelee = 141f;

    // Tanks stand where the inner bats start, so the bats orbit away from them; the melee keep clear of the tanks.
    public static M9sStompHomes Kr(M9sBatPattern pattern, float cornerRadius)
    {
        var axis = pattern.Rings[0].BaseBearing % 180f;
        var firstTank = axis < 90f ? axis : axis + 180f;
        float[] tanks = [firstTank, (firstTank + 180f) % 360f];
        var melee = MeleeClearOf(tanks);
        return new M9sStompHomes(
            [tanks[0], tanks[1], 225f, 135f, melee[0], melee[1], 315f, 45f],
            [KrOutsideTheStomp, KrOutsideTheStomp, cornerRadius, cornerRadius, KrOutsideTheStomp, KrOutsideTheStomp, cornerRadius, cornerRadius],
            (slot, ringIndex) => KrRadiusAfterStomp((PartyRole)slot, ringIndex, cornerRadius),
            [MiddleRadius, 3.5f, KrUnderTheBoss, KrTankBesideTheInnerBats, 8.5f, 10f, KrOutsideTheStomp, 13f, 14.5f, 17f, cornerRadius],
            BlastMargin: 0.6f);
    }

    private static float KrRadiusAfterStomp(PartyRole role, int ringIndex, float cornerRadius) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => ringIndex == 0 ? KrTankBesideTheInnerBats : MiddleRadius,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => ringIndex == 0 ? KrOutsideTheStomp : MiddleRadius,
        _ => ringIndex < 2 ? cornerRadius : KrUnderTheBoss,
    };

    // They explode together, so they also keep clear of each other.
    private static float[] MeleeClearOf(float[] tanks) =>
        (from first in ClearOfTheTanks(KrFirstMelee, tanks)
         from second in ClearOfTheTanks(KrSecondMelee, tanks)
         where Apart(first, second) >= KrMeleeFromMelee
         orderby Apart(first, KrFirstMelee) + Apart(second, KrSecondMelee)
         select new[] { first, second }).First();

    private static IEnumerable<float> ClearOfTheTanks(float home, float[] tanks)
        => tanks.SelectMany(tank => new[] { tank - KrMeleeFromTank, tank + KrMeleeFromTank }).Append(home)
            .Where(bearing => tanks.All(tank => Apart(bearing, tank) >= KrMeleeFromTank - 0.01f));

    private static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, 360f));
}
