using AsuMech.Core.Game.Party;
using AsuMech.Scenarios;
using AsuMech.Scenarios.Fru.P4UsurperAndOracle;

namespace AsuMech.Tests;

// A lobby can hold two builds until roles are claimed, so settings arrive in the shape another build gives them.
public class ScenarioSettingsSyncTests
{
    [SetUp]
    public void InstallGame() => FakeGame.Install();

    [TestCase("""{"SlowNorthwest":true,"PlayerDebuffs":null}""", true)]
    [TestCase("""{"SlowNorthwest":true,"PlayerDebuffs":[1]}""", null)]
    public void AnotherBuildsPlayerDebuffsLeaveOursStanding(string json, bool? slowNorthwest)
    {
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => 0f));
        var overrides = new FruP4UsurperAndOracleStateOverrides { PlayerDebuffs = { Mine = CrystallizeDebuffChoice.RedAero } };
        ScenarioSettingsSync.Apply(overrides, json);
        Assert.That(overrides.PlayerDebuffs?.Mine, Is.EqualTo(CrystallizeDebuffChoice.RedAero));
        Assert.That(overrides.SlowNorthwest, Is.EqualTo(slowNorthwest));
    }

    [Test]
    public void EverySeatsPickReachesAPeer()
    {
        var host = new FruP4UsurperAndOracleStateOverrides();
        host.PlayerDebuffs[PartyRole.CasterDps] = CrystallizeDebuffChoice.BlueDarkness;
        var peer = new FruP4UsurperAndOracleStateOverrides();
        Assert.That(ScenarioSettingsSync.Apply(peer, ScenarioSettingsSync.Serialize(host)!), Is.True);
        Assert.That(peer.PlayerDebuffs.Seats, Is.EqualTo(host.PlayerDebuffs.Seats));
    }
}
