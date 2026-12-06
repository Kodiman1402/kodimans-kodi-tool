using Kodimans.Core.Domain;

namespace Kodimans.UnitTests;

public sealed class KodiDeviceTests
{
    private static KodiDevice Erzeuge(KodiTransport transport = KodiTransport.Http, string? userName = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Wohnzimmer",
        Host = "192.0.2.20",
        Port = 8080,
        Transport = transport,
        UserName = userName,
    };

    [Fact]
    public void JsonRpcEndpunktWirdAusTransportHostUndPortGebildet()
    {
        Assert.Equal("http://192.0.2.20:8080/jsonrpc", Erzeuge().JsonRpcUri.AbsoluteUri);
        Assert.Equal("https://192.0.2.20:8080/jsonrpc", Erzeuge(KodiTransport.Https).JsonRpcUri.AbsoluteUri);
    }

    [Fact]
    public void WebSocketEndpunktNutztWsBzwWss()
    {
        Assert.Equal("ws://192.0.2.20:8080/jsonrpc", Erzeuge().WebSocketUri.AbsoluteUri);
        Assert.Equal("wss://192.0.2.20:8080/jsonrpc", Erzeuge(KodiTransport.Https).WebSocketUri.AbsoluteUri);
    }

    [Fact]
    public void StandardPortIst8080UndStandardTransportIstHttp()
    {
        var geraet = new KodiDevice { Id = Guid.NewGuid(), Name = "Kodi", Host = "kodi.local" };

        Assert.Equal(8080, geraet.Port);
        Assert.Equal(KodiTransport.Http, geraet.Transport);
        Assert.Equal(DeviceSource.Manual, geraet.Source);
        Assert.Equal(KodiVersion.Zero, geraet.Version);
        Assert.Equal(CapabilityProfile.Empty, geraet.Capabilities);
        Assert.Null(geraet.LastSeenUtc);
    }

    [Fact]
    public void AnzeigenameFaelltAufHostUndPortZurueck()
    {
        var ohneNamen = new KodiDevice { Id = Guid.NewGuid(), Name = "   ", Host = "kodi.local", Port = 9090 };

        Assert.Equal("Wohnzimmer", Erzeuge().DisplayName);
        Assert.Equal("kodi.local:9090", ohneNamen.DisplayName);
    }

    [Fact]
    public void UnverschluesselteAnmeldungWirdErkannt()
    {
        Assert.True(Erzeuge(KodiTransport.Http, "kodiman").HasInsecureCredentials);
        Assert.False(Erzeuge(KodiTransport.Https, "kodiman").HasInsecureCredentials);
        Assert.False(Erzeuge(KodiTransport.Http).HasInsecureCredentials);
    }

    [Fact]
    public void ModellHaeltKeinGeheimnis()
    {
        var verdaechtig = typeof(KodiDevice).GetProperties()
            .Where(property => property.Name.Contains("Password", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Secret", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Passwort", StringComparison.OrdinalIgnoreCase))
            .Select(property => property.Name)
            .ToArray();

        Assert.Empty(verdaechtig);
    }
}
