using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Fru.P2LightRampant;

// `HammerSpot` takes how many puddles the baiter has dropped so far.
public sealed record FruP2LightRampantLayout(
    string Name,
    string Group,
    Func<PartyRole, Vector3> Preposition,
    bool BoxesUpBeforeTowers,
    Func<FruP2LightRampantState, PartyRole, int, Vector3> HammerSpot,
    Func<FruP2LightRampantState, PartyRole, bool> HammerBaiterJoinsTheNorthParty)
{
    private const float S = 1f / 2.358f;
    private const float CongaRadius = 8f;
    private const float DegreesBetweenPuddles = 36f;
    private static readonly float[] PuddleRadii = [8f, 9f, 11f, 13f, 15f];

    public static FruP2LightRampantLayout Conga { get; } = new("NA · Conga", "NA",
        role => OnTheCongaRing(role switch
        {
            PartyRole.RegenHealer => 0,
            PartyRole.ShieldHealer => 1,
            PartyRole.MainTank => 2,
            PartyRole.OffTank => 3,
            PartyRole.MeleeDpsB => 4,
            PartyRole.MeleeDpsA => 5,
            PartyRole.CasterDps => 6,
            _ => 7,
        }),
        BoxesUpBeforeTowers: false,
        WestThenNorthMirroredForTheSecondBaiter,
        (state, role) => state.NorthGroup(role));

    public static FruP2LightRampantLayout Lpdu { get; } = new("EU · LPDU", "EU",
        role => role switch
        {
            PartyRole.RegenHealer => new Vector3(-6f, 0, -2.8f),
            PartyRole.ShieldHealer => new Vector3(-2.2f, 0, -5.4f),
            PartyRole.MainTank => new Vector3(2.2f, 0, -5.4f),
            PartyRole.OffTank => new Vector3(6f, 0, -2.8f),
            PartyRole.MeleeDpsB => new Vector3(6f, 0, 2.8f),
            PartyRole.MeleeDpsA => new Vector3(2.2f, 0, 5.4f),
            PartyRole.CasterDps => new Vector3(-2.2f, 0, 5.4f),
            _ => new Vector3(-6f, 0, 2.8f),
        },
        BoxesUpBeforeTowers: true,
        (state, role, dropped) => Bearing((LpduBaitsStartingNorth(state, role) ? 0 : 180) + DegreesBetweenPuddles * dropped, PuddleRadii[dropped]),
        (state, role) => !LpduBaitsStartingNorth(state, role));

    // Supports before DPS; two of a kind go by their place in the pre-position line, left to right.
    public static bool LpduBaitsStartingNorth(FruP2LightRampantState state, PartyRole role)
    {
        var other = state.HammerBaiters.First(r => r != role);
        return role.IsDps() != other.IsDps() ? !role.IsDps() : LeftToRightInOwnLine(role) < LeftToRightInOwnLine(other);
    }

    private static int LeftToRightInOwnLine(PartyRole role) => role switch
    {
        PartyRole.RegenHealer or PartyRole.PhysRangedDps => 0,
        PartyRole.ShieldHealer or PartyRole.CasterDps => 1,
        PartyRole.MainTank or PartyRole.MeleeDpsA => 2,
        _ => 3,
    };

    private static Vector3 Bearing(float degreesClockwiseFromNorth, float radius)
    {
        var a = degreesClockwiseFromNorth * MathF.PI / 180f;
        return new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)) * radius;
    }

    private static Vector3 OnTheCongaRing(int clockwiseFromWestNorthwest)
    {
        var bearing = (-67.5f + 45f * clockwiseFromWestNorthwest) * MathF.PI / 180f;
        return new Vector3(MathF.Sin(bearing), 0, -MathF.Cos(bearing)) * CongaRadius;
    }

    private static Vector3 FromSim(float north, float east) => new(east * S, 0, -north * S);

    private static Vector3 WestThenNorthMirroredForTheSecondBaiter(FruP2LightRampantState state, PartyRole role, int dropped)
    {
        var spot = dropped switch
        {
            0 => FromSim(0, -45),
            1 => FromSim(0, -30),
            2 => FromSim(0, -15),
            3 => FromSim(15, -15),
            _ => FromSim(30, -15),
        };
        return state.Index(role) == 6 ? spot : -spot;
    }
}
