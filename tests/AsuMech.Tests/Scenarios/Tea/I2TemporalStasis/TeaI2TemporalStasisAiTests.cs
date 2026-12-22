using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.I2TemporalStasis;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaI2TemporalStasisAiTests
{
    private const int Naur = 0;
    private const int Tuufless = 1;
    private const float Frozen = 16.6f;

    private static readonly (PartyRole Role, StasisDebuff Debuff)[] Debuffs =
    [
        (MainTank, StasisDebuff.HouseArrest), (OffTank, StasisDebuff.RestrainingOrder),
        (RegenHealer, StasisDebuff.None), (ShieldHealer, StasisDebuff.AggravatedAssault),
        (MeleeDpsA, StasisDebuff.RestrainingOrder), (MeleeDpsB, StasisDebuff.None),
        (PhysRangedDps, StasisDebuff.HouseArrest), (CasterDps, StasisDebuff.AggravatedAssault),
    ];

    private static Dictionary<PartyRole, Vector2> SpotsAtTheFreeze(int strat, bool bruteJusticeEast, PartyRole player = MeleeDpsB)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaI2TemporalStasisScenario), strat, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                var overrides = (TeaI2TemporalStasisStateOverrides)o;
                overrides.BruteJusticeEast = bruteJusticeEast;
                foreach (var (role, debuff) in Debuffs) overrides.Debuff[role] = debuff;
            },
            Probe = p =>
            {
                if (!p.Crossed(Frozen)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return at;
    }

    [Test]
    public void TuuflessTakesRedGreenToTheWestRobotAndNothingToTheEast([Values] bool bruteJusticeEast)
    {
        var at = SpotsAtTheFreeze(Tuufless, bruteJusticeEast);
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { MainTank, PhysRangedDps }) Assert.That(at[role].X, Is.LessThan(0f), $"{role} red/green");
            foreach (var role in new[] { RegenHealer, MeleeDpsB }) Assert.That(at[role].X, Is.GreaterThan(0f), $"{role} nothing");
            Assert.That(at[MainTank].Y, Is.LessThan(at[PhysRangedDps].Y), "support north of the DPS");
        });
    }

    [Test]
    public void TuuflessBlueSendsTheSupportWestAndTheDpsEast([Values] bool bruteJusticeEast)
    {
        var at = SpotsAtTheFreeze(Tuufless, bruteJusticeEast, player: CasterDps);
        Assert.Multiple(() =>
        {
            Assert.That(at[OffTank].X, Is.LessThan(-10f), "support");
            Assert.That(at[MeleeDpsA].X, Is.GreaterThan(10f), "DPS");
        });
    }

    [Test]
    public void NaurStillTakesRedGreenEast()
    {
        var at = SpotsAtTheFreeze(Naur, bruteJusticeEast: true);
        Assert.That(at[MainTank].X, Is.GreaterThan(0f));
    }
}
