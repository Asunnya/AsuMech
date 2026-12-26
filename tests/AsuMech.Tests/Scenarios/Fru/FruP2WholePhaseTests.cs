using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Scenarios.Fru.FruConstants;

namespace AsuMech.Tests;

public class FruP2WholePhaseTests
{
    private static WholePhaseTimeline? recorded;
    private static WholePhaseTimeline Phase => recorded ??= WholePhaseTimeline.Record(typeof(FruP2UsurperOfFrostScenario));
    private static readonly string Usurper = new FruP2UsurperOfFrostScenario().Name;

    [Test]
    public void ItClearsStraightThrough()
        => Assert.That(Phase.Run.Passed, Phase.Run.ToString());

    [Test]
    public void TheUsurperOfFrostPlaysTheWholePhaseAsOnePart()
        => Assert.That(Phase.Parts, Is.EqualTo(new[] { Usurper }));

    [Test]
    public void DiamondDustComesAsLongAfterTheSecondSlapAsInRetail()
        => Assert.That(Phase.FirstCast(Usurper, ActionId.MirrorImage) - Phase.LastAbility(Usurper, ActionId.QuadrupleSlapSecond),
            Is.EqualTo(6.5f).Within(1f));

    [Test]
    public void MirrorMirrorComesAsLongAfterTwinStillnessAsInRetail()
        => Assert.That(Phase.FirstCast(Usurper, ActionId.HallowedRayCast) - Phase.LastAbility(Usurper, ActionId.TwinSilenceSecond, ActionId.TwinStillnessSecond),
            Is.EqualTo(5.76f).Within(0.5f));

    [Test]
    public void LightRampantComesAsLongAfterBanishAsInRetail()
    {
        var lightRampant = Phase.FirstCast(Usurper, ActionId.LightRampant);
        var banish = Phase.Rows.Where(r => r.Kind == "ability" && r.At < lightRampant
                                           && r.Id is ActionId.BanishPairs or ActionId.BanishSpread).Max(r => r.At);
        Assert.That(lightRampant - banish, Is.EqualTo(4.5f).Within(0.5f));
    }

    [Test]
    public void IceVeilComesAsLongAfterTheHouseOfLightAsInRetail()
        => Assert.That(Phase.FirstCast(Usurper, ActionId.AbsoluteZero) - Phase.LastAbility(Usurper, ActionId.HouseOfLight),
            Is.EqualTo(8.4f).Within(0.5f));

    [Test]
    public void TheUsurperTurnsSouthForAbsoluteZero()
    {
        var cast = Phase.Rows.Single(r => r.Kind == "cast" && r.Id == ActionId.AbsoluteZero);
        Assert.That(float.Parse(cast.Raw["rot"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(0f).Within(0.01f));
    }

    [Test]
    public void TheUsurperChangesStanceAroundHerMirrorMirrorKick()
    {
        // 0x31 sets the mode attribute flags.
        var stances = Phase.Rows.Where(r => r.Kind == "ac" && r.Raw["id"] == "0x31" && r.At is > 95f and < 115f).ToList();
        Assert.That(stances.Select(r => r.Raw["p"].Split(',')[0]), Is.EqualTo(new[] { "0xF9", "0xFC" }));
        Assert.That(stances.Select(r => r.At), Is.EqualTo(new[] { 102.22f, 108.55f }).Within(0.1f));
    }

    [Test]
    public void OneUsurperPlaysThePhaseThrough()
        => Assert.That(Phase.Rows.Count(r => r.Kind == "spawn" && r.Id == BNpcBaseId.UsurperP2), Is.EqualTo(1));

    [Test]
    public void TheIntermissionsTrackStartsAsTheVeilTurnsInvincible()
    {
        var music = Phase.Rows.Single(r => r.Kind == "bgm" && r.Id == BgmId.Intermission);
        var invincible = Phase.Rows.First(r => r.Kind == "status_gain" && r.Id == StatusId.Invincibility);
        Assert.That(music.At, Is.EqualTo(invincible.At).Within(0.05f));
    }

    [Test]
    public void ThePhaseEndsAsTheIceVeilFalls()
        => Assert.That(Phase.Rows.Where(r => r.Kind is "cast" or "ability").Max(r => r.At), Is.LessThanOrEqualTo(FruP2UsurperOfFrostPractice.PhaseEnd));

    [Test]
    public void TheOraclesTrackIsLeftToP3()
        => Assert.That(Phase.Rows.Any(r => r.Kind == "bgm" && r.Id == BgmId.Oracle), Is.False);
}
