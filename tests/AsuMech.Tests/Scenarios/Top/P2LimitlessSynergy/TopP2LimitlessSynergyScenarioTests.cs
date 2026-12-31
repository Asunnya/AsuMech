using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Top.P2LimitlessSynergy;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Top.TopConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests.Scenarios.Top.P2LimitlessSynergy;

// Sword clones pinned NE and SW, arrow clone N, shield clone 2 o'clock, unless a test says otherwise.
// The off tank baits the NE clone at (17.9, -6.5), the main tank the SW one at (-17.9, 6.5).
public class TopP2LimitlessSynergyScenarioTests
{
    private static NegativeRun<TopP2LimitlessSynergyScenario> Player(PartyRole role, Action<TopP2LimitlessSynergyStateOverrides>? set = null)
        => Negative<TopP2LimitlessSynergyScenario>(role).Overrides<TopP2LimitlessSynergyStateOverrides>(o =>
        {
            o.Blades = BladeCorner.NE;
            o.ArrowClock = 12;
            o.ShieldClock = 2;
            set?.Invoke(o);
        });

    [Test]
    public void DiesOnTheArrowsLine()
        => Player(MeleeDpsA, o => o.Arrow[MeleeDpsA] = true)
            .TeleportAt(25f, to: new(0, 0))
            .ShouldKill(ActionId.SagittariusArrow, MeleeDpsA);

    [Test]
    public void DiesInASwordClonesCone()
        => Player(MeleeDpsA)
            .TeleportAt(25.5f, to: new(14, -3))
            .ShouldKill(ActionId.BladedanceCone, MeleeDpsA);

    // Between the clone and the tank: takes the tether, and the tank is one of the others then.
    [Test]
    public void DiesHoldingASwordClonesTether()
        => Player(MeleeDpsA)
            .TeleportAt(24f, to: new(16.7f, -11f))
            .ShouldKill(ActionId.BladedanceCone, MeleeDpsA, OffTank);

    // Farther from the shield clone than both tanks, so never its target.
    [Test]
    public void BeyondDefenseKillsWhoeverStandsByItsTarget()
        => Player(RegenHealer, o => o.BeyondDefense[MainTank] = true)
            .At(36.5f, p => p.Member(RegenHealer)!.SetPosition(Vector3.Lerp(p.Member(MainTank)!.Position, Vector3.Zero, 0.4f)))
            .ShouldKill(ActionId.BeyondDefenseAOE, RegenHealer);

    [Test]
    public void TheBeyondDefenseTargetDiesInThePilePitch()
        => Player(MainTank, o => o.BeyondDefense[MainTank] = true)
            .TeleportAt(39f, to: new(0, 0))
            .ShouldKill(ActionId.PilePitch, MainTank);

    [Test]
    public void PilePitchKillsAStackOfTwo()
    {
        var run = Player(MainTank, o => o.BeyondDefense[MainTank] = true);
        foreach (var role in AllBut(MainTank, OffTank, RegenHealer)) run = run.MoveBotAt(39.5f, role, new(-14, 14));
        run.ShouldKillSomeone(ActionId.PilePitch);
    }

    [Test]
    public void NobodyDiesWhateverTheClonesRoll(
        [Values(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12)] int arrow, [Values] BladeCorner blades, [Values(MainTank, OffTank, CasterDps)] PartyRole player)
    {
        var run = ScenarioRun.Execute(typeof(TopP2LimitlessSynergyScenario), 0, arrow, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                ((TopP2LimitlessSynergyStateOverrides)o).ArrowClock = arrow;
                ((TopP2LimitlessSynergyStateOverrides)o).Blades = blades;
            },
        });
        Assert.That(run.Passed, run.ToString());
    }
}
