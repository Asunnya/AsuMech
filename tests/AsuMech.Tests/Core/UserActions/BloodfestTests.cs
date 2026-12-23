using System.Runtime.InteropServices;
using AsuMech.Core.Native.Implementations.Pointers;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.SimObjects;
using AsuMech.Core.UserActions;
using AsuMech.Scenarios.Tea.P3AlexanderPrime;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AsuMech.Core.Game.Party.PartyRole;

namespace AsuMech.Tests;

public unsafe class BloodfestTests
{
    private const uint Bloodfest = 16164, BurstStrike = 16162, GnashingFang = 16146, DoubleDown = 25760;
    private const uint CartridgeCost = 55;
    private const ushort BloodfestStatus = 5051, ReadyToReign = 3840;

    private JobGaugeManager* manager;
    private nint liveManager;
    private PacketDispatcherPointers.HandleActorGaugePacketDelegate? livePacket;

    [SetUp]
    public void StandInForTheClientsGauge()
    {
        manager = (JobGaugeManager*)NativeMemory.AllocZeroed((nuint)sizeof(JobGaugeManager));
        manager->ClassJobId = (byte)JobId.Gunbreaker;
        manager->CurrentGauge = (FFXIVClientStructs.FFXIV.Client.Game.Gauge.JobGauge*)&manager->Gunbreaker;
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
    }

    private static void Deliver(PacketDispatcherPointers.HandleActorGaugePacketDelegate? handler)
        => typeof(PacketDispatcherPointers).GetProperty(nameof(PacketDispatcherPointers.HandleActorGaugePacket))!.SetValue(null, handler);

    private int Cartridges
    {
        get => manager->Gunbreaker.Ammo;
        set => manager->Gunbreaker.Ammo = (byte)value;
    }

    [Test]
    public void WithoutBloodfestTheGaugeStopsAtThree() => InARun(player =>
    {
        for (var finisher = 0; finisher < 5; finisher++) JobActions.GnbCartridge.Add(manager, 1);
        Assert.That(Cartridges, Is.EqualTo(3));
    });

    [TestCase(0, 3)]
    [TestCase(2, 5)]
    [TestCase(3, 6)]
    public void BloodfestAddsThreeOnTopOfThoseHeld(int held, int expected) => InARun(player =>
    {
        Cartridges = held;
        Press(player, Bloodfest);
        Assert.Multiple(() =>
        {
            Assert.That(Cartridges, Is.EqualTo(expected));
            Assert.That(player.FindStatus(BloodfestStatus)?.RemainingTime, Is.EqualTo(30f));
            Assert.That(player.HasStatus(ReadyToReign), Is.True);
        });
    });

    [Test]
    public void ComboFinishersFillToSixUnderBloodfestAndNoFurther() => InARun(player =>
    {
        Cartridges = 2;
        Press(player, Bloodfest);
        for (var finisher = 0; finisher < 3; finisher++) JobActions.GnbCartridge.Add(manager, 1);
        Assert.That(Cartridges, Is.EqualTo(6));
    });

    [TestCase(BurstStrike, 5)]
    [TestCase(GnashingFang, 5)]
    [TestCase(DoubleDown, 4)]
    public void SpendersTakeTheirCostFromTheRaisedGauge(uint action, int left) => InARun(player =>
    {
        Cartridges = 3;
        Press(player, Bloodfest);
        JobActions.Spend(JobId.Gunbreaker, CartridgeCost, action == DoubleDown ? 2 : 1);
        Press(player, action);
        Assert.That(Cartridges, Is.EqualTo(left));
    });

    [TestCase(6, 3)]
    [TestCase(4, 3)]
    [TestCase(2, 2)]
    public void CartridgesAboveThreeAreLostWhenBloodfestEnds(int held, int left) => InARun(player =>
    {
        Press(player, Bloodfest);
        Cartridges = held;
        JobActions.GnbCartridge.TrimToCap(manager);
        Assert.That(Cartridges, Is.EqualTo(held), "nothing is lost while it lasts");
        player.RemoveStatus(BloodfestStatus);
        JobActions.GnbCartridge.TrimToCap(manager);
        Assert.That(Cartridges, Is.EqualTo(left));
    });

    private static void Press(SimPlayer player, uint action)
        => JobActions.ApplyEffects(player, action, (ulong)player.GameObjectId, new Random(1));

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
