using System.Collections.Generic;
using System.Numerics;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;

namespace AsuMech.Scenarios.Uwu.UltimateAnnihilation;

public class UltimateAnnihilationState
{
    public readonly record struct Puddle(Vector2 Center, float Radius, float LandsAt);

    public Rng Rng { get; }

    public List<Puddle> Puddles { get; } = [];
    public int UnpoppedOrbs { get; set; }

    public PartyRole SearingWindTarget { get; }
    public PartyRole FlamingCrushTarget { get; }
    public PartyRole FirstMesohighTaker => PartyRole.PhysRangedDps;
    public PartyRole SecondMesohighTaker => SearingWindTarget;

    // Below 50% Ultima goes straight into Suppression; above it, another Radiant Plume round comes first.
    public bool UltimaAboveHalf { get; }

    // Ifrit and Titan take the two south corners, either way round.
    public bool IfritSouthWest { get; }

    public SimTether? Mesohigh;

    public LivePlan LivePlan { get; private init; } = LivePlan.Own();

    public UltimateAnnihilationState(Rng rng, SimParty party, UltimateAnnihilationStateOverrides overrides)
    {
        Rng = rng;
        var playerRole = party.PlayerRole;
        SearingWindTarget = overrides.SearingWind.Asked(playerRole, r => !r.IsTank() && !r.IsDps()) ?? Rng.NextHealerRole();
        FlamingCrushTarget = overrides.FlamingCrush.Asked(playerRole, r => r.IsDps()) ?? Rng.NextDpsRole();
        UltimaAboveHalf = !overrides.UltimaPushedBelowHalf;
        IfritSouthWest = overrides.IfritCorner switch
        {
            IfritCorner.SouthWest => true,
            IfritCorner.SouthEast => false,
            _ => Rng.Next(2) == 1,
        };
    }

    private UltimateAnnihilationState(PartyRole searingWindTarget, bool ultimaAboveHalf, bool ifritSouthWest)
    {
        Rng = Rng.Detached;
        SearingWindTarget = searingWindTarget;
        UltimaAboveHalf = ultimaAboveHalf;
        IfritSouthWest = ifritSouthWest;
        LivePlan = LivePlan.FromHost();
    }

    // Flaming Crush, the puddles and the orbs stay the host's: only the LivePlan's steps read them.
    public static UltimateAnnihilationState? FromNetworkReplay(PartyRole searingWindTarget, bool ultimaAboveHalf, bool ifritSouthWest)
        => searingWindTarget is PartyRole.RegenHealer or PartyRole.ShieldHealer
            ? new(searingWindTarget, ultimaAboveHalf, ifritSouthWest)
            : null;
}
