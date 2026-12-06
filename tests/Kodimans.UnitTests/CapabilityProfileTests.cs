using Kodimans.Core.Domain;

namespace Kodimans.UnitTests;

public sealed class CapabilityProfileTests
{
    [Fact]
    public void LeeresProfilMeldetAlleFaehigkeitenAlsFehlend()
    {
        var profil = CapabilityProfile.Empty;

        Assert.Equal(KodiCapability.None, profil.Granted);
        Assert.False(profil.Has(KodiCapability.Reachable));
        Assert.False(profil.Has(KodiCapability.None));
        Assert.Equal(CapabilityProfile.AllCapabilities.Count, profil.Missing.Count);
        Assert.Contains(KodiCapability.JsonRpc, profil.Missing);
    }

    [Fact]
    public void GewaehrteFaehigkeitIstVorhandenUndVerliertIhrenGrund()
    {
        var profil = CapabilityProfile.Empty.Without(KodiCapability.JsonRpc, "nicht erreichbar");
        Assert.Equal("nicht erreichbar", profil.ReasonFor(KodiCapability.JsonRpc));

        var wieder = profil.With(KodiCapability.JsonRpc);

        Assert.True(wieder.Has(KodiCapability.JsonRpc));
        Assert.Null(wieder.ReasonFor(KodiCapability.JsonRpc));
        Assert.DoesNotContain(KodiCapability.JsonRpc, wieder.Missing);
    }

    [Fact]
    public void OhneSetztFaehigkeitZurueckUndHaeltBegruendung()
    {
        var profil = CapabilityProfile.Empty
            .With(KodiCapability.JsonRpc)
            .Without(KodiCapability.JsonRpc, "Anmeldung abgelehnt");

        Assert.False(profil.Has(KodiCapability.JsonRpc));
        Assert.Equal("Anmeldung abgelehnt", profil.ReasonFor(KodiCapability.JsonRpc));
        Assert.Contains(KodiCapability.JsonRpc, profil.Missing);
        Assert.Null(profil.ReasonFor(KodiCapability.WebSocket));
    }

    [Fact]
    public void HasPrueftAlleBitsEinerKombination()
    {
        var profil = CapabilityProfile.Empty.With(KodiCapability.JsonRpc);

        Assert.False(profil.Has(KodiCapability.JsonRpc | KodiCapability.PlaybackControl));

        var beide = profil.With(KodiCapability.PlaybackControl);

        Assert.True(beide.Has(KodiCapability.JsonRpc | KodiCapability.PlaybackControl));
    }

    [Fact]
    public void AllCapabilitiesEnthaeltJedesEinzelbitGenauEinmal()
    {
        var kombiniert = KodiCapability.None;
        var gesehen = new HashSet<KodiCapability>();

        foreach (var faehigkeit in CapabilityProfile.AllCapabilities)
        {
            Assert.True(gesehen.Add(faehigkeit), $"{faehigkeit} ist mehrfach aufgeführt.");
            Assert.NotEqual(KodiCapability.None, faehigkeit);
            kombiniert |= faehigkeit;
        }

        Assert.Equal((KodiCapability)((1 << 15) - 1), kombiniert);
    }
}
