using Kodimans.Core.Domain;
using Kodimans.Core.Networking;

namespace Kodimans.SecurityTests;

/// <summary>
/// Schreibschutz vor der Schreibaktion: Der Gerätespeicher prüft Ziel und Eingaben, bevor
/// eine temporäre Datei entsteht. Bei einem abgelehnten Ziel bleibt keine Datei zurück.
/// </summary>
public sealed class WriteGuardTests
{
    private static KodiDevice Device(string host = "127.0.0.1", int port = 8080) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Wohnzimmer",
        Host = host,
        Port = port,
        Transport = KodiTransport.Http,
        Source = DeviceSource.Manual,
    };

    [Fact]
    public async Task SchreibenAufVerzeichnisWirdVorDemSchreibenAbgelehnt()
    {
        using var temp = new TemporaryDirectory();
        var devicesPath = temp.Combine("devices.json");
        Directory.CreateDirectory(devicesPath);
        var store = new DeviceStore(devicesPath);

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([Device()]));

        Assert.True(Directory.Exists(devicesPath));
        Assert.Empty(Directory.GetFiles(temp.Path, ".devices-*.tmp"));
    }

    [Fact]
    public async Task DoppelterEndpunktVerhindertSchreiben()
    {
        using var temp = new TemporaryDirectory();
        var devicesPath = temp.Combine("devices.json");
        var store = new DeviceStore(devicesPath);

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([Device(), Device()]));

        Assert.False(File.Exists(devicesPath));
        Assert.Empty(Directory.GetFiles(temp.Path, ".devices-*.tmp"));
    }

    [Fact]
    public async Task UngueltigerHostVerhindertSchreiben()
    {
        using var temp = new TemporaryDirectory();
        var devicesPath = temp.Combine("devices.json");
        var store = new DeviceStore(devicesPath);

        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync([Device(host: "http://evil/path")]));

        Assert.False(File.Exists(devicesPath));
    }
}
