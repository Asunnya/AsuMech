using System.Linq;
using System.Numerics;
using AsuMech.Core.Game;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Uwu.UwuConstants;

namespace AsuMech.Scenarios.Uwu.UltimateSuppression;

public class UltimateSuppressionAi(bool lpdu = false, bool kr = false) : IScenarioAi<UltimateSuppressionState>
{
    public static UltimateSuppressionAi Lpdu => new(lpdu: true);
    public static UltimateSuppressionAi Kr => new(kr: true);

    public string Name => kr ? "KR" : lpdu ? "EU · LPDU" : "NAUR";
    public string Group => kr ? "KR" : lpdu ? "EU" : "NA";

    private static readonly int[] MeleeRangedHealersFromNorthToWest = [1, 0, 5, 4, 3, 2];

    private static readonly Placement West = new(new(-18.5f, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.W]);
    private UltimateSuppressionState state = null!;

    public void Run(UltimateSuppressionState state, SimWorld world)
    {
        this.state = state;

        var ai = new AiManager(world);

        ai.Move(5f, SuppressionStart, jitter: 0);
        ai.Move(15f, Eruptions1);
        ai.Move(18.3f, Eruptions2);
        ai.Move(18.8f, Eruptions3);
        ai.Move(21f, Eruptions4);
        ai.Move(23.25f, FeatherRain1);
        ai.Move(23.6f, MainTankFollowsGaol);
        ai.Move(25.25f, FeatherRain2);
        ai.Move(27.05f, () => AiMove.Single(((ISimPartyMember)state.PlayerLightPillar!).Role, new(6, -5)));
        ai.Move(29.3f, () => AiMove.Single(((ISimPartyMember)state.PlayerLightPillar!).Role, new(6.25f, 0)));
        ai.Move(31f, () => AiMove.All(new(6.7f, 0)));
        ai.Move(33f, () => AiMove.Single(PartyRole.MainTank, new(-5, -7.5f)));
        ai.Move(33.25f, Landslide1);
        ai.Move(35.75f, Landslide2);
        if (kr) ai.Move(39.1f, () => AiMove.All(Vector2.Zero));
        ai.Move(42f, () => AiMove.All(kr ? new(3.5f, 3.5f) : new(7, 5)));
    }

    private IAiMove SuppressionStart()
    {
        var fraction = 90 / (UltimateSuppressionState.SuppressionSpots - 1);
        var spots = (kr ? MeleeRangedHealersFromNorthToWest : state.SuppressionSpotOrder)
            .Select(x => RotateSuppresionSpot(fraction * x))
            .ToArray();

        return AiMove.Create(
            new(-5.2f, 8.1f), // MT, Chirada
            new(-5.8f, 7.6f), // OT, Suparna
            spots[0], // H1
            spots[1], // H2
            spots[2], // M1
            spots[3], // M2
            spots[4], // R1
            spots[5] // R2
            ).NaturalOrder();
    }

    private IAiMove Eruptions1()
    {
        return AiMove.Create(
            null, null, // Tanks
            new(0, 0), // H1
            new(0, 0), // H2
            new(0, 0), // M1
            new(0, 0), // M2
            new(0, 0), // R1
            new(0, 0) // R2
            ).NaturalOrder();
    }

    private IAiMove Eruptions2()
    {
        return AiMove.Create(
            null, null, // Tanks
            new(2, 2), // Light Pillar
            new(2, 2), // Mistral Song
            new(2, 2), // Mistral Song
            new(2, 2), // Eruption
            new(2, 2), // Eruption
            new(2, 2) // Gaol
            )
            .Assignments([
                PartyRole.MainTank,
                PartyRole.OffTank,
                ((ISimPartyMember)state.PlayerLightPillar!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[0]!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[1]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[0]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[1]!).Role,
                ((ISimPartyMember)state.PlayerGaol!).Role,
            ]);
    }

    private IAiMove Eruptions3()
    {
        return AiMove.Create(
            null, null, // Tanks
            new(-8, 10), // Light Pillar
            new(-8, 10), // Mistral Song
            new(-8, 10), // Mistral Song
            new(8, 8), // Eruption
            new(8, 8), // Eruption
            new(8, 8) // Gaol
            )
            .Assignments([
                PartyRole.MainTank,
                PartyRole.OffTank,
                ((ISimPartyMember)state.PlayerLightPillar!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[0]!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[1]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[0]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[1]!).Role,
                ((ISimPartyMember)state.PlayerGaol!).Role,
            ]);
    }

    private IAiMove Eruptions4()
    {
        return AiMove.Create(
            null, null, // Tanks
            null, null, null,
            new(12, -2), new(12, -2), // Eruption
            null
            )
            .Assignments([
                PartyRole.MainTank,
                PartyRole.OffTank,
                ((ISimPartyMember)state.PlayerLightPillar!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[0]!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[1]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[0]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[1]!).Role,
                ((ISimPartyMember)state.PlayerGaol!).Role,
            ]);
    }

    private IAiMove FeatherRain1()
    {
        var gaol = state.PlayerGaol!;
        var gaolPos = new Vector2(gaol.Position.X, gaol.Position.Z);

        return AiMove.Create(
            null,  // MT
            gaolPos, // OT
            new(-12, -2), // Light Pillar
            gaolPos, // Mistral Song
            gaolPos, // Mistral Song
            new(6, -5), // Eruption
            new(6, -5), // Eruption
            null // Gaol
            )
            .Assignments([
                PartyRole.MainTank,
                PartyRole.OffTank,
                ((ISimPartyMember)state.PlayerLightPillar!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[0]!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[1]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[0]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[1]!).Role,
                ((ISimPartyMember)gaol).Role,
            ]);
    }

    private IAiMove MainTankFollowsGaol()
    {
        var gaol = state.PlayerGaol!;
        return AiMove.Single(PartyRole.MainTank, new(gaol.Position.X, gaol.Position.Z));
    }

    private IAiMove FeatherRain2()
    {
        return AiMove.Create(
            new(6, 4),  // MT
            new(6, 4), // OT
            new(-4, -7), // Light Pillar
            new(6, 4), // Mistral Song
            new(6, 4), // Mistral Song
            new(6, 4), // Eruption
            new(6, 4), // Eruption
            null // Gaol
            )
            .Assignments([
                PartyRole.MainTank,
                PartyRole.OffTank,
                ((ISimPartyMember)state.PlayerLightPillar!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[0]!).Role,
                ((ISimPartyMember)state.PlayerMistralSongs[1]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[0]!).Role,
                ((ISimPartyMember)state.PlayerEruptions[1]!).Role,
                ((ISimPartyMember)state.PlayerGaol!).Role,
            ]);
    }

    private IAiMove Landslide1()
    {
        return AiMove.Create(
            null, // MT
            new(7, 5),// OT
            new(7, 5), // H1
            new(7, 5), // H2
            new(7, 5), // M1
            new(7, 5), // M2
            new(7, 5), // R1
            new(7, 5) // R2
            ).NaturalOrder();
    }

    private IAiMove Landslide2()
    {
        return AiMove.Create(
            null, // MT
            new(6.7f, 0), // OT
            new(6.7f, 0), // H1
            new(6.7f, 0), // H2
            new(6.7f, 0), // M1
            new(6.7f, 0), // M2
            new(6.7f, 0), // R1
            new(6.7f, 0) // R2
            ).NaturalOrder();
    }

    private static Vector2 RotateSuppresionSpot(float rotationDegrees)
    {
        var rot = float.DegreesToRadians(rotationDegrees);
        var placement = West.RotateAroundOrigin(rot);

        return placement.Position2;
    }
}
