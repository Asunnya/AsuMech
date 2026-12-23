using System.Linq;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using AsuMech.Core.Native.Interfaces;
using Dalamud.Game.ClientState.Conditions;

namespace AsuMech.Tests;

// Real sheet rows from the ffxiv-datamining CSVs that AsuMech.Tests.csproj downloads at build.
// Mirrors GameData's mapping column for column; sheets are loaded once per test run.
internal sealed class DataminingGameData(FakeRsvFunctions rsv) : IGameData
{
    private static readonly Lazy<Sheet> Actions = Load("Action");
    private static readonly Lazy<Sheet> BNpcBases = Load("BNpcBase");
    private static readonly Lazy<Sheet> BNpcNames = Load("BNpcName");
    private static readonly Lazy<Sheet> ClassJobs = Load("ClassJob");
    private static readonly Lazy<Sheet> Knockbacks = Load("Knockback");
    private static readonly Lazy<Sheet> ModelCharas = Load("ModelChara");
    private static readonly Lazy<Sheet> ModelSkeletons = Load("ModelSkeleton");
    private static readonly Lazy<Sheet> NpcEquips = Load("NpcEquip");
    private static readonly Lazy<Sheet> NpcYells = Load("NpcYell");
    private static readonly Lazy<Sheet> Omens = Load("Omen");
    private static readonly Lazy<Sheet> Statuses = Load("Status");
    private static readonly Lazy<Sheet> TerritoryTypes = Load("TerritoryType");
    private static readonly Lazy<Sheet> ContentFinderConditions = Load("ContentFinderCondition");
    private static readonly Lazy<Sheet> Weathers = Load("Weather");
    private static readonly Lazy<Sheet> Conditions = Load("Condition");
    private static readonly Lazy<Sheet> Lockons = Load("Lockon");
    private static readonly Lazy<Sheet> Channelings = Load("Channeling");

    // PlayerStateFlags' bits, in order: the networked Condition rows.
    public static ConditionFlag[] NetworkedConditions()
        => Conditions.Value.Ids.Where(id => Conditions.Value.Row(id) is { } row && row.Bool("IsNetworked"))
            .Order()
            .Select(id => (ConditionFlag)id)
            .ToArray();

    public ActionRow? Action(uint actionId)
    {
        if (Actions.Value.Row(actionId) is not { } row) return null;
        return new ActionRow(
            actionId,
            rsv.Resolve(row.Text("Name")),
            row.UInt("Cast100ms") / 10f,
            (CastType)row.Byte("CastType"),
            row.Byte("EffectRange"),
            row.Byte("XAxisModifier"),
            OmenPath(row.UInt("Omen")),
            OmenPath(row.UInt("OmenAlt")),
            row.UInt("ActionCategory"),
            row.Bool("CanTargetSelf"),
            row.Bool("CanTargetParty"),
            row.SByte("AttackType"),
            row.Bool("TargetArea"),
            row.Bool("IsPlayerAction"),
            row.Byte("ClassJobLevel"),
            row.UInt("Recast100ms") / 10f);
    }

    // Sheets IGameData doesn't read: head markers, tethers and omen paths, for checking the ids the sim sends.
    public static bool LockonExists(uint lockonId) => lockonId != 0 && Lockons.Value.Row(lockonId) is { } row && row.Text("IconName").Length > 0;

    public static bool ChannelingExists(uint tetherId) => tetherId != 0 && Channelings.Value.Row(tetherId) is { } row && row.Text("File").Length > 0;

    public static bool BNpcBaseExists(uint bnpcBaseId) => BNpcBases.Value.Row(bnpcBaseId) is not null;

    public static bool BNpcNameExists(uint nameId) => BNpcNames.Value.Row(nameId) is not null;

    public static bool KnockbackExists(uint knockbackId) => Knockbacks.Value.Row(knockbackId) is not null;

    public static bool ActionExists(uint actionId) => Actions.Value.Row(actionId) is not null;

    public static bool StatusExists(uint statusId) => statusId != 0 && Statuses.Value.Row(statusId) is not null;

    public static IReadOnlySet<string> OmenPaths()
        => Omens.Value.Ids.Select(id => Omens.Value.Row(id)!.Value).SelectMany(r => new[] { r.Text("Path"), r.Text("PathAlly") })
            .Where(p => p.Length > 0).ToHashSet();

    public static (string Name, uint IntendedUse)? TerritoryTypeRaw(uint territoryId)
        => TerritoryTypes.Value.Row(territoryId) is { } row ? (row.Text("Name"), row.UInt("TerritoryIntendedUse")) : null;

