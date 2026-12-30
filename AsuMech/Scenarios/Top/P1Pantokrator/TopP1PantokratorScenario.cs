using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AsuMech.Core;
using AsuMech.Core.EnemyActions;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using AsuMech.Multiplayer;
using static AsuMech.Scenarios.Top.TopConstants;
using Actions = AsuMech.Scenarios.Top.TopActions;

namespace AsuMech.Scenarios.Top.P1Pantokrator;

public sealed class TopP1PantokratorScenario : IMultiplayerReplayable
{
    public string Name => "Pantokrator";
    public IPhase Phase => TopZone.P1;
    public bool SupportsMultiplayer => true;
    // Where Program Loop's track is when its last Blaster's lead-in to Pantokrator has run.
    public float BgmSecondsAtStart => 58.4f;
    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TopP1PantokratorSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP1PantokratorAi(), new TopP1PantokratorLpduAi(TopP1PantokratorLpduAi.Lpdu), new TopP1PantokratorLpduAi(TopP1PantokratorLpduAi.Kr)];

    public const float FirstFlameThrowerAt = 12.30f;
    public const float FlameThrowerResolvesAfter = 4f;
    public const float LastFlameThrowerResolves = 42.33f;
    public static readonly float[] SetTimes = [22.29f, 28.26f, 34.28f, 40.25f];

    public static readonly Vector3 OmegaSpot = new(0.08f, 0f, -0.77f);
    private static readonly ushort[] InLineStatuses = [StatusId.FirstInLine, StatusId.SecondInLine, StatusId.ThirdInLine, StatusId.FourthInLine];

    private SimWorld world = null!;
    private SimParty party = null!;
    private TopP1PantokratorState state = null!;
    private SimEnemy? omega;
    private TopHelpers? helpers;

    public TopP1PantokratorState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new TopP1PantokratorState(world.Rng, party, settingsWindow.Overrides);
        LastState = state;
        omega = null;
        helpers = null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP1PantokratorState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.1f, SpawnOmega);
        world.Events.Add(0.1f, () => helpers = new TopHelpers(world, BNpcNameId.OmegaBeetle, 32, "TopP1Pantokrator"));
        world.Events.Add(5.20f, () => omega?.Cast(ActionId.Pantokrator, animationLock: 2.1f));
        world.Events.Add(10.16f, ApplyPantokratorDebuffs);
        world.Events.Add(12.30f, () => FireFlameThrowers(0));
        world.Events.Add(14.30f, () => FireFlameThrowers(1));
        world.Events.Add(16.31f, () => FireFlameThrowers(2));
        world.Events.Add(18.32f, () => FireFlameThrowers(3));
        world.Events.Add(19.83f, DropBallisticImpacts);
        world.Events.Add(20.32f, () => FireFlameThrowers(4));
        world.Events.Add(21.84f, DropBallisticImpacts);
        world.Events.Add(22.29f, () => FireMissilesAndLines(1));
        world.Events.Add(22.33f, () => FireFlameThrowers(5));
        world.Events.Add(23.84f, DropBallisticImpacts);
        world.Events.Add(24.34f, () => FireFlameThrowers(6));
        world.Events.Add(25.85f, DropBallisticImpacts);
        world.Events.Add(26.34f, () => FireFlameThrowers(7));
        world.Events.Add(27.86f, DropBallisticImpacts);
        world.Events.Add(28.26f, () => FireMissilesAndLines(2));
        world.Events.Add(28.30f, () => FireFlameThrowers(8));
        world.Events.Add(29.86f, DropBallisticImpacts);
        world.Events.Add(30.31f, () => FireFlameThrowers(9));
        world.Events.Add(31.87f, DropBallisticImpacts);
        world.Events.Add(32.31f, () => FireFlameThrowers(10));
        world.Events.Add(33.87f, DropBallisticImpacts);
        world.Events.Add(34.28f, () => FireMissilesAndLines(3));
        world.Events.Add(34.32f, () => FireFlameThrowers(11));
        world.Events.Add(35.83f, DropBallisticImpacts);
        world.Events.Add(36.33f, () => FireFlameThrowers(12));
        world.Events.Add(37.84f, DropBallisticImpacts);
        world.Events.Add(38.33f, () => FireFlameThrowers(13));
        world.Events.Add(40.25f, () => FireMissilesAndLines(4));
        world.Events.Add(43.86f, () => MarkWaveCannons(state.FirstWaveCannons));
        world.Events.Add(48.99f, () => FireWaveCannons(state.FirstWaveCannons));
        world.Events.Add(48.99f, FireDiffuseWaveCannons);
        world.Events.Add(51.04f, FireDiffuseWaveCannons);
        world.Events.Add(52.91f, () => MarkWaveCannons(state.SecondWaveCannons));
        world.Events.Add(53.14f, FireDiffuseWaveCannons);
        world.Events.Add(55.19f, FireDiffuseWaveCannons);
        world.Events.Add(57.28f, FireDiffuseWaveCannons);
        world.Events.Add(58.04f, () => FireWaveCannons(state.SecondWaveCannons));
    }

    private void SpawnOmega()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaBeetle,
            NameId: BNpcNameId.OmegaBeetle,
            Level: Level,
            Targetable: true,
            Placement: new Placement(OmegaSpot, MathF.PI)));
        if (omega is { IsActive: true } && party.Get(PartyRole.MainTank) is { } tank) omega.SetTarget(tank, follow: false);
    }

    // Line sets pair In Line 1 with 3 and 2 with 4, so a number's line goes off on its partner's missile set.
    private void ApplyPantokratorDebuffs()
    {
        for (var number = 1; number <= 4; number++)
            foreach (var role in state.WithNumber(number))
            {
                if (party.Get(role) is not { } member) continue;
                member.AddStatus(InLineStatuses[number - 1]);
                member.AddStatus(StatusId.GuidedMissileKyriosIncoming[number - 1], MissileExpires(number));
                member.AddStatus(StatusId.CondensedWaveCannonKyrios[number - 1], LineExpires(number));
            }
    }

    private static float MissileExpires(int number) => 6f + 6f * number;

    private static float LineExpires(int number) => 6f + 6f * TopP1PantokratorState.LineNumber(number);

    private Placement CentreFacing(float bearing) => new(OmegaSpot, MathF.PI - bearing * MathF.PI / 180f);

    private void FireFlameThrowers(int cast)
    {
        var bearing = state.FlameThrowerBearing(cast);
        var action = cast == 0 ? Actions.FlameThrowerFirst : Actions.FlameThrower;
        helpers?.Next(CentreFacing(bearing))?.Cast(action);
        helpers?.Next(CentreFacing(bearing + 180f))?.Cast(action);
    }

    // Each puddle lands where its player stood as it was cast.
    private void DropBallisticImpacts()
    {
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()).ToList())
            helpers?.Next(new Placement(member.Position, 0f))?.Cast(Actions.BallisticImpact, member.Position);
    }

    // The lines go out a frame ahead of the missiles, so anyone a missile also catches carries the line's vulnerability.
    private void FireMissilesAndLines(int set)
    {
        foreach (var holder in Holders(TopP1PantokratorState.LineNumber(set)))
            helpers?.Next(new Placement(OmegaSpot, 0f))?.Cast(Actions.CondensedWaveCannonKyrios, holder);
        foreach (var holder in Holders(TopP1PantokratorState.MissileNumber(set)))
        {
            holder.RemoveStatus(InLineStatuses[set - 1]);
            helpers?.Next(new Placement(OmegaSpot, 0f))?.Cast(Actions.GuidedMissileKyrios, holder);
        }
    }

    private List<SimCharacter> Holders(int number)
        => state.WithNumber(number).Select(role => party.Get(role)).OfType<SimCharacter>().Where(member => member.IsAlive()).ToList();

    private void MarkWaveCannons(IReadOnlyList<PartyRole> targets)
    {
        foreach (var role in targets)
            if (party.Get(role) is { } member && member.IsAlive()) member.AttachLockonVfx(LockonId.WaveCannonKyrios);
    }

    private void FireWaveCannons(IReadOnlyList<PartyRole> targets)
    {
        foreach (var role in targets)
            if (party.Get(role) is { } member && member.IsAlive())
                helpers?.Next(new Placement(OmegaSpot, 0f))?.Cast(Actions.WaveCannonKyrios, member);
    }

    // UNVERIFIED that the two furthest are the targets: in every pull the tanks stand furthest.
    private void FireDiffuseWaveCannons()
    {
        var furthest = party.ActiveMembers().Where(member => member.IsAlive())
                            .OrderByDescending(member => Vector3.DistanceSquared(member.Position, OmegaSpot))
                            .Take(2).ToList();
        foreach (var target in furthest)
            helpers?.Next(new Placement(OmegaSpot, 0f))?.Cast(Actions.DiffuseWaveCannonKyrios, target);
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s ? new TopP1PantokratorAiReplayStateMessage(
            s.InLine.List, (int)MathF.Round(s.FirstFlameThrower / TopP1PantokratorState.FlameThrowerStep), s.Spin == PantokratorSpin.Clockwise)
        : null;

    public byte[]? BuildSpawnTemplate(uint baseId, uint nameId, uint maxHp) => TopHelpers.SpawnTemplate(baseId);

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not TopP1PantokratorAiReplayStateMessage msg) return null;
        if (TopP1PantokratorState.FromNetworkReplay(replayWorld.Party, msg.InLine, msg.FirstFlameThrowerStep, msg.Clockwise) is not { } shadowState)
            return null;
        ((IScenarioAi<TopP1PantokratorState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }
}
