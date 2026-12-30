using System.Reflection;
using System.Runtime.InteropServices;
using AsuMech.Core.Native.Implementations.Pointers;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

// The client's side of the player's job: which one, its level, and a gauge that takes the packets
// written to it. Puts the real services back when disposed.
internal sealed unsafe class FakeJob : IDisposable
{
    private readonly nint liveManager = JobGaugeManager.Addresses.Instance.Value;
    private readonly object? livePlayerState = Service(nameof(Plugin.PlayerState)).GetValue(null);
    private readonly object? liveObjectTable = Service(nameof(Plugin.ObjectTable)).GetValue(null);
    private readonly PacketDispatcherPointers.HandleActorGaugePacketDelegate? livePacket = PacketDispatcherPointers.HandleActorGaugePacket;

    public JobGaugeManager* Gauge { get; }

    public FakeJob(JobId job, byte level = 100)
    {
        Gauge = (JobGaugeManager*)NativeMemory.AllocZeroed((nuint)sizeof(JobGaugeManager));
        Gauge->ClassJobId = (byte)job;
        Gauge->CurrentGauge = (FFXIVClientStructs.FFXIV.Client.Game.Gauge.JobGauge*)&Gauge->Samurai;
        JobGaugeManager.Addresses.Instance.Value = (nint)Gauge;
        Deliver((live, packet) => new ReadOnlySpan<byte>(packet->Values, ActorGaugePacket.ValuesLength)
            .CopyTo(new Span<byte>((byte*)live + ActorGaugePacket.ManagerValuesOffset, ActorGaugePacket.ValuesLength)));

        var character = Answering<IPlayerCharacter>("get_Level", level);
        DalamudServices.Install(nameof(Plugin.PlayerState), Answering<IPlayerState>("get_ClassJob", new RowRef<ClassJob>(null, (uint)job)));
        DalamudServices.Install(nameof(Plugin.ObjectTable), Answering<IObjectTable>("get_LocalPlayer", character));
    }

    public void Dispose()
    {
        JobGaugeManager.Addresses.Instance.Value = liveManager;
        Deliver(livePacket);
        NativeMemory.Free(Gauge);
        DalamudServices.Install(nameof(Plugin.PlayerState), livePlayerState);
        DalamudServices.Install(nameof(Plugin.ObjectTable), liveObjectTable);
    }

    // What a press does, in the order UserActions runs its handlers.
    public static void Press(IUserActionHandler handler, SimPlayer player, uint action)
    {
        JobActions.ClearStatuses(player, action);
        JobActions.ApplyEffects(player, action, (ulong)player.GameObjectId, new Random(1));
        handler.OnAction(ActionType.Action, action, (ulong)player.GameObjectId);
    }

    public static void InARun(Action<SimPlayer> check)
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

    private static PropertyInfo Service(string name) => typeof(Plugin).GetProperty(name, BindingFlags.NonPublic | BindingFlags.Static)!;

    private static void Deliver(PacketDispatcherPointers.HandleActorGaugePacketDelegate? handler)
        => typeof(PacketDispatcherPointers).GetProperty(nameof(PacketDispatcherPointers.HandleActorGaugePacket))!.SetValue(null, handler);

    private static T Answering<T>(string getter, object answer) where T : class
    {
        var service = DispatchProxy.Create<T, OneAnswer>();
        ((OneAnswer)(object)service).Getter = getter;
        ((OneAnswer)(object)service).Answer = answer;
        return service;
    }

    public class OneAnswer : DalamudServices.NullService
    {
        public string? Getter;
        public object? Answer;
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method?.Name == Getter ? Answer : base.Invoke(method, args);
    }
}
