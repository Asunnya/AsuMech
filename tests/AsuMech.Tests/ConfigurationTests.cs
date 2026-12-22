using AsuMech.Multiplayer;
using AsuMech.Network;

namespace AsuMech.Tests;

public class ConfigurationTests
{
    [Test]
    public void PasswordSavedBeforeOriginsBindsToTheSavedRelay()
    {
        var config = new Configuration { RelayServerUrl = "relay.example.com", RelayAccessToken = "secret" };
        Assert.That(config.TokenForRelay("relay.example.com"), Is.EqualTo("secret"));
        Assert.That(config.RelayTokenOrigin, Is.EqualTo("wss://relay.example.com:443"));
    }

    [TestCase("wss://relay.example.com/path", "secret")]
    [TestCase("other.example.com", "")]
    [TestCase("relay.example.com:8443", "")]
    [TestCase("ws://relay.example.com:443", "")]
    [TestCase("not a url ::", "")]
    public void SavedPasswordOnlyReturnedForTheRelayItWasEnteredFor(string url, string expected)
    {
        var config = new Configuration { RelayServerUrl = "relay.example.com", RelayAccessToken = "secret" };
        Assert.That(config.TokenForRelay(url), Is.EqualTo(expected));
    }

    [Test]
    public void EachBuiltInServerGetsOnlyItsOwnPassword()
    {
        var config = new Configuration();
        Assert.That(config.TokenForRelay(DefaultRelay.Everscloset.Url), Is.EqualTo(""));
        Assert.That(config.TokenForRelay(DefaultRelay.AsuMech.Url), Is.EqualTo(DefaultRecordingsRelay.Token));
        Assert.That(config.TokenForRelay("relay.example.com"), Is.EqualTo(""));
    }

    [TestCase("stale-password")]
    [TestCase("")]
    public void SavedPasswordIsNeverSentToABuiltInServer(string saved)
    {
        foreach (var builtIn in DefaultRelay.All)
        {
            var config = new Configuration { RelayAccessToken = saved, RelayTokenOrigin = Configuration.OriginOf(builtIn.Url) };
            Assert.That(config.TokenForRelay(builtIn.Url), Is.EqualTo(builtIn.Token), builtIn.Name);
            Assert.That(config.TokenForRelay(builtIn.Address), Is.EqualTo(builtIn.Token), $"{builtIn.Name}: the address typed as a custom server");
        }
    }

    [Test]
    public void ActiveServerFollowsTheChoice()
    {
        var config = new Configuration { RelayServerUrl = " relay.example.com " };
        Assert.That(config.ActiveRelayUrl(), Is.EqualTo(DefaultRelay.Everscloset.Url), "the default");
        config.BuiltInRelay = BuiltInRelayChoice.AsuMech;
        Assert.That(config.ActiveRelayUrl(), Is.EqualTo(DefaultRelay.AsuMech.Url));
        config.UseCustomRelay = true;
        Assert.That(config.ActiveRelayUrl(), Is.EqualTo("relay.example.com"));
        config.UseCustomRelay = false;
        Assert.That(config.ActiveRelayUrl(), Is.EqualTo(DefaultRelay.AsuMech.Url), "the built-in pick survives a custom detour");
    }

    [Test]
    public void ConfigSavedBeforeTheChoiceLandsOnTheDefaultUnlessCustom()
    {
        var builtIn = Newtonsoft.Json.JsonConvert.DeserializeObject<Configuration>("""{ "RelayServerUrl": "relay.example.com" }""")!;
        Assert.That(builtIn.ActiveRelayUrl(), Is.EqualTo(DefaultRelay.Everscloset.Url));
        var custom = Newtonsoft.Json.JsonConvert.DeserializeObject<Configuration>("""{ "RelayServerUrl": "relay.example.com", "UseCustomRelay": true }""")!;
        Assert.That(custom.ActiveRelayUrl(), Is.EqualTo("relay.example.com"));
    }

    [Test]
    public void PerInstallCredentialIsStable()
    {
        var config = new Configuration();
        var first = config.EnsurePeerSecret();
        Assert.That(RelayWire.IsValidSecret(first));
        Assert.That(config.EnsurePeerSecret(), Is.EqualTo(first));
    }

    [Test]
    public void InvalidSavedCredentialIsReplaced()
    {
        var config = new Configuration { PeerSecret = "tampered" };
        Assert.That(RelayWire.IsValidSecret(config.EnsurePeerSecret()));
        Assert.That(config.PeerSecret, Is.Not.EqualTo("tampered"));
    }

    [Test]
    public void RecordingsGoToTheBuiltInServerUnlessOverridden()
    {
        var config = new Configuration();
        Assert.That(config.RecordingsDestination(), Is.EqualTo((DefaultRecordingsRelay.Url, DefaultRecordingsRelay.Token.Length > 0 ? DefaultRecordingsRelay.Token : null)));
        config.RecordingsRelayUrl = " wss://mine.example ";
        Assert.That(config.RecordingsDestination(), Is.EqualTo(("wss://mine.example", (string?)null)), "an own server without a password");
        config.RecordingsRelayToken = "pw";
        Assert.That(config.RecordingsDestination(), Is.EqualTo(("wss://mine.example", (string?)"pw")));
    }

    [Test]
    public void MinimizeWhenFightStartsIsOffForNewAndOlderConfigs()
    {
        Assert.That(new Configuration().MinimizeWhenFightStarts, Is.False);
        var older = Newtonsoft.Json.JsonConvert.DeserializeObject<Configuration>("""{ "AutoCollapseWhileRunning": true }""")!;
        Assert.That(older.MinimizeWhenFightStarts, Is.False);
        var saved = Newtonsoft.Json.JsonConvert.SerializeObject(new Configuration { MinimizeWhenFightStarts = true });
        Assert.That(Newtonsoft.Json.JsonConvert.DeserializeObject<Configuration>(saved)!.MinimizeWhenFightStarts, Is.True);
    }

    [Test]
    public void DutyCommencedShowsForNewAndOlderConfigs()
    {
        Assert.That(new Configuration().HideDutyCommenced, Is.False);
        Assert.That(Newtonsoft.Json.JsonConvert.DeserializeObject<Configuration>("""{ "SuppressBgm": true }""")!.HideDutyCommenced, Is.False);
    }
}
