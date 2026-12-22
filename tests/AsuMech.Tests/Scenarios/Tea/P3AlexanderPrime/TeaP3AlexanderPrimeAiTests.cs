using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public class TeaP3AlexanderPrimeAiTests
{
    private const int Tuufless = 1;
    private const float EnumerationsGoOff = 165.6f;

    private static Dictionary<PartyRole, Vector2> SpotsAtTheEnumerations(PartyRole[] marked)
    {
        var at = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Tuufless, 3, new ScenarioRunOptions
        {
            PlayerRole = marked.Contains(CasterDps) ? MeleeDpsA : CasterDps,
            StopAt = EnumerationsGoOff + 1f,
            Overrides = o =>
            {
                var overrides = (TeaP3AlexanderPrimeStateOverrides)o;
                foreach (var dps in new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps }) overrides.Enumeration[dps] = marked.Contains(dps);
            },
            Probe = p =>
            {
                if (!p.Crossed(EnumerationsGoOff)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member) at[role] = new Vector2(member.Position.X, member.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return at;
    }

    private static readonly object[] Marks =
    [
        new object[] { new[] { MeleeDpsA, MeleeDpsB }, new[] { MeleeDpsA, PhysRangedDps, RegenHealer } },
        new object[] { new[] { PhysRangedDps, CasterDps }, new[] { MeleeDpsA, PhysRangedDps, RegenHealer } },
        new object[] { new[] { MeleeDpsA, PhysRangedDps }, new[] { MeleeDpsB, PhysRangedDps, RegenHealer } },
        new object[] { new[] { MeleeDpsB, CasterDps }, new[] { MeleeDpsB, PhysRangedDps, RegenHealer } },
    ];

    [TestCaseSource(nameof(Marks))]
    public void TuuflessTakesEnumerationsWestAndEastSwappingOnlyTheMelee(PartyRole[] marked, PartyRole[] west)
    {
        var at = SpotsAtTheEnumerations(marked);
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps })
                Assert.That(at[role].X, west.Contains(role) ? Is.LessThan(-3f) : Is.GreaterThan(3f), role.ToString());
            Assert.That(MathF.Abs(at[MainTank].X), Is.LessThan(2f), "MT out of both");
            Assert.That(MathF.Abs(at[OffTank].X), Is.LessThan(2f), "ST out of both");
        });
    }
}
