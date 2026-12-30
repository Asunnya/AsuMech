using AsuMech.Core.UserActions;
using AsuMech.Core.UserActions.Jobs;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AsuMech.Tests;

public unsafe class SamuraiStateHandlerTests
{
    private const uint Gyofu = 36963, Jinpu = 7478, Yukikaze = 7480, Gekko = 7481, Kasha = 7482, Enpi = 7486, Meikyo = 7499, Ikishoten = 16482;
    private const uint Midare = 7487, TenkaGoken = 7488, Higanbana = 7489, TendoGoken = 36965, TendoSetsugekka = 36966;
    private const ushort MeikyoStatus = 1233, Tendo = 3856, Fugetsu = 1298, OgiReady = 2959, ZanshinReady = 3855;

    private readonly SamuraiStateHandler handler = new();

    [Test]
    public void MeikyoGivesThreeFinishersTheirSenAndKenkiWithoutACombo()
    {
        using var job = new FakeJob(JobId.Samurai);
        var gauge = &job.Gauge->Samurai;
        FakeJob.InARun(player =>
        {
            FakeJob.Press(handler, player, Meikyo);
            FakeJob.Press(handler, player, Gekko);
            FakeJob.Press(handler, player, Kasha);
            FakeJob.Press(handler, player, Yukikaze);
            Assert.That(gauge->SenFlags, Is.EqualTo(SenFlags.Setsu | SenFlags.Getsu | SenFlags.Ka));
            Assert.That(gauge->Kenki, Is.EqualTo(35));
            Assert.That(player.HasStatus(MeikyoStatus), Is.False);
            FakeJob.Press(handler, player, Midare);
            FakeJob.Press(handler, player, Gekko);
            Assert.That(gauge->SenFlags, Is.EqualTo(SenFlags.None), "no stack left and no combo");
        });
    }

    [TestCase(Gyofu, 2)]
    [TestCase(Jinpu, 2)]
    [TestCase(Enpi, 3)]
    [TestCase(Midare, 3)]
    [TestCase(Higanbana, 3)]
    public void OnlyComboWeaponskillsSpendAMeikyoStack(uint action, int left)
    {
        using var job = new FakeJob(JobId.Samurai);
        FakeJob.InARun(player =>
        {
            FakeJob.Press(handler, player, Meikyo);
            FakeJob.Press(handler, player, action);
            Assert.That(player.FindStatus(MeikyoStatus)?.Stacks, Is.EqualTo(left));
            Assert.That(player.HasStatus(Fugetsu), Is.EqualTo(action == Jinpu));
        });
    }

    [TestCase(TenkaGoken, 3852, 16485u)]
    [TestCase(Midare, 4216, 16486u)]
    [TestCase(TendoGoken, 4217, 36967u)]
    [TestCase(TendoSetsugekka, 4218, 36968u)]
    public void EachIaijutsuReadiesItsOwnKaeshiWhichSpendsIt(uint iaijutsu, int ready, uint kaeshi)
    {
        using var job = new FakeJob(JobId.Samurai);
        FakeJob.InARun(player =>
        {
            FakeJob.Press(handler, player, iaijutsu);
            Assert.That(new[] { 3852, 4216, 4217, 4218 }.Where(s => player.HasStatus((ushort)s)), Is.EqualTo(new[] { ready }));
            FakeJob.Press(handler, player, kaeshi);
            Assert.That(player.HasStatus((ushort)ready), Is.False);
        });
    }

    [TestCase(70, false, false, false, false)]
    [TestCase(90, true, true, false, false)]
    [TestCase(100, true, true, true, true)]
    public void ASyncedSamuraiGetsOnlyWhatTheLevelUnlocks(byte level, bool tsubame, bool ogi, bool zanshin, bool tendo)
    {
        using var job = new FakeJob(JobId.Samurai, level);
        FakeJob.InARun(player =>
        {
            FakeJob.Press(handler, player, Meikyo);
            FakeJob.Press(handler, player, Ikishoten);
            FakeJob.Press(handler, player, Midare);
            Assert.Multiple(() =>
            {
                Assert.That(player.HasStatus(4216), Is.EqualTo(tsubame));
                Assert.That(player.HasStatus(OgiReady), Is.EqualTo(ogi));
                Assert.That(player.HasStatus(ZanshinReady), Is.EqualTo(zanshin));
                Assert.That(player.HasStatus(Tendo), Is.EqualTo(tendo));
            });
        });
    }
}
