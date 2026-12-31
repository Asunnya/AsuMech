using System.Collections.Generic;
using System.Linq;
using AsuMech.Core.Game.Party;

namespace AsuMech.Scenarios.Umad.P5Orchestra;

public sealed class UmadP5OrchestraState
{
    public const int HoliesPerHit = 3;

    public static readonly PartyRole[] NonTanks =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    // The fight's second Orchestra: the tanks trade jobs, and a third Fell Forces follows.
    public bool IsSecond { get; }

    public IReadOnlyList<PartyRole> FirstHolies { get; }

    // One healer and one DPS per Fell Forces.
    public IReadOnlyList<(PartyRole Healer, PartyRole Dps)> FellForces { get; } = [];

    public UmadP5OrchestraState(bool isSecond, Rng rng, PartyRole playerRole, UmadP5OrchestraStateOverrides overrides)
    {
        IsSecond = isSecond;
        var jobs = overrides.Holy.Resolve(playerRole).ToDictionary(p => p.Role, p => p.Value);
        FirstHolies = rng.Shuffle(NonTanks)
            .OrderBy(r => jobs.TryGetValue(r, out var job) ? job == OrchestraJob.HitFirst ? 0 : 2 : 1)
            .Take(HoliesPerHit)
            .ToList();
        FellForces = Enumerable.Range(0, UmadP5OrchestraScenario.MaxFellForces).Select(_ => (rng.NextHealerRole(), rng.NextDpsRole())).ToList();
    }

    private UmadP5OrchestraState(bool isSecond, PartyRole[] firstHolies)
    {
        IsSecond = isSecond;
        FirstHolies = firstHolies;
    }

    public static UmadP5OrchestraState? FromNetworkReplay(bool isSecond, PartyRole[]? firstHolies)
        => firstHolies is { Length: HoliesPerHit } && firstHolies.Distinct().Count() == HoliesPerHit && firstHolies.All(NonTanks.Contains)
            ? new(isSecond, firstHolies)
            : null;
}
