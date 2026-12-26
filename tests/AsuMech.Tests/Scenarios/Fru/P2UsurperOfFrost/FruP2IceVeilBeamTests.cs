using System.Numerics;
using AsuMech.Core.SimObjects;
using AsuMech.Scenarios.Fru.P2UsurperOfFrost;
using static AsuMech.Scenarios.Fru.FruConstants;
using static AsuMech.Scenarios.Fru.P2UsurperOfFrost.FruP2UsurperOfFrostState;
using static AsuMech.Tests.FruP2Tab;

namespace AsuMech.Tests;

public class FruP2IceVeilBeamTests
{
    private static readonly (int, int) Gaia = (0, 10);
    private static readonly (int, int) Veil = (0, 0);

    [Test]
    public void EachSidesNorthCrystalFeedsItsSouthOneAndBothFeedGaiaUntilSheLeaps()
    {
        List<((int, int) From, (int, int) To, ushort Id)>? channelling = null, afterTheLeap = null;
        var run = ScenarioRun.Execute(typeof(FruP2UsurperOfFrostScenario), 0, 1, new ScenarioRunOptions
        {
            Overrides = o => TabIceVeil(o),
            Probe = p =>
            {
                if (p.Crossed(IceVeilRolls.IcecrusherAt - 0.2f)) channelling = Beams(p);
                if (p.Crossed(IceVeilRolls.IcecrusherAt + 0.1f)) afterTheLeap = Beams(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(channelling, Is.EquivalentTo(new[]
        {
            (Gaia, Veil, TetherId.GaiaToVeil),
            ((6, -6), (6, 6), TetherId.DarknessChannel),
            ((6, 6), Gaia, TetherId.DarknessChannel),
            ((-6, -6), (-6, 6), TetherId.DarknessChannel),
            ((-6, 6), Gaia, TetherId.DarknessChannel),
        }));
        Assert.That(afterTheLeap, Is.Empty);
    }

    private static List<((int, int) From, (int, int) To, ushort Id)> Beams(ScenarioProbe p)
        => [.. p.World.Children.OfType<SimTether>().Where(t => t.IsActive && t.A is not null && t.B is not null)
            .Select(t => (Spot(t.A!.Position), Spot(t.B!.Position), t.TetherId))];

    private static (int, int) Spot(Vector3 at) => ((int)MathF.Round(at.X), (int)MathF.Round(at.Z));
}
