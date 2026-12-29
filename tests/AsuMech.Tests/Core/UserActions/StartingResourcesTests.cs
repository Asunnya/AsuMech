using System.Reflection;
using System.Runtime.InteropServices;
using AsuMech.Core.Native.Implementations.Pointers;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public unsafe class StartingResourcesTests
{
    private JobGaugeManager* manager;
    private nint liveManager;
    private object? livePlayerState;
    private PacketDispatcherPointers.HandleActorGaugePacketDelegate? livePacket;

    [SetUp]
    public void StandInForTheClientsGauge()
    {
        livePlayerState = PlayerStateProperty.GetValue(null);
        DalamudServices.Install(nameof(Plugin.PlayerState), DispatchProxy.Create<IPlayerState, SageState>());
        manager = (JobGaugeManager*)NativeMemory.AllocZeroed((nuint)sizeof(JobGaugeManager));
        manager->ClassJobId = (byte)JobId.Sage;
        manager->CurrentGauge = (FFXIVClientStructs.FFXIV.Client.Game.Gauge.JobGauge*)&manager->Sage;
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

    [Test]
    public void ASageStartsWithThreeAddersgallAndThreeAddersting() => InARun(player =>
    {
        JobActions.ApplyStartingResources(player, new Random(1));
        Assert.That((manager->Sage.Addersgall, manager->Sage.Addersting), Is.EqualTo(((byte)3, (byte)3)));
    });

    private static PropertyInfo PlayerStateProperty
        => typeof(Plugin).GetProperty(nameof(Plugin.PlayerState), BindingFlags.NonPublic | BindingFlags.Static)!;

    public class SageState : DalamudServices.NullService
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method?.Name == "get_ClassJob" ? new RowRef<ClassJob>(null, (uint)JobId.Sage) : base.Invoke(method, args);
    }

    private static void Deliver(PacketDispatcherPointers.HandleActorGaugePacketDelegate? handler)
        => typeof(PacketDispatcherPointers).GetProperty(nameof(PacketDispatcherPointers.HandleActorGaugePacket))!.SetValue(null, handler);

    private static void InARun(Action<SimPlayer> check)
    {
        var ran = false;
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 2f,
            Probe = p =>
            {
                if (!p.Crossed(1f)) return;
                ran = true;
                ((FakePlayerActionState)Natives.PlayerActionState).HasJobGauge = true;
                check(p.World.Party.Player!);
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(ran, Is.True);
    }
}
