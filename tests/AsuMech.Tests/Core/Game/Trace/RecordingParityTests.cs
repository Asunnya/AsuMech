using System.Globalization;
using AsuMech.Core.Native.Interfaces;
using AsuMech.Core.EnemyActions;
using AsuMech.Scenarios.Uwu.UltimateSuppression;
using ActionId = AsuMech.Scenarios.Uwu.UwuConstants.ActionId;
using StatusId = AsuMech.Scenarios.Uwu.UwuConstants.StatusId;
using KnockbackId = AsuMech.Scenarios.Uwu.UwuConstants.KnockbackId;

namespace AsuMech.Tests;

// RecordingParity's rules on hand-made pulls; RealRecordingParityTests runs them on the recordings.
public class RecordingParityTests
{
    private const string Boss = "40001000";
    private static readonly string[] Party = ["10000001", "10000002", "10000003", "10000004", "10000005", "10000006", "10000007", "10000008"];
    // Two tanks (WAR, PLD), two healers (WHM, SCH), four DPS.
    private static readonly uint[] Jobs = [21, 19, 24, 28, 22, 20, 23, 25];
    private const uint MaxHp = 100_000;

    [SetUp]
    public void SetUp() => FakeGame.Install();

    private static Dictionary<string, string> Row(float t, string kind, string actor = "", string id = "", string name = "", string target = "", string detail = "", string effects = "", string p = "")
    {
        var row = new Dictionary<string, string>
        {
            ["t"] = t.ToString("F3", CultureInfo.InvariantCulture), ["kind"] = kind, ["actor"] = actor, ["actor_name"] = "", ["id"] = id,
            ["name"] = name, ["target"] = target, ["detail"] = detail, ["p"] = p,
        };
        if (kind == "ability") row["effects"] = effects;
        return row;
    }

    private static List<Dictionary<string, string>> Members()
        => Party.Select((id, i) => Row(0f, "member", id, Jobs[i].ToString(CultureInfo.InvariantCulture), "ClassJob", detail: $"level=100 hp={MaxHp}/{MaxHp}")).ToList();

    private static string Damage(uint amount) => $"03.00.00.00.{(amount >> 16) & 0xFF:X2}.{(amount > 0xFFFF ? 0x40 : 0):X2}.{amount & 0xFFFF:X4}";
    private static string Status(ushort id) => $"0E.00.00.00.00.00.{id:X4}";
    private static string Knockback(uint row) => $"1F.00.00.00.00.00.{row:X4}";

    // One ActionEffect of `action` reaching `targets` (party indexes), each with these entries.
    private static Dictionary<string, string> Hit(float t, uint action, int[] targets, params string[] entries)
        => Row(t, "ability", Boss, action.ToString(CultureInfo.InvariantCulture), "Test Action",
            effects: string.Join(" ", targets.Select(i => $"{Party[i]}:{string.Join("+", entries)}")));

    private static PullMechanics Pull(params Dictionary<string, string>[] rows) => PullMechanics.Read([.. Members(), .. rows]);

    private static readonly Dictionary<uint, ActionTraits> NoTraits = [];

    [Test]
    public void EffectsOfOneActionWithinHalfASecondAreOneVolley()
    {
        var pull = Pull(Hit(10f, 7, [0], Damage(20_000)), Hit(10.2f, 7, [1, 2], Damage(30_000)), Hit(20f, 7, [3], Damage(1)));
        Assert.That(pull.Volleys.Select(v => v.Hits.Count), Is.EqualTo(new[] { 3, 1 }));
        Assert.That(pull.Volleys[0].Hits.Select(h => h.HpFraction), Is.EqualTo(new float?[] { 0.2f, 0.3f, 0.3f }));
        Assert.That(pull.Volleys[0].Hits.Select(h => h.Class), Is.EqualTo(new[] { RoleClass.Tank, RoleClass.Tank, RoleClass.Healer }));
    }

    [Test]
    public void AnAmountPastSixteenBitsReadsItsHighByte()
    {
        var pull = Pull(Hit(1f, 7, [4], Damage(250_000)));
        Assert.That(pull.Volleys.Single().Hits.Single().Damage, Is.EqualTo(250_000u));
        Assert.That(pull.Volleys.Single().Hits.Single().HpFraction, Is.EqualTo(2.5f));
    }

