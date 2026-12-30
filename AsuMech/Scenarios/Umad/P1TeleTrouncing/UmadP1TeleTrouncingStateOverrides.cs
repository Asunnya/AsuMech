using AsuMech.Core.Game.Party;
using AsuMech.Core.SimObjects;

namespace AsuMech.Scenarios.Umad.P1TeleTrouncing;

// null/default leaves the field randomized at scenario start.
public sealed class UmadP1TeleTrouncingStateOverrides
{
    // true = DPS gets the "different" arrow pairs; false = supports do.
    public bool? DpsGetsDifferent { get; set; }
    public bool? DpsGetsConfused { get; set; }
    // The matching category's directions, in PartyRole order.
    public TelePortentDirection[]? MatchingDirections { get; set; }
    // The different category's roles in cycle order: Up+Right, Right+Down, Down+Left, Left+Up.
    public PartyRole[]? DifferentCycleRoles { get; set; }
    // Per DifferentCycleRoles slot: true = its second direction expires at 7s.
    public bool[]? DifferentPolarity { get; set; }

    public PartyRole? ConfettiStackSupport { get; set; }
    public PartyRole? ConfettiStackDps { get; set; }

    // true = AveMaria (look toward the NW statue); false = IndolentWill (look away from the NE one).
    public bool? GazeInverted { get; set; }

    // true = Flagrant Fire III actually resolves as a stack (2 points, 4 each); false = spread.
    public bool? FireIsStack { get; set; }
    // Lie: the shown stack/spread icon is the opposite of the real outcome.
    public bool? FireIsLie { get; set; }
    public PartyRole? FireStackSupport { get; set; }
    public PartyRole? FireStackDps { get; set; }

    // Lie: 2 fake line telegraphs also appear (4 total).
    public bool? ThunderIsLie { get; set; }
    // true = the diagonal runs the mirrored way (NW-SE vs NE-SW).
    public bool? ThunderOrientationFlipped { get; set; }
    // 0 = real lines at diagonal slots {0,2}; 1 = slots {1,3}.
    public int? ThunderRealOffset { get; set; }

    // The KR strat's two versions; every other strat ignores it.
    public KrLastMysteryMagic LastMysteryMagic { get; set; }

    // Debug knob for the statue props: bind them to the instance content director (the real
    // packets' EventId).
    public bool PropsBindDirector { get; set; } = true;
}
