using AsuMech.Core.UserActions;
using AsuMech.Core.UserActions.Jobs;

namespace AsuMech.Tests;

public unsafe class DarkKnightStateHandlerTests
{
    private const uint EdgeOfShadow = 16470, FloodOfShadow = 16469, Delirium = 7390, HardSlash = 3617;
    private const uint ScarletDelirium = 36928, Comeuppance = 36929, Torcleaver = 36930;
    private const ushort BloodWeapon = 742;

    private readonly DarkKnightStateHandler handler = new();

    [Test]
    public void EdgeAndFloodAddHalfAMinuteOfDarksideUpToAMinute()
    {
        using var job = new FakeJob(JobId.DarkKnight);
        var gauge = &job.Gauge->DarkKnight;
        FakeJob.InARun(player =>
        {
            FakeJob.Press(handler, player, EdgeOfShadow);
            Assert.That(gauge->DarksideTimer, Is.EqualTo(30000));
            handler.OnTick(10f);
            Assert.That(gauge->DarksideTimer, Is.EqualTo(20000));
            FakeJob.Press(handler, player, FloodOfShadow);
            Assert.That(gauge->DarksideTimer, Is.EqualTo(50000));
            FakeJob.Press(handler, player, EdgeOfShadow);
            Assert.That(gauge->DarksideTimer, Is.EqualTo(60000));
            handler.OnTick(61f);
            Assert.That(gauge->DarksideTimer, Is.Zero);
        });
    }

    [Test]
    public void ThreeHitsUnderBloodWeaponGiveTenBloodEach()
    {
        using var job = new FakeJob(JobId.DarkKnight);
        var gauge = &job.Gauge->DarkKnight;
        FakeJob.InARun(player =>
        {
            FakeJob.Press(handler, player, Delirium);
            FakeJob.Press(handler, player, ScarletDelirium);
            FakeJob.Press(handler, player, EdgeOfShadow);
            Assert.That(gauge->Blood, Is.EqualTo(10), "an ability gives none");
            FakeJob.Press(handler, player, Comeuppance);
            FakeJob.Press(handler, player, Torcleaver);
            Assert.That(gauge->Blood, Is.EqualTo(30));
            Assert.That(player.HasStatus(BloodWeapon), Is.False);
            FakeJob.Press(handler, player, HardSlash);
            Assert.That(gauge->Blood, Is.EqualTo(30));
        });
    }
}