    // Every action a player presses outside PvP.
    public static IEnumerable<uint> PlayerActionIds()
        => Actions.Value.Ids.Where(id => Actions.Value.Row(id) is { } row && row.Bool("IsPlayerAction") && !row.Bool("IsPvP"));

    // What the game's client checks before it lets a press through, which the sim leaves to it.
    public static ActionUse? Use(uint actionId)
        => Actions.Value.Row(actionId) is { } row
            ? new ActionUse(actionId, int.Parse(row.Text("ClassJob"), CultureInfo.InvariantCulture), row.UInt("ClassJobCategory"),
                row.Bool("IsRoleAction"), row.Byte("ClassJobLevel"), row.UInt("Recast100ms") / 10f, row.Byte("CooldownGroup"),
                Math.Max((byte)1, row.Byte("MaxCharges")), row.Byte("PrimaryCostType"), row.UInt("PrimaryCostValue"), row.Bool("IsPvP"))
            : null;

    public static IEnumerable<uint> ActionIds => Actions.Value.Ids;

    // The base class a job grew from (Gladiator for Paladin); a job without one is its own.
    public static uint ClassJobParent(uint classJobId)
        => ClassJobs.Value.Row(classJobId) is { } row ? row.UInt("ClassJobParent") : classJobId;

    public KnockbackRow? Knockback(uint knockbackId)
        => Knockbacks.Value.Row(knockbackId) is { } row
            ? new KnockbackRow(knockbackId, row.Byte("Distance"), row.Byte("Speed"), row.Byte("Direction"))
            : null;

    public ClassJobRow? ClassJob(uint classJobId)
        => ClassJobs.Value.Row(classJobId) is { } row
            ? new ClassJobRow(classJobId, row.UInt("LimitBreak1"), row.UInt("LimitBreak2"), row.UInt("LimitBreak3"))
            : null;

    public BNpcBaseRow? BNpcBase(uint bnpcBaseId)
        => BNpcBases.Value.Row(bnpcBaseId) is { } row
            ? new BNpcBaseRow(bnpcBaseId, row.Float("Scale"), row.UInt("ModelChara"), row.UInt("NpcEquip"))
            : null;

    public ModelCharaRow? ModelChara(uint modelCharaId)
        => ModelCharas.Value.Row(modelCharaId) is { } row
            ? new ModelCharaRow(modelCharaId, row.Byte("Type"), row.UShort("Model"), row.Float("Radius"))
            : null;

    private static readonly string[] GearSlots = ["Head", "Body", "Hands", "Legs", "Feet", "Ears", "Neck", "Wrists", "RightRing", "LeftRing"];

    public NpcEquipRow? NpcEquip(uint npcEquipId)
        => NpcEquips.Value.Row(npcEquipId) is { } row
            ? new NpcEquipRow(npcEquipId, row.ULong("ModelMainHand"), row.UInt("DyeMainHand"), row.ULong("ModelOffHand"), row.UInt("DyeOffHand"),
                GearSlots.Select(slot => row.UInt("Model" + slot)).ToList(), GearSlots.Select(slot => row.UInt("Dye" + slot)).ToList())
            : null;

    public ModelSkeletonRow? ModelSkeleton(uint skeletonId)
        => ModelSkeletons.Value.Row(skeletonId) is { } row
            ? new ModelSkeletonRow(skeletonId, row.Float("Radius"))
            : null;

    public StatusRow? Status(ushort statusId)
        => Statuses.Value.Row(statusId) is { } row
            ? new StatusRow(statusId, Resolve(row.Text("Name")) ?? "", row.Bool("LockMovement"), row.Bool("LockActions"), row.Bool("LockControl"), row.Byte("MaxStacks"),
                row.Byte("ParamEffect"))
            : null;

    public TerritoryTypeRow? TerritoryType(uint territoryId)
        => TerritoryTypes.Value.Row(territoryId) is { } row
            ? new TerritoryTypeRow(territoryId, row.UInt("ContentFinderCondition"))
            : null;

    public ContentFinderConditionRow? ContentFinderCondition(uint contentFinderConditionId)
        => ContentFinderConditions.Value.Row(contentFinderConditionId) is { } row
            ? new ContentFinderConditionRow(contentFinderConditionId, row.Byte("ClassJobLevelSync"), row.Text("Name"), row.Byte("ContentType"), row.Bool("HighEndDuty"))
            : null;

    public string? BNpcName(uint nameId) => NonEmpty(Resolve(BNpcNames.Value.Row(nameId)?.Text("Singular")));

    public string? NpcYell(uint rowId) => NonEmpty(NpcYells.Value.Row(rowId)?.Text("Text"));

    public bool WeatherExists(byte weatherId) => Weathers.Value.Row(weatherId) is not null;

