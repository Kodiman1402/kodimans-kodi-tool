using Kodimans.Core.Domain;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class DeviceStoreTests
{
    private static KodiDevice Geraet(
        int index = 0,
        string name = "Wohnzimmer",
        string host = "192.0.2.20",
        int port = 8080,
        KodiTransport transport = KodiTransport.Http,
        string? userName = null,
        string? credentialKey = null,
        DeviceSource source = DeviceSource.Manual) => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Host = host,
            Port = port,
            Transport = transport,
            UserName = userName,
            CredentialKey = credentialKey,
            Source = source,
            Version = new KodiVersion(21, 3, 0),
            LastSeenUtc = DateTimeOffset.UnixEpoch,
        };

    [Fact]
    public async Task GespeicherteGeraeteWerdenUnveraendertGeladen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));
        var geraet = Geraet(userName: "kodiman", credentialKey: "cred-abc123", source: DeviceSource.Discovery,
            transport: KodiTransport.Https);

        await store.SaveAsync([geraet]);
        var geladen = await store.LoadAsync();

        var einziges = Assert.Single(geladen);
        Assert.Equal(geraet.Id, einziges.Id);
        Assert.Equal("Wohnzimmer", einziges.Name);
        Assert.Equal("192.0.2.20", einziges.Host);
        Assert.Equal(8080, einziges.Port);
        Assert.Equal(KodiTransport.Https, einziges.Transport);
        Assert.Equal("kodiman", einziges.UserName);
        Assert.Equal("cred-abc123", einziges.CredentialKey);
        Assert.Equal(DeviceSource.Discovery, einziges.Source);
    }

    [Fact]
    public async Task LaufzeitergebnisseWerdenNichtGespeichert()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await store.SaveAsync([Geraet()]);
        var geladen = await store.LoadAsync();

        var einziges = Assert.Single(geladen);
        Assert.Equal(KodiVersion.Zero, einziges.Version);
        Assert.Null(einziges.LastSeenUtc);
        Assert.False(einziges.Capabilities.Has(KodiCapability.JsonRpc));
    }

    [Fact]
    public async Task FehlendeDateiLiefertLeereListe()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("gibt-es-nicht.json"));

        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public async Task SpeichernUeberschreibtVorhandenenBestand()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await store.SaveAsync([Geraet(host: "kodi-eins.local")]);
        await store.SaveAsync([Geraet(host: "kodi-zwei.local"), Geraet(host: "kodi-drei.local")]);
        var geladen = await store.LoadAsync();

        Assert.Equal(2, geladen.Count);
        Assert.Contains(geladen, device => device.Host == "kodi-zwei.local");
        Assert.DoesNotContain(geladen, device => device.Host == "kodi-eins.local");
        Assert.Single(Directory.GetFiles(temp.Path));
    }

    [Fact]
    public async Task LeereListeWirdAlsGueltigerLeererBestandGespeichert()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await store.SaveAsync([]);

        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public async Task MehrfacheIdWirdAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));
        var erstes = Geraet(host: "kodi-eins.local");
        var zweites = Geraet(host: "kodi-zwei.local") with { Id = erstes.Id };

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([erstes, zweites]));
        Assert.False(File.Exists(temp.Combine("devices.json")));
    }

    [Fact]
    public async Task GleicherEndpunktWirdAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([Geraet(), Geraet(name: "Zweites")]));
    }

    [Fact]
    public async Task GleicherHostMitAnderemTransportIstZulaessig()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await store.SaveAsync([Geraet(), Geraet(transport: KodiTransport.Https)]);
        var geladen = await store.LoadAsync();

        Assert.Equal(2, geladen.Count);
    }

    [Fact]
    public async Task MehrAlsMaximumGeraeteWirdAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));
        var zuViele = Enumerable.Range(0, DeviceStore.MaximumDevices + 1)
            .Select(index => Geraet(host: "kodi-" + index + ".local"))
            .ToArray();

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync(zuViele));
    }

    [Fact]
    public async Task MaximumGeraeteIstNochZulaessig()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));
        var viele = Enumerable.Range(0, DeviceStore.MaximumDevices)
            .Select(index => Geraet(host: "kodi-" + index + ".local"))
            .ToArray();

        await store.SaveAsync(viele);

        Assert.Equal(DeviceStore.MaximumDevices, (await store.LoadAsync()).Count);
    }

    [Fact]
    public async Task WerteWerdenKanonisiert()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));
        var geraet = Geraet(name: "  Wohnzimmer  ", host: "KODI.Local", userName: " kodiman ");

        await store.SaveAsync([geraet]);
        var einziges = Assert.Single(await store.LoadAsync());

        Assert.Equal("Wohnzimmer", einziges.Name);
        Assert.Equal("kodi.local", einziges.Host);
        Assert.Equal("kodiman", einziges.UserName);
    }

    [Fact]
    public async Task LeererBenutzernameWirdZuNichtGesetzt()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await store.SaveAsync([Geraet(userName: "   ", credentialKey: "  ")]);
        var einziges = Assert.Single(await store.LoadAsync());

        Assert.Null(einziges.UserName);
        Assert.Null(einziges.CredentialKey);
    }

    [Theory]
    [InlineData("", 8080)]
    [InlineData("   ", 8080)]
    [InlineData("kodi.local/pfad", 8080)]
    [InlineData("kodi local", 8080)]
    [InlineData("kodi.local", 0)]
    [InlineData("kodi.local", 65536)]
    [InlineData("kodi.local", -1)]
    public async Task UngueltigerEndpunktWirdAbgewiesen(string host, int port)
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([Geraet(host: host, port: port)]));
    }

    [Fact]
    public async Task UngueltigerNameWirdAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([Geraet(name: "   ")]));
        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([Geraet(name: "Wohn\u0007zimmer")]));
        await Assert.ThrowsAsync<InvalidDataException>(
            () => store.SaveAsync([Geraet(name: new string('a', DeviceStore.MaximumNameLength + 1))]));
    }

    [Fact]
    public async Task UngueltigerZugangsdatenverweisWirdAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await Assert.ThrowsAsync<InvalidDataException>(
            () => store.SaveAsync([Geraet(userName: "kodiman", credentialKey: "kein gueltiger schluessel")]));
    }

    [Fact]
    public async Task UnbekannterTransportUndUnbekannteHerkunftWerdenAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await Assert.ThrowsAsync<InvalidDataException>(
            () => store.SaveAsync([Geraet() with { Transport = (KodiTransport)7 }]));
        await Assert.ThrowsAsync<InvalidDataException>(
            () => store.SaveAsync([Geraet() with { Source = (DeviceSource)9 }]));
    }

    [Fact]
    public async Task LeereIdWirdAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await Assert.ThrowsAsync<InvalidDataException>(
            () => store.SaveAsync([Geraet() with { Id = Guid.Empty }]));
    }

    [Fact]
    public async Task DateiEnthaeltNurVerweisAufZugangsdaten()
    {
        using var temp = new TemporaryDirectory();
        var store = new DeviceStore(temp.Combine("devices.json"));

        await store.SaveAsync([Geraet(userName: "kodiman", credentialKey: "cred-abc123")]);
        var inhalt = await File.ReadAllTextAsync(temp.Combine("devices.json"));

        Assert.Contains("cred-abc123", inhalt, StringComparison.Ordinal);
        Assert.DoesNotContain("password", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwort", inhalt, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("kein json")]
    [InlineData("{\"version\":1}")]
    [InlineData("{\"version\":2,\"devices\":[]}")]
    [InlineData("{\"version\":1,\"devices\":[],\"extra\":true}")]
    [InlineData("{\"version\":1,\"devices\":[{\"id\":\"6f9619ff-8b86-d011-b42d-00cf4fc964ff\",\"name\":\"Kodi\",\"host\":\"kodi.local\",\"port\":8080,\"transport\":\"ftp\",\"source\":\"Manual\"}]}")]
    [InlineData("{\"version\":1,\"devices\":[{\"id\":\"6f9619ff-8b86-d011-b42d-00cf4fc964ff\",\"name\":\"Kodi\",\"host\":\"kodi.local\",\"port\":\"8080\",\"transport\":\"http\",\"source\":\"Manual\"}]}")]
    [InlineData("{\"version\":1,\"devices\":[{\"id\":\"6f9619ff-8b86-d011-b42d-00cf4fc964ff\",\"name\":\"Kodi\",\"host\":\"kodi.local\",\"port\":8080,\"transport\":\"http\",\"source\":\"Unbekannt\"}]}")]
    [InlineData("{\"version\":1,\"devices\":[{\"id\":\"6f9619ff-8b86-d011-b42d-00cf4fc964ff\",\"name\":\"Kodi\",\"host\":\"kodi.local\",\"port\":8080,\"transport\":\"http\",\"source\":\"Manual\",\"password\":\"geheim\"}]}")]
    public async Task UngueltigeDateiWirdAlsFehlerGemeldet(string inhalt)
    {
        using var temp = new TemporaryDirectory();
        var pfad = temp.Combine("devices.json");
        await File.WriteAllTextAsync(pfad, inhalt);
        var store = new DeviceStore(pfad);

        await Assert.ThrowsAsync<InvalidDataException>(() => store.LoadAsync());
    }
}
