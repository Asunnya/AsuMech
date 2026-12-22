using System;
using System.Linq;
using System.Numerics;
using AsuMech.Core.Game.Ai;
using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;
using static AsuMech.Scenarios.Fru.FruCyclonicBreakDance;

namespace AsuMech.Scenarios.Fru.P1UtopianSky;

public sealed class FruP1UtopianSkyAi(string name, string group, PartyRole[] spreadsCloseOnTheSafeLine) : IScenarioAi<FruP1UtopianSkyState>
{
    public static FruP1UtopianSkyAi LesBin => new("NA · LesBin", "NA", [PartyRole.MainTank, PartyRole.OffTank]);
    public static FruP1UtopianSkyAi Lpdu => new("EU · LPDU", "EU", [PartyRole.RegenHealer, PartyRole.ShieldHealer]);

    public string Name => name;
    public string Group => group;

    private static readonly float[] CheckDegrees = [0f, 41f, 270f, 180f, 225f, 135f, 315f, 90f];
    private static readonly float[] CheckRadius = [18.5f, 17.3f, 17f, 17f, 17f, 17f, 17f, 17f];
    private const float LineEndRadius = 19f;
    private const float CloseLineEndRadius = 13f;
    private const float StackLineEndRadius = 14f;
    private const float FlankDegrees = 17f;
    private const float StepInRadius = 6f;

    private FruP1UtopianSkyState state = null!;

    public void Run(FruP1UtopianSkyState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        Dance(ai, 10.05f, state.CyclonicFire);
        ai.Move(27f, () => ByRole(CheckImage), arrivalTime: 33f);
        ai.Move(37.1f, () => ByRole(role => SeesRaisedBlade(role) ? StepIn(role) : null));
        ai.Move(37.9f, () => ByRole(role => FacesRaisedBlade(role) ? StepIn(role) : null));
        ai.Move(39.8f, () => ByRole(SafeLineEnd), arrivalTime: 44.3f);
    }

    private static Vector3 CheckImage(PartyRole role) => Point(CheckDegrees[(int)role], CheckRadius[(int)role]);

    private static Vector3 StepIn(PartyRole role) => Point(CheckDegrees[(int)role], StepInRadius);

    private static int CheckedOctant(PartyRole role) => (int)MathF.Round(CheckDegrees[(int)role] / 45f) % 8;

    private bool SeesRaisedBlade(PartyRole role) => state.ActiveImages.Contains(CheckedOctant(role));

    private bool FacesRaisedBlade(PartyRole role) => state.ActiveImages.Contains((CheckedOctant(role) + 4) % 8);

    private static bool LightPartyOne(PartyRole role) => ((int)role & 1) == 0;

    private float LightPartyOneEndDegrees => state.SafeAxis switch
    {
        0 => 0f,
        1 => 225f,
        2 => 270f,
        _ => 315f,
    };

    private Vector3 SafeLineEnd(PartyRole role)
    {
        var end = LightPartyOneEndDegrees + (LightPartyOne(role) ? 0f : 180f);
        if (state.UtopianFire) return Point(end, StackLineEndRadius);
        if (spreadsCloseOnTheSafeLine.Contains(role)) return Point(end, CloseLineEndRadius);
        return role switch
        {
            PartyRole.MainTank or PartyRole.OffTank or PartyRole.RegenHealer or PartyRole.ShieldHealer => Point(end, LineEndRadius),
            PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => Point(end + FlankDegrees, LineEndRadius),
            _ => Point(end - FlankDegrees, LineEndRadius),
        };
    }
}