    public bool CanDispel(ushort statusId) => Statuses.Value.Row(statusId)?.Bool("CanDispel") ?? false;

    public bool FileExists(string path) => true;

    private static string? OmenPath(uint omenId)
        => omenId != 0 && Omens.Value.Row(omenId) is { } omen ? omen.Text("Path") : null;

    private string? Resolve(string? text) => text == null ? null : rsv.Resolve(text);

    private static string? NonEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    private static Lazy<Sheet> Load(string name) => new(() =>
    {
        var path = Path.Combine(AppContext.BaseDirectory, "datamining", name + ".csv");
        if (!File.Exists(path))
            throw new FileNotFoundException($"{name}.csv was not downloaded; add {name} to the DataminingSheet items in AsuMech.Tests.csproj.", path);

        var text = File.ReadAllText(path);
        var pos = 0;
        var header = ReadRecord(text, ref pos);
        var columns = new Dictionary<string, int>();
        for (var i = 0; i < header.Length; i++)
            columns.TryAdd(header[i], i);

        // Splitting every row up front costs seconds on Action.csv while a run reads a few hundred
        // rows, so only row offsets are indexed here.
        var rows = new Dictionary<uint, int>();
        while (pos < text.Length)
        {
            if (text[pos] is '\r' or '\n')
            {
                pos++;
                continue;
            }
            var start = pos;
            rows[uint.Parse(text.AsSpan(start, text.IndexOf(',', start) - start), CultureInfo.InvariantCulture)] = start;
            SkipRecord(text, ref pos);
        }
        return new Sheet(name, text, columns, rows);
    });

    private static void SkipRecord(string text, ref int pos)
    {
        var quoted = false;
        for (; pos < text.Length; pos++)
        {
            if (text[pos] == '"') quoted = !quoted;
            else if (text[pos] == '\n' && !quoted) break;
        }
        pos++;
    }

    private static string[] ReadRecord(string text, ref int pos)
    {
        var fields = new List<string>();
        while (true)
        {
            if (pos < text.Length && text[pos] == '"')
            {
                var field = new StringBuilder();
                for (pos++; pos < text.Length; pos++)
                {
                    if (text[pos] != '"')
                        field.Append(text[pos]);
                    else if (pos + 1 < text.Length && text[pos + 1] == '"')
                        field.Append(text[++pos]);
                    else
                        break;
                }
                pos++;
                fields.Add(field.ToString());
            }
            else
            {
                var start = pos;
                while (pos < text.Length && text[pos] is not (',' or '\r' or '\n')) pos++;
                fields.Add(text[start..pos]);
            }

            if (pos < text.Length && text[pos] == ',')
            {
                pos++;
                continue;
            }
            if (pos < text.Length && text[pos] == '\r') pos++;
            if (pos < text.Length && text[pos] == '\n') pos++;
            return fields.ToArray();
        }
    }

    private sealed class Sheet(string name, string text, Dictionary<string, int> columns, Dictionary<uint, int> rows)
    {
        private readonly ConcurrentDictionary<uint, string[]> parsed = new();

        public SheetRow? Row(uint id)
            => rows.TryGetValue(id, out var start)
                ? new SheetRow(this, parsed.GetOrAdd(id, _ =>
                {
                    var pos = start;
                    return ReadRecord(text, ref pos);
                }))
                : null;

        public IEnumerable<uint> Ids => rows.Keys;

        public int Column(string column)
            => columns.TryGetValue(column, out var index) ? index : throw new KeyNotFoundException($"{name}.csv has no column '{column}'.");
    }

    internal sealed record ActionUse(
        uint Id, int ClassJob, uint ClassJobCategory, bool IsRoleAction, byte Level, float RecastSeconds, byte CooldownGroup,
        byte MaxCharges, byte PrimaryCostType, uint PrimaryCostValue, bool IsPvP);

    private readonly struct SheetRow(Sheet sheet, string[] fields)
    {
        public string Text(string column) => fields[sheet.Column(column)];
        public uint UInt(string column) => uint.Parse(Text(column), CultureInfo.InvariantCulture);
        public ulong ULong(string column) => ulong.Parse(Text(column), CultureInfo.InvariantCulture);
        public byte Byte(string column) => byte.Parse(Text(column), CultureInfo.InvariantCulture);
        public sbyte SByte(string column) => sbyte.Parse(Text(column), CultureInfo.InvariantCulture);
        public ushort UShort(string column) => ushort.Parse(Text(column), CultureInfo.InvariantCulture);
        public float Float(string column) => float.Parse(Text(column), CultureInfo.InvariantCulture);
        public bool Bool(string column) => bool.Parse(Text(column));
    }
}