    [Test]
    public void AHitWhoseTargetDiesWithinTheWindowIsMarkedAndTheNextVolleySeesOneFewerAlive()
    {
        var pull = Pull(Hit(5f, 7, [4], Damage(150_000)), Row(5.8f, "death", Party[4]), Hit(9f, 8, [5], Damage(1)));
        Assert.That(pull.Volleys[0].Hits.Single().DiedSoon, Is.True);
        Assert.That(pull.Volleys[0].Alive, Is.EqualTo(8));
        Assert.That(pull.Volleys[1].Alive, Is.EqualTo(7));
    }

    [Test]
    public void ARecordingWithoutEffectsNamesItsTargetsAndCarriesNoDamage()
    {
        var names = Party.Select((id, i) => new Dictionary<string, string>
        {
            ["t"] = "0.000", ["kind"] = "member", ["actor"] = id, ["actor_name"] = $"player {i + 1}", ["id"] = Jobs[i].ToString(CultureInfo.InvariantCulture), ["detail"] = "",
        });
        var old = new Dictionary<string, string>
        {
            ["t"] = "3.000", ["kind"] = "ability", ["actor"] = Boss, ["actor_name"] = "boss", ["id"] = "7", ["name"] = "x", ["detail"] = "hits=2 [player 1 player 10]",
        };
        var nine = new Dictionary<string, string> { ["t"] = "0.000", ["kind"] = "member", ["actor"] = "10000010", ["actor_name"] = "player 10", ["id"] = "25", ["detail"] = "" };
        var pull = PullMechanics.Read([.. names, nine, old]);
        var volley = pull.Volleys.Single();
        Assert.That(volley.Detailed, Is.False);
        Assert.That(volley.Hits.Select(h => h.Target), Is.EqualTo(new[] { 0x10000001u, 0x10000010u }), "\"player 1\" is not the start of \"player 10\"");
        Assert.That(volley.Hits.All(h => h.HpFraction is null));
    }

    [Test]
    public void TheRunsPlayerTakesTheClassItsDoppelsLeaveOpen()
    {
        var rows = Party.Skip(1).Select((id, i) => Row(0f, "spawn_doppel", id, Jobs[i + 1].ToString(CultureInfo.InvariantCulture))).ToList();
        rows.Add(Row(0f, "set_pos", Party[0]));
        Assert.That(PullMechanics.Classes(rows)[0x10000001], Is.EqualTo(RoleClass.Tank));
    }

    [Test]
    public void EnemyStatusesWithinASecondAreOneWave()
    {
        var pull = Pull(Row(10f, "status_gain", Party[2], "300", target: Boss), Row(10.4f, "status_gain", Party[5], "300", target: Boss),
            Row(10.5f, "status_gain", Party[6], "301", target: Party[6]));
        Assert.That(pull.Waves.Single().Holders, Is.EqualTo(new[] { RoleClass.Healer, RoleClass.Dps }), "a status a player gave themself is no mechanic");
    }

    private static List<PullMechanics> Real(int pulls, Func<int, Dictionary<string, string>[]> rows) => Enumerable.Range(0, pulls).Select(i => Pull(rows(i))).ToList();

    [Test]
    public void AnAlwaysLethalActionThatRealPlayersSurviveIsTooLethal()
    {
        var traits = new Dictionary<uint, ActionTraits> { [7] = new(7) { Defined = true, AlwaysLethal = true, HasDamage = true } };
        var sim = new[] { Pull(Hit(5f, 7, [])) };
        var real = Real(3, _ => [Hit(5f, 7, [4, 5], Damage(30_000))]);
        Assert.That(RecordingParity.Compare(sim, real, traits).Select(f => f.Key), Does.Contain("7 too-lethal"));
        var died = Real(3, _ => [Hit(5f, 7, [4, 5], Damage(130_000))]);
        Assert.That(RecordingParity.Compare(sim, died, traits).Select(f => f.Key), Does.Not.Contain("7 too-lethal"));
    }

    [Test]
    public void AnActionThatNeverKillsWhereRealOnesDidIsNotLethal()
    {
        var traits = new Dictionary<uint, ActionTraits> { [7] = new(7) { Defined = true, NeverLethal = true, HasDamage = true } };
        var sim = new[] { Pull(Hit(5f, 7, [4], Damage(40_000))) };
        var real = Real(2, _ => [Hit(5f, 7, [4], Damage(120_000)), Row(5.5f, "death", Party[4])]);
        var findings = RecordingParity.Compare(sim, real, traits);
        Assert.That(findings.Single(f => f.Key == "7 not-lethal").Strength, Is.EqualTo(ParityStrength.Hard));
        var tanksOnly = Real(2, _ => [Hit(5f, 7, [0], Damage(120_000))]);
        Assert.That(RecordingParity.Compare(sim, tanksOnly, traits), Is.Empty, "a tank's hit may have met no invuln on purpose");
    }

