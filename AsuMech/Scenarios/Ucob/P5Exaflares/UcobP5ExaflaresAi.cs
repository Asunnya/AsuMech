using System;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Ucob.P5Exaflares;

public sealed class UcobP5ExaflaresAi(bool kr = false) : IScenarioAi<UcobP5ExaflaresState>
{
    public string Name => kr ? "KR" : "Dodge";

    private const float BossHitbox = 4.2f;
    private static readonly float[] TankBearings = [-8f, 8f];
    private static readonly float[] PartyBearings = [150f, 162f, 174f, 186f, 198f, 210f];

    private AiManager ai = null!;

    public void Run(UcobP5ExaflaresState state, SimWorld world)
    {
        ai = new AiManager(world);
        ai.Move(0f, TanksNorthPartySouthOfTheBoss);
        new UcobExaflareDodge(state.Pattern, world, MoveToTheSafestLaneSpot, HoldOnTheLane).Schedule();
    }

    private static IAiMove TanksNorthPartySouthOfTheBoss()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = OnBossHitbox(TankBearings[0]);
        spots[(int)PartyRole.OffTank] = OnBossHitbox(TankBearings[1]);
        for (var i = 0; i < PartyBearings.Length; i++)
            spots[(int)PartyRole.RegenHealer + i] = OnBossHitbox(PartyBearings[i]);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static Vector2 OnBossHitbox(float bearingDegrees)
    {
        var radians = bearingDegrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians)) * BossHitbox;
    }

    private void MoveToTheSafestLaneSpot(SimCharacter bot, Vector3 to, float at) => ai.MoveNow(bot, to, UcobExaflareDodge.DodgeSpeed, at);

    private void HoldOnTheLane(SimCharacter bot, Vector3 to, float at) => ai.MoveNow(bot, to, UcobExaflareDodge.DodgeSpeed, at);
}
