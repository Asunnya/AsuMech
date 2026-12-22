using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P2BjCc;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.Tea.TeaConstants;

namespace AsuMech.Tests;

public class TeaP2BjCcLpduAiTests
{
    private const float EnumerationsGoOff = 68.72f;
    private const float ThirdStacksGoOff = 112.65f;

    private static Dictionary<PartyRole, Vector2> SpotsAt(float time, Action<TeaP2BjCcStateOverrides> pin, PartyRole player)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), TeaLpduStratTests.StratOf(typeof(TeaP2BjCcScenario)), 11, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = time + 0.5f,
            Overrides = o => pin((TeaP2BjCcStateOverrides)o),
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

    private static readonly object[] Marks =
    [
        new object[] { new[] { MeleeDpsA, MeleeDpsB }, PhysRangedDps },
        new object[] { new[] { PhysRangedDps, CasterDps }, PhysRangedDps },
        new object[] { new[] { MeleeDpsB, CasterDps }, MeleeDpsA },
        new object[] { new[] { MeleeDpsA, PhysRangedDps }, MeleeDpsA },
    ];

    [TestCaseSource(nameof(Marks))]
    public void EnumerationsFlexOnlyTheFirstMeleeAndThePhysRanged(PartyRole[] marked, PartyRole flexLeft)
    {
        var at = SpotsAt(EnumerationsGoOff - 0.1f, o =>
        {
            foreach (var dps in marked) o.Enumeration[dps] = true;
        }, player: marked.Contains(CasterDps) ? MeleeDpsB : CasterDps);
        var left = new[] { RegenHealer, MeleeDpsB, flexLeft };
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
                Assert.That(at[role].X, left.Contains(role) ? Is.LessThan(2f) : Is.GreaterThan(2f), role.ToString());
        });
    }

    [Test]
    public void TheThirdLightningGoesToTheOffTank()
    {
        float? apart = null;
        var run = ScenarioRun.Execute(typeof(TeaP2BjCcScenario), TeaLpduStratTests.StratOf(typeof(TeaP2BjCcScenario)), 11, new ScenarioRunOptions
        {
            StopAt = ThirdStacksGoOff + 0.5f,
            Probe = p =>
            {
                if (!p.Crossed(ThirdStacksGoOff - 0.2f) || p.Member(OffTank) is not { } offTank) return;
                var carrier = new[] { RegenHealer, ShieldHealer }.Select(p.Member).First(m => m!.HasStatus(StatusId.CompressedLightning))!;
                apart = Vector3.Distance(carrier.Position, offTank.Position);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(apart, Is.LessThan(4f));
    }
}
