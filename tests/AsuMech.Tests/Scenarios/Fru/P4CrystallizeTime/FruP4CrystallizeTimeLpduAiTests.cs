using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4CrystallizeTime;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// LPDU lines everyone up south of the middle in priority order before the debuffs, sends the reds
// off the moment they are out, spreads for Spirit Taker from the rewind corner and takes Akh Morn 4-4.
public class FruP4CrystallizeTimeLpduAiTests
{
    private const float InTheConga = 11.7f;
    private const float RedsOut = 15.4f;
    private const float SpreadHeld = 48.4f;
    private const float AkhMornHeld = 68.8f;

    private static readonly PartyRole[] WestToEast = [ShieldHealer, RegenHealer, OffTank, MainTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] GroupOne = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];

    private static readonly int Lpdu = new FruP4CrystallizeTimeScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai.Name == FruP4CrystallizeTimeAi.Lpdu.Name)
        .index;

    [Test]
    public void ThePartyLinesUpInPriorityOrderAndOnlyTheRedsLeaveBeforeTheTethers()
    {
        var (at, debuffs) = Run(CrystallizeCorner.SW);
        var conga = at[InTheConga];
        var after = at[RedsOut];
        Assert.Multiple(() =>
        {
            Assert.That(PerRole.All.OrderBy(r => conga[r].X), Is.EqualTo(WestToEast));
            foreach (var role in PerRole.All) Assert.That(conga[role].Z, Is.EqualTo(6.6f).Within(0.3f), $"{role}");
            foreach (var role in PerRole.All.Where(r => !FruP4CrystallizeTimeState.IsRed(debuffs[r])))
                Assert.That(Vector3.Distance(after[role], conga[role]), Is.LessThan(0.5f), $"{role} waits in the line");
            foreach (var pair in PerRole.All.Where(r => FruP4CrystallizeTimeState.IsRed(debuffs[r])).GroupBy(r => debuffs[r]))
            {
                var byPriority = pair.OrderBy(r => Array.IndexOf(WestToEast, r)).ToList();
                Assert.That(after[byPriority[0]].X, Is.LessThan(-11f), $"{byPriority[0]} takes west");
                Assert.That(after[byPriority[1]].X, Is.GreaterThan(11f), $"{byPriority[1]} takes east");
            }
        });
    }

    [Test]
    public void TanksTakeTheWallAndDpsRunInwardForSpiritTaker([Values] CrystallizeCorner corner)
    {
        var spread = Run(corner).At[SpreadHeld];
        Assert.Multiple(() =>
        {
            foreach (var tank in new[] { MainTank, OffTank }) Assert.That(spread[tank].Length(), Is.GreaterThan(16f), $"{tank}");
            foreach (var dps in PerRole.All.Where(r => r.IsDps())) Assert.That(spread[dps].Length(), Is.LessThan(9f), $"{dps}");
            foreach (var a in PerRole.All)
                foreach (var b in PerRole.All.Where(b => b > a))
                    Assert.That(Vector3.Distance(spread[a], spread[b]), Is.GreaterThan(5.5f), $"{a} and {b}");
        });
    }

    [Test]
    public void AkhMornIsSharedByLightParty()
    {
        var akhMorn = Run(CrystallizeCorner.NE).At[AkhMornHeld];
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(akhMorn[role].X, Is.EqualTo(GroupOne.Contains(role) ? -5f : 5f).Within(0.5f), $"{role}");
        });
    }

    private static (Dictionary<float, Dictionary<PartyRole, Vector3>> At, Dictionary<PartyRole, CrystallizeDebuff> Debuffs) Run(CrystallizeCorner corner)
    {
        var at = new Dictionary<float, Dictionary<PartyRole, Vector3>>();
        CrystallizeDebuff[] dealt =
        [
            CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueIce, CrystallizeDebuff.RedAero, CrystallizeDebuff.BlueWater,
            CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueEruption, CrystallizeDebuff.RedIce, CrystallizeDebuff.BlueDarkness,
        ];
        var debuffs = PerRole.All.ToDictionary(r => r, r => dealt[(int)r]);
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (FruP4CrystallizeTimeStateOverrides)o;
                overrides.Corner = corner;
                overrides.Debuffs = debuffs;
            },
            Probe = p =>
            {
                foreach (var time in new[] { InTheConga, RedsOut, SpreadHeld, AkhMornHeld })
                    if (p.Crossed(time))
                        at[time] = PerRole.All.ToDictionary(r => r, r => p.Member(r)!.Position);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Lpdu, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return (at, debuffs);
    }
}
