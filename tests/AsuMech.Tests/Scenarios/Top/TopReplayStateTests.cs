using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Top.P1Pantokrator;
using AsuMech.Scenarios.Top.P1ProgramLoop;
using AsuMech.Scenarios.Top.P2LimitlessSynergy;
using AsuMech.Scenarios.Top.P3HelloWorld;
using AsuMech.Scenarios.Top.P3Intermission;
using AsuMech.Scenarios.Top.P3Monitors;
using AsuMech.Scenarios.Top.P4BlueScreen;
using AsuMech.Scenarios.Top.P6AlphaOmega;

namespace AsuMech.Tests;

// A bot peer rebuilds the host's roll from its replay message; one no roll could have dealt is
// refused rather than played.
public class TopReplayStateTests
{
    private static readonly PartyRole[] Roles = Enum.GetValues<PartyRole>();
    private static readonly PartyRole[] SeatTwice = [.. Roles[..7], Roles[0]];
    private static readonly PartyRole[] NoSuchSeat = [.. Roles[..7], (PartyRole)8];
    private static readonly SimParty Party = SimParty.Empty;

    [Test]
    public void ARollTheHostCouldHaveDealtIsRebuilt()
    {
        Assert.Multiple(() =>
        {
            Assert.That(TopP1ProgramLoopState.FromNetworkReplay(Party, Roles, [0, 1, 2, 3, 0, 2, 1, 3], [1, -1, 1, -1], Roles[..2])?.NumberOf(Roles[2]), Is.EqualTo(2));
            var pantokrator = TopP1PantokratorState.FromNetworkReplay(Party, Roles, 5, false);
            Assert.That(pantokrator?.NumberOf(Roles[7]), Is.EqualTo(4));
            Assert.That(pantokrator?.FlameThrowerBearing(1), Is.EqualTo(120f));
            var limitless = TopP2LimitlessSynergyState.FromNetworkReplay(BladeCorner.SW, 12, 5);
            Assert.That(limitless?.Blades, Is.EqualTo(BladeCorner.SW));
            Assert.That(limitless?.ShieldClock, Is.EqualTo(5));
            Assert.That(TopP3IntermissionState.FromNetworkReplay(Roles, false, 7)?.SetSpots(0), Is.EqualTo(new[] { 1, 3, 5 }));
            var helloWorld = TopP3HelloWorldState.FromNetworkReplay(Party, Roles, true, [true, false, true, false], [0, 1, 2, 3], 7);
            Assert.That(helloWorld?.DefamationColor, Is.EqualTo(RotColor.Red));
            Assert.That(helloWorld?.BotSeed, Is.EqualTo(7));
            Assert.That(TopP3MonitorsState.FromNetworkReplay(true, Roles[..3], [true, false, true], 7)?.MonitorSides[1], Is.EqualTo(CleaveSide.Right));
            Assert.That(TopP4BlueScreenState.FromNetworkReplay(Roles[..6])?.StackTargets[2], Is.EqualTo(Roles[4..6]));
            Assert.That(AlphaOmega()?.WaveCannonInvulns, Is.EqualTo(new[] { PartyRole.OffTank, PartyRole.MainTank }));
        });
    }

    [Test]
    public void ARollNoDealCouldGiveIsRefused()
    {
        Assert.Multiple(() =>
        {
            foreach (var bad in new[] { null, SeatTwice, NoSuchSeat, Roles[..7] })
            {
                Assert.That(TopP1ProgramLoopState.FromNetworkReplay(Party, bad, [0, 1, 2, 3, 0, 2, 1, 3], [1, -1, 1, -1], Roles[..2]), Is.Null);
                Assert.That(TopP1PantokratorState.FromNetworkReplay(Party, bad, 0, true), Is.Null);
                Assert.That(TopP3IntermissionState.FromNetworkReplay(bad, true, 0), Is.Null);
                Assert.That(TopP3HelloWorldState.FromNetworkReplay(Party, bad, true, new bool[4], new int[4], 0), Is.Null);
                Assert.That(TopP3MonitorsState.FromNetworkReplay(true, bad, new bool[3], 0), Is.Null);
                Assert.That(TopP4BlueScreenState.FromNetworkReplay(bad), Is.Null);
            }
            Assert.That(TopP1ProgramLoopState.FromNetworkReplay(Party, Roles, [0, 0, 2, 3, 0, 2, 1, 3], [1, -1, 1, -1], Roles[..2]), Is.Null, "two towers on one cardinal");
            Assert.That(TopP1ProgramLoopState.FromNetworkReplay(Party, Roles, [0, 1, 2, 3, 0, 2, 1, 3], [1, -1, 1, -1], [Roles[0], Roles[0]]), Is.Null, "one seat holding both tethers");
            Assert.That(TopP1PantokratorState.FromNetworkReplay(Party, Roles, 6, true), Is.Null, "a seventh Flame Thrower axis");
            Assert.That(TopP1PantokratorState.FromNetworkReplay(Party, Roles, -1, true), Is.Null);
            Assert.That(TopP2LimitlessSynergyState.FromNetworkReplay((BladeCorner)4, 12, 5), Is.Null, "a fifth corner");
            Assert.That(TopP2LimitlessSynergyState.FromNetworkReplay(BladeCorner.NE, 0, 5), Is.Null, "no such clock");
            Assert.That(TopP2LimitlessSynergyState.FromNetworkReplay(BladeCorner.NE, 12, 6), Is.Null, "a shield clone opposite the arrow clone");
            Assert.That(TopP3HelloWorldState.FromNetworkReplay(Party, Roles, true, new bool[4], [0, 1, 2, 4], 0), Is.Null, "a fifth tower");
            Assert.That(TopP3HelloWorldState.FromNetworkReplay(Party, Roles, true, null, new int[4], 0), Is.Null);
            Assert.That(TopP4BlueScreenState.FromNetworkReplay([Roles[0], Roles[0], .. Roles[1..5]]), Is.Null, "one seat with both stacks");
            Assert.That(AlphaOmega(starts: [0, 8]), Is.Null, "a ninth octant");
            Assert.That(AlphaOmega(turns: [0, 1]), Is.Null, "a sweep that doesn't turn");
            Assert.That(AlphaOmega(flares: [Roles[0], Roles[0], Roles[1]]), Is.Null, "one seat with two flares");
            Assert.That(AlphaOmega(stack: Roles[0]), Is.Null, "the stack on a flare");
            Assert.That(AlphaOmega(leftTank: PartyRole.MeleeDpsA), Is.Null, "a melee on a tank's dive side");
            Assert.That(AlphaOmega(practice: (P6Practice)99), Is.Null, "no such practice");
        });
    }

    private static TopP6AlphaOmegaState? AlphaOmega(int[]? starts = null, int[]? turns = null, PartyRole[]? flares = null, PartyRole? stack = null,
        PartyRole leftTank = PartyRole.MainTank, P6Practice practice = P6Practice.WholePhase)
        => TopP6AlphaOmegaState.FromNetworkReplay([true, false], starts ?? [0, 7], turns ?? [1, -1], Roles[..2], flares ?? Roles[..3], stack ?? Roles[3],
            leftTank, PartyRole.RegenHealer, PartyRole.OffTank, practice, 7);
}
