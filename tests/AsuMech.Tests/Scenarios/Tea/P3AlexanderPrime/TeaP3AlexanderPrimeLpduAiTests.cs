using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaP3AlexanderPrimeLpduAiTests
{
    private const int Naur = 0;
    private static readonly int Lpdu = TeaLpduStratTests.StratOf(typeof(TeaP3AlexanderPrimeScenario));

    private static Dictionary<PartyRole, Vector2> SpotsAt(int strat, float time, Action<TeaP3AlexanderPrimeStateOverrides> pin)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), strat, 3, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            StopAt = time + 0.5f,
            Overrides = o => pin((TeaP3AlexanderPrimeStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(time)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return at;
    }

    // Alexander Prime south puts the True Heart north, so the tank nearer north is on the heart's side.
    [Test]
    public void TheOffTankTakesTheFlarethrowerOnTheHeartSide([Values] bool alexanderPrimeNorth)
    {
        var at = SpotsAt(Lpdu, 60f, o => o.AlexanderPrimeNorth = alexanderPrimeNorth);
        var heart = alexanderPrimeNorth ? 1f : -1f;
        Assert.Multiple(() =>
        {
            Assert.That(at[OffTank].Y * heart, Is.GreaterThan(3f), "OT on the heart's side");
            Assert.That(at[MainTank].Y * heart, Is.LessThan(at[OffTank].Y * heart), "MT nearer the middle");
        });
        var naur = SpotsAt(Naur, 60f, o => o.AlexanderPrimeNorth = alexanderPrimeNorth);
        Assert.That(naur[MainTank].Y * heart, Is.GreaterThan(3f), "NAUR's MT takes that one");
    }

    [Test]
    public void FacingTheHeartTheTanksAndTheSentenceGoRight([Values(0, 3, 5, 6)] int spot)
    {
        var at = SpotsAt(Lpdu, 80.2f, o =>
        {
            o.SacramentSpot = spot;
            o.Debuff[MeleeDpsA] = InceptionDebuff.SharedSentence;
        });
        var heart = (22.5f + 45f * spot) * MathF.PI / 180f;
        var right = new Vector2(MathF.Cos(heart), MathF.Sin(heart));
        Assert.Multiple(() =>
        {
            foreach (var (role, position) in at)
                Assert.That(Vector2.Dot(position, right), role is MainTank or OffTank or MeleeDpsA ? Is.GreaterThan(12f) : Is.LessThan(-12f), role.ToString());
        });
    }

    [Test]
    public void TheShieldHealerBaitsTheNorthSword()
    {
        var at = SpotsAt(Lpdu, 85f, _ => { });
        Assert.That(at[ShieldHealer].Y, Is.LessThan(at[RegenHealer].Y - 2f));
    }
}
