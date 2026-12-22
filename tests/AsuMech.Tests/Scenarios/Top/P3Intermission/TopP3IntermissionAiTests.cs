using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Top.P3Intermission;
using static AsuMech.Core.Game.Party.PartyRole;
using static AsuMech.Tests.NegativeRun;

namespace AsuMech.Tests;

// NA conga, west to east: RH C M1 MT OT M2 R SH, 10.8 south of the centre.
public class TopP3IntermissionAiTests
{
    private const int NaAutomarkers = 0;
    private const int NaNoMarkers = 1;
    private const float CongaRow = 10.8f;

    private static readonly PartyRole[] Spreads = [RegenHealer, MainTank, MeleeDpsB, ShieldHealer];
    private static readonly PartyRole[] Stacks = [CasterDps, PhysRangedDps];
    private static readonly PartyRole[] Unmarked = [MeleeDpsA, OffTank];

    private static NegativeRun<TopP3IntermissionScenario> Intermission(int strat)
        => Negative<TopP3IntermissionScenario>(OffTank, strat)
            .Seed(1)
            .Overrides<TopP3IntermissionStateOverrides>(o =>
            {
                foreach (var role in Spreads) o.Debuff[role] = SniperDebuff.Spread;
                foreach (var role in Stacks) o.Debuff[role] = SniperDebuff.Stack;
                foreach (var role in Unmarked) o.Debuff[role] = SniperDebuff.None;
            });

    private static float SouthOf(ScenarioProbe p, PartyRole role) => p.Member(role)!.Position.Z;

    [TestCase(10.8f)]
    [TestCase(11.3f)]
    public void WithoutMarkersSpreadsStepForwardStacksBackAndUnmarkedStay(float at)
        => Intermission(NaNoMarkers)
            .At(at, p =>
            {
                foreach (var role in Spreads) Assert.That(SouthOf(p, role), Is.EqualTo(CongaRow - 1.5f).Within(0.3f), $"{role} at {at}");
                foreach (var role in Stacks) Assert.That(SouthOf(p, role), Is.EqualTo(CongaRow + 1.5f).Within(0.3f), $"{role} at {at}");
                foreach (var role in Unmarked) Assert.That(SouthOf(p, role), Is.EqualTo(CongaRow).Within(0.3f), $"{role} at {at}");
            })
            .Play();

    [Test]
    public void WithAutomarkersNobodyStepsOutOfTheConga()
        => Intermission(NaAutomarkers)
            .At(10.8f, p =>
            {
                foreach (var role in PerRole.All) Assert.That(SouthOf(p, role), Is.EqualTo(CongaRow).Within(0.3f), $"{role}");
            })
            .Play();

    [Test]
    public void WithoutMarkersEveryoneReachesTheWallBeforeTheFirstRepeaterDonut()
        => Intermission(NaNoMarkers)
            .At(17f, p =>
            {
                foreach (var role in PerRole.All)
                {
                    var at = p.Member(role)!.Position;
                    Assert.That(new Vector2(at.X, at.Z).Length(), Is.GreaterThan(17f), $"{role}");
                }
            })
            .Play();
}