    [Test]
    public void AStatusMostRealVolleysGiveIsMissingUnlessTheSimGivesItThereToo()
    {
        var sim = new[] { Pull(Hit(5f, 7, [4], Damage(1))) };
        var real = Real(2, _ => [Hit(5f, 7, [4, 5], Damage(10_000), Status(149))]);
        Assert.That(RecordingParity.Compare(sim, real, NoTraits).Single().Key, Is.EqualTo("7 status 149"));
        var byDefinition = new Dictionary<uint, ActionTraits> { [7] = new(7) { Defined = true, Statuses = [149] } };
        Assert.That(RecordingParity.Compare(sim, real, byDefinition), Is.Empty);
        var byTimeline = new[] { Pull(Hit(5f, 7, [4], Damage(1)), Row(5.3f, "status_gain", Party[4], "149", target: Boss)) };
        Assert.That(RecordingParity.Compare(byTimeline, real, NoTraits), Is.Empty, "a status the scenario adds at the volley counts");
    }

    [Test]
    public void AKnockbackRowIsMatchedByTheSameRowOrAPushAsFar()
    {
        var row = Natives.Data.Knockback(111)!;
        var real = Real(2, _ => [Hit(5f, 7, [4, 5], Damage(10_000), Knockback(111))]);
        var none = new[] { Pull(Hit(5f, 7, [])) };
        IEnumerable<ParityFinding> Knockbacks(IReadOnlyList<PullMechanics> sim, IReadOnlyDictionary<uint, ActionTraits> traits)
            => RecordingParity.Compare(sim, real, traits).Where(f => f.Key.Contains("knockback"));
        Assert.That(Knockbacks(none, NoTraits).Single().Message, Does.Contain("row 111").And.Contain("no knockback"));
        var sameRow = new Dictionary<uint, ActionTraits> { [7] = new(7) { Defined = true, KnockbackRows = [111] } };
        Assert.That(Knockbacks(none, sameRow), Is.Empty);
        var shortPush = new Dictionary<uint, ActionTraits> { [7] = new(7) { Defined = true, PushDistances = [row.Distance - 5f] } };
        Assert.That(Knockbacks(none, shortPush).Single().Message, Does.Contain("a push of"));
        var scripted = new[] { Pull(Hit(5f, 7, []), Row(5.1f, "ac_self", Party[0], "0xE1", p: $"0x0,0x{(uint)(row.Distance * 10000):X},0x2580")) };
        Assert.That(Knockbacks(scripted, NoTraits), Is.Empty, "an ActorControlSelf push as far as the row");
    }

    [Test]
    public void ASimVolleyThatHitsMoreThanAnyWholePartyRealOneIsSoft()
    {
        var sim = new[] { Pull(Hit(5f, 7, [4, 5, 6], Damage(1))) };
        var real = Real(2, _ => [Hit(5f, 7, [4, 5], Damage(1))]);
        var finding = RecordingParity.Compare(sim, real, NoTraits).Single();
        Assert.That((finding.Key, finding.Strength), Is.EqualTo(("7 hit-count", ParityStrength.Soft)));
    }

    [Test]
    public void AStatusTheSimPutsOnAClassNoRealHolderHadIsSoft()
    {
        var sim = new[] { Pull(Row(5f, "status_gain", Party[0], "300", target: Boss), Row(5f, "status_gain", Party[4], "300", target: Boss)) };
        var real = Real(3, _ => [Row(5f, "status_gain", Party[2], "300", target: Boss), Row(5f, "status_gain", Party[4], "300", target: Boss)]);
        Assert.That(RecordingParity.Compare(sim, real, NoTraits).Select(f => f.Key), Is.EqualTo(new[] { "status 300 class Tank" }));
    }

    [Test]
    public void TraitsReadTheFamilysStaticDefinitions()
    {
        var traits = ActionTraits.Of(typeof(UltimateSuppressionScenario));
        Assert.That(traits[ActionId.GraniteImpact].AlwaysLethal, Is.True);
        Assert.That(traits[ActionId.LandslideLine].KnockbackRows, Is.EquivalentTo(new[] { KnockbackId.Landslide }));
        Assert.That(traits[ActionId.LandslideLine].HasDamage, Is.False);
        Assert.That(traits[ActionId.ViscousAetheroplasmUltima].Statuses, Does.Contain(StatusId.ViscousAetheroplasm));
        Assert.That(traits[ActionId.ViscousAetheroplasmEffect].NeverLethal, Is.False, "a stack's split can kill");
    }
}
