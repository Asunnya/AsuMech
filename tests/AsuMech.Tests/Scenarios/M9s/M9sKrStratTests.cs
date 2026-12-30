using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios;
using AsuMech.Scenarios.M9s;
using AsuMech.Scenarios.M9s.Final;
using AsuMech.Scenarios.M9s.Flails;
using AsuMech.Scenarios.M9s.VampStomp;
using AsuMech.Scenarios.M9s.VampStomp2;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Scenarios.M9s.M9sConstants;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

public class M9sKrStratTests
{
    private const float JustBeforeTheStomp = 30.2f;
    private const float FinalJustBeforeTheStomp = 11.6f;

    private static readonly PartyRole[] Corners = [RegenHealer, ShieldHealer, PhysRangedDps, CasterDps];

    private static IEnumerable<IScenario> Parts()
        => ScenarioCatalog.Create().Scenarios.Where(s => s.GetType().Namespace!.Contains(".M9s"));

    // Saved picks are indexes, so a new strat may only come after the others.
    [Test]
    public void EveryPartListsItLastAndKeepsTheOthersSelectable()
    {
        Assert.That(Parts().Count(), Is.EqualTo(8));
        foreach (var part in Parts())
        {
            Assert.That(UmadKr.Index(part), Is.EqualTo(part.AiStrats.Count - 1), part.GetType().Name);
            Assert.That(part.AiStrats.Select(s => s.Group), Is.EqualTo(new[] { "NA", "KR" }), part.GetType().Name);
        }
    }

    [Test]
    public void ItsMarkersSitOnTheSeamsOfTheEightCones()
    {
        var presets = new M9sZone().WaymarkPresets;
        Assert.That(presets.Select(p => p.Name), Is.EqualTo(new[] { "NAUR", "KR" }));
        foreach (var mark in presets[^1].Markers)
        {
            var bearing = MathF.Atan2(mark.Offset.X, -mark.Offset.Z) * 180f / MathF.PI;
            Assert.That(MathF.Abs(MathF.IEEERemainder(bearing - 22.5f, 45f)), Is.LessThan(2f), mark.Slot.ToString());
        }
    }

    [Test]
    public void EverySeatSurvivesAnyBats([Range(1, 24)] int seed)
    {
        Clears<M9sVampStompScenario>();
        Clears<M9sVampStomp2Scenario>();
        Clears<M9sFinalScenario>();

        void Clears<T>() where T : IScenario, new()
        {
            var run = ScenarioRun.Execute(typeof(T), UmadKr.Index<T>(), seed, new ScenarioRunOptions { WriteArtifactsOnFailure = false });
            Assert.That(run.Passed, run.ToString());
        }
    }

    [Test]
    public void TanksTakeOppositeEndsOfTheInnerBatsAndTheMeleeKeepClearOfThem([Range(1, 12)] int seed)
    {
        var at = UmadKr.At<M9sVampStompScenario>(seed, JustBeforeTheStomp);
        var first = Bearing(at[MainTank]);
        Assert.Multiple(() =>
        {
            Assert.That(new[] { 270f, 315f, 0f, 45f }.Min(b => Apart(first, b)), Is.LessThan(3f), $"MT at {at[MainTank]}");
            Assert.That(Apart(first, Bearing(at[OffTank])), Is.GreaterThan(175f));
            foreach (var tank in new[] { MainTank, OffTank })
            foreach (var melee in new[] { MeleeDpsA, MeleeDpsB })
                Assert.That(Vector2.Distance(at[tank], at[melee]), Is.GreaterThan(8f), $"{tank} {melee}");
        });
    }

