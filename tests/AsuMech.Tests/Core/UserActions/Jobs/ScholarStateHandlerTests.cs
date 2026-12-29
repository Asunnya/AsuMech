using System.Reflection;
using System.Runtime.InteropServices;
using AsuMech.Core.Native.Implementations.Pointers;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Core.UserActions.Jobs;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public unsafe class ScholarStateHandlerTests
{
    private const uint WhisperingDawn = 16537, FeyIllumination = 16538, SummonSeraph = 16545, Consolation = 16546;
    private const uint Dissipation = 3587, Lustrate = 189, Aetherpact = 7437, DissolveUnion = 7869;
    private const ushort WhisperingDawnStatus = 315, FeyIlluminationStatus = 317, AngelsWhisper = 1874, SeraphicIllumination = 1875;
    private const ushort SeraphicVeil = 1917, FeyUnion = 1223;

    private JobGaugeManager* manager;
    private nint liveManager;
    private object? livePlayerState;
    private PacketDispatcherPointers.HandleActorGaugePacketDelegate? livePacket;

    [SetUp]
    public void StandInForTheClientsGauge()
    {
        livePlayerState = PlayerStateProperty.GetValue(null);
        DalamudServices.Install(nameof(Plugin.PlayerState), DispatchProxy.Create<IPlayerState, ScholarState>());
        manager = (JobGaugeManager*)NativeMemory.AllocZeroed((nuint)sizeof(JobGaugeManager));
        manager->ClassJobId = (byte)JobId.Scholar;
        manager->CurrentGauge = (FFXIVClientStructs.FFXIV.Client.Game.Gauge.JobGauge*)&manager->Scholar;
        liveManager = JobGaugeManager.Addresses.Instance.Value;
        JobGaugeManager.Addresses.Instance.Value = (nint)manager;
        livePacket = PacketDispatcherPointers.HandleActorGaugePacket;
        Deliver((live, packet) => new ReadOnlySpan<byte>(packet->Values, ActorGaugePacket.ValuesLength)
            .CopyTo(new Span<byte>((byte*)live + ActorGaugePacket.ManagerValuesOffset, ActorGaugePacket.ValuesLength)));
    }

    [TearDown]
    public void RestoreTheClientsGauge()
    {
        JobGaugeManager.Addresses.Instance.Value = liveManager;
        Deliver(livePacket);
        NativeMemory.Free(manager);
        DalamudServices.Install(nameof(Plugin.PlayerState), livePlayerState);
    }

    private static PropertyInfo PlayerStateProperty
        => typeof(Plugin).GetProperty(nameof(Plugin.PlayerState), BindingFlags.NonPublic | BindingFlags.Static)!;

    public class ScholarState : DalamudServices.NullService
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method?.Name == "get_ClassJob" ? new RowRef<ClassJob>(null, (uint)JobId.Scholar) : base.Invoke(method, args);
    }

    private static void Deliver(PacketDispatcherPointers.HandleActorGaugePacketDelegate? handler)
        => typeof(PacketDispatcherPointers).GetProperty(nameof(PacketDispatcherPointers.HandleActorGaugePacket))!.SetValue(null, handler);

    [TestCase(WhisperingDawn, WhisperingDawnStatus)]
    [TestCase(FeyIllumination, FeyIlluminationStatus)]
    public void TheFairyCarriesHerOrderOutAMomentLater(uint order, ushort status) => InARun(
        (handler, player) => Press(handler, player, order),
        (0.5f, (_, player) => Assert.That(player.HasStatus(status), Is.False)),
        (2f, (_, player) => Assert.That(player.HasStatus(status), Is.True)));

    [TestCase(WhisperingDawn, AngelsWhisper)]
    [TestCase(FeyIllumination, SeraphicIllumination)]
    [TestCase(Consolation, SeraphicVeil)]
    public void SeraphCarriesOutTheOrdersInTheFairysPlace(uint order, ushort status) => InARun(
        (handler, player) =>
        {
            Press(handler, player, SummonSeraph);
            Press(handler, player, order);
        },
        (2f, (_, player) => Assert.That(player.HasStatus(status), Is.True)));

    [Test]
    public void SummonSeraphIsConsolationUntilSheLeaves() => InARun(
        (handler, player) =>
        {
            Assert.That(handler.AdjustActionId(SummonSeraph), Is.Null);
            Press(handler, player, SummonSeraph);
            Assert.That(handler.AdjustActionId(SummonSeraph), Is.EqualTo(Consolation));
            Assert.That(manager->Scholar.SeraphTimer, Is.EqualTo(22000));
            handler.OnTick(21.9f);
            Assert.That(handler.AdjustActionId(SummonSeraph), Is.EqualTo(Consolation));
            handler.OnTick(0.2f);
            Assert.That(handler.AdjustActionId(SummonSeraph), Is.Null);
            Assert.That(manager->Scholar.SeraphTimer, Is.Zero);
        });

    [Test]
    public void AetherflowSpendersFillTheFaerieGaugeOnlyWhileTheFairyIsOut() => InARun((handler, player) =>
    {
        Press(handler, player, Lustrate);
        Assert.That(manager->Scholar.FairyGauge, Is.EqualTo(10));
        Press(handler, player, Dissipation);
        Press(handler, player, Lustrate);
        Assert.That(manager->Scholar.FairyGauge, Is.EqualTo(10));
    });

    [Test]
    public void FeyUnionDrainsTheGaugeAndEndsWithIt() => InARun((handler, player) =>
    {
        manager->Scholar.FairyGauge = 20;
        Press(handler, player, Aetherpact);
        Assert.That(player.HasStatus(FeyUnion), Is.True);
        Assert.That(handler.AdjustActionId(Aetherpact), Is.EqualTo(DissolveUnion));
        handler.OnTick(0.1f);
        handler.OnTick(3f);
        Assert.That(manager->Scholar.FairyGauge, Is.Zero);
        Assert.That(player.HasStatus(FeyUnion), Is.True);
        handler.OnTick(3f);
        Assert.That(player.HasStatus(FeyUnion), Is.False);
        Assert.That(handler.AdjustActionId(Aetherpact), Is.Null);
    });

    [Test]
    public void AnotherOrderEndsFeyUnion() => InARun((handler, player) =>
    {
        manager->Scholar.FairyGauge = 50;
        Press(handler, player, Aetherpact);
        Press(handler, player, WhisperingDawn);
        Assert.That(player.HasStatus(FeyUnion), Is.False);
    });

    private static void Press(ScholarStateHandler handler, SimPlayer player, uint action)
    {
        JobActions.ApplyEffects(player, action, (ulong)player.GameObjectId, new Random(1));
        handler.OnAction(ActionType.Action, action, (ulong)player.GameObjectId);
    }

    private static void InARun(Action<ScholarStateHandler, SimPlayer> press, params (float After, Action<ScholarStateHandler, SimPlayer> Check)[] later)
    {
        const float PressAt = 1f;
        var handler = new ScholarStateHandler();
        handler.OnScenarioStart();
        var ran = 0;
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = ShieldHealer,
            StopAt = 4f,
            Probe = p =>
            {
                if (p.Crossed(PressAt))
                {
                    ran++;
                    ((FakePlayerActionState)Natives.PlayerActionState).HasJobGauge = true;
                    press(handler, p.World.Party.Player!);
                }
                foreach (var (after, check) in later)
                    if (p.Crossed(PressAt + after))
                    {
                        ran++;
                        check(handler, p.World.Party.Player!);
                    }
            },
        });
        handler.OnScenarioStart();
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(ran, Is.EqualTo(1 + later.Length));
    }
}
