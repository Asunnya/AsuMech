using AsuMech.Windows.Asu;

namespace AsuMech.Tests.Windows.Asu;

public class ReportLogTests
{
    [Test]
    public void NamesFoldersAndNetworkLinesNeverReachTheReport()
    {
        var log = ReportLog.Tail(
        [
            "20:00:00.000 [Multiplayer] Some Friend (OffTank) is reporting in again.",
            "20:00:00.100 [RelayClient] Connected to wss://relay.example/session/ABCDEF.",
            @"20:00:00.200 [PullRecorder] recording FRU (1238) to C:\Users\Jane Doe\AppData\x.csv",
            "20:00:00.300 [PullRecorder] stopped: 3 rows in /home/jane/x.csv",
            "20:00:00.400 [SimCharacter] AddStatus: Aria Test gets status 1",
        ], "Aria Test");

        Assert.That(log, Is.EqualTo(string.Join('\n',
            @"20:00:00.200 [PullRecorder] recording FRU (1238) to C:\Users\~\AppData\x.csv",
            "20:00:00.300 [PullRecorder] stopped: 3 rows in /home/~/x.csv",
            "20:00:00.400 [SimCharacter] AddStatus: (player) gets status 1")));
    }

    [Test]
    public void ALongLogKeepsItsNewestLines()
    {
        var lines = Enumerable.Range(0, 5000).Select(i => $"line {i} {new string('x', 40)}").ToList();
        var log = ReportLog.Tail(lines, null);

        Assert.That(log, Has.Length.LessThanOrEqualTo(ReportLog.MaxChars));
        Assert.That(log, Does.EndWith(lines[^1]));
        Assert.That(log, Does.Not.Contain("line 0 "));
    }

    [Test]
    public void AnEmptyLogIsAnEmptyText() => Assert.That(ReportLog.Tail([], null), Is.Empty);
}