    [Test]
    public void TanksExplodeFirstThenTheMeleeThenTheCorners([Range(1, 8)] int seed)
    {
        var poppedAt = new Dictionary<PartyRole, float>();
        var run = ScenarioRun.Execute(typeof(M9sVampStompScenario), UmadKr.Index<M9sVampStompScenario>(), seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Time < 31f) return;
                foreach (var role in PerRole.All)
                    if (!p.Member(role)!.HasStatus(StatusId.CurseOfTheBombpyre)) poppedAt.TryAdd(role, p.Time);
            },
        });
        Assert.That(run.Passed, run.ToString());
        Assert.That(new[] { MainTank, OffTank }.Max(r => poppedAt[r]), Is.LessThan(new[] { MeleeDpsA, MeleeDpsB }.Min(r => poppedAt[r])));
        Assert.That(new[] { MeleeDpsA, MeleeDpsB }.Max(r => poppedAt[r]), Is.LessThan(Corners.Min(r => poppedAt[r])));
    }

    [Test]
    public void TheCornersStayInsideTheRoundArena([Range(1, 6)] int seed)
    {
        var second = UmadKr.At<M9sVampStomp2Scenario>(seed, JustBeforeTheStomp);
        var last = UmadKr.At<M9sFinalScenario>(seed, FinalJustBeforeTheStomp);
        foreach (var role in Corners)
        {
            Assert.That(second[role].Length(), Is.InRange(17.5f, 19f), role.ToString());
            Assert.That(last[role].Length(), Is.InRange(17.5f, 19f), role.ToString());
        }
    }

    [Test]
    public void TheBigHardcoreIsTakenFarNorthWithThePartyBehindTheBoss()
    {
        var at = UmadKr.At<M9sFinalScenario>(3, 37.5f);
        Assert.That(at[MainTank], Is.EqualTo(new Vector2(-12.5f, -13.8f)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 1f));
        Assert.That(at[OffTank], Is.EqualTo(new Vector2(12.5f, -13.8f)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 1f));
        foreach (var role in AllBut(MainTank, OffTank)) Assert.That(Vector2.Distance(at[role], new Vector2(0f, 5f)), Is.LessThan(1.5f), role.ToString());
    }

    [Test]
    public void EachMeleeHitsTheFlailOfTheirHalf([Range(1, 10)] int seed)
    {
        var near = new Dictionary<(PartyRole Role, int Round), int>();
        var frames = new int[3];
        var run = ScenarioRun.Execute(typeof(M9sFlailsScenario), UmadKr.Index<M9sFlailsScenario>(), seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (M9sFlailsState.RoundWithLiveFlails(p.Time) is not { } round) return;
                var flails = p.World.Children.OfType<SimEnemy>().Where(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.FatalFlail).OrderBy(e => e.Position.Z).ToList();
                if (flails.Count != 2) return;
                frames[round]++;
                foreach (var (role, flail) in new[] { (MeleeDpsA, flails[0]), (MeleeDpsB, flails[1]) })
                    if (M9sFlailsState.FlatDistance(p.Member(role)!.Position, flail.Position) < 5f)
                        near[(role, round)] = near.GetValueOrDefault((role, round)) + 1;
            },
        });
        Assert.That(run.Passed, run.ToString());
        for (var round = 0; round < 3; round++)
        foreach (var role in new[] { MeleeDpsA, MeleeDpsB })
            Assert.That(near.GetValueOrDefault((role, round)), Is.GreaterThan(frames[round] / 3), $"{role} round {round + 1}, of {frames[round]} frames");
    }

    [Test]
    public void AMeleeOnTheTanksEndOfTheInnerBatsDiesToTheSecondExplosion()
        => Negative<M9sVampStompScenario>(MeleeDpsA, UmadKr.Index<M9sVampStompScenario>())
            .Seed(3)
            .At(31.5f, p => p.Member(MeleeDpsA)!.SetPosition(p.Member(MainTank)!.Position + new Vector3(0.5f, 0f, 0.5f)))
            .FreezeAt(31.4f)
            .ShouldKillSomeone(ActionId.BlastBeatSpread);

    private static float Bearing(Vector2 at) => MathF.Atan2(at.X, -at.Y) * 180f / MathF.PI;

    private static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, 360f));
}
