using System;
using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

public enum PantokratorSpin
{
    Clockwise = 1,
    CounterClockwise = -1,
}

public sealed class TopP1PantokratorState
{
    public const int FlameThrowerCasts = 14;
    public const float FlameThrowerStep = 30f;
    private const int FirstFlameThrowers = 6;

    // InLine[2k] and InLine[2k + 1] are In Line k + 1.
    public RoleList InLine { get; }

    // Compass bearing of the first Flame Thrower pair's one cone; the other points opposite.
    public float FirstFlameThrower { get; }
    public PantokratorSpin Spin { get; }

    // The three non-tanks marked for the first Wave Cannon Kyrios; the other three take the second.
    public IReadOnlyList<PartyRole> FirstWaveCannons { get; }
    public IReadOnlyList<PartyRole> SecondWaveCannons { get; }

    public TopP1PantokratorState(Rng rng, SimParty party, TopP1PantokratorStateOverrides overrides)
    {
        InLine = new RoleListBuilder
        {
            Slots = overrides.Number.Resolve(party.PlayerRole)
                             .Where(r => r.Value is >= 1 and <= 4)
                             .ToDictionary(r => r.Role, r => new[] { 2 * r.Value - 2, 2 * r.Value - 1 }),
        }.Build(rng, party);

        var firstFlameThrower = rng.NextInt(FirstFlameThrowers) * FlameThrowerStep;
        var spin = rng.NextObj(PantokratorSpin.Clockwise, PantokratorSpin.CounterClockwise);
        FirstFlameThrower = overrides.FirstFlameThrower ?? firstFlameThrower;
        Spin = overrides.Spin ?? spin;

        var waveCannons = new RoleListBuilder
        {
            Size = 6,
            Membership = PerRole.All.Where(role => role.IsTank()).ToDictionary(role => role, _ => false),
            Slots = overrides.WaveCannon.Resolve(party.PlayerRole)
                             .Where(r => !r.Role.IsTank() && r.Value is 1 or 2)
                             .ToDictionary(r => r.Role, r => r.Value == 1 ? new[] { 0, 1, 2 } : [3, 4, 5]),
        }.Build(rng, party).List;
        FirstWaveCannons = waveCannons.Take(3).ToList();
        SecondWaveCannons = waveCannons.Skip(3).ToList();
    }

    private TopP1PantokratorState(SimParty party, PartyRole[] inLine, float firstFlameThrower, PantokratorSpin spin)
    {
        InLine = new RoleList(party, inLine);
        FirstFlameThrower = firstFlameThrower;
        Spin = spin;
        FirstWaveCannons = SecondWaveCannons = [];
    }

    public static TopP1PantokratorState? FromNetworkReplay(SimParty party, PartyRole[]? inLine, int firstFlameThrowerStep, bool clockwise)
    {
        if (inLine is not { Length: 8 } || inLine.Distinct().Count() != 8 || !inLine.All(Enum.IsDefined)
            || firstFlameThrowerStep is < 0 or >= FirstFlameThrowers)
            return null;
        return new(party, inLine, firstFlameThrowerStep * FlameThrowerStep, clockwise ? PantokratorSpin.Clockwise : PantokratorSpin.CounterClockwise);
    }

    public int NumberOf(PartyRole role) => InLine.List.ToList().IndexOf(role) / 2 + 1;

    public IEnumerable<PartyRole> WithNumber(int number) => [InLine[2 * number - 2], InLine[2 * number - 1]];

    // Set k (1-4) fires the missiles of In Line k and the lines of In Line k + 2.
    public static int MissileNumber(int set) => set;
    public static int MissileSet(int number) => number;
    public static int LineNumber(int set) => (set + 1) % 4 + 1;

    public float FlameThrowerBearing(int cast) => FirstFlameThrower + (int)Spin * FlameThrowerStep * cast;
}
