using Kodimans.Core.Security;

namespace Kodimans.UnitTests;

public sealed class CredentialKeyTests
{
    [Theory]
    [InlineData("cred-0123456789abcdef")]
    [InlineData("kodi_Wohnzimmer-1")]
    [InlineData("A")]
    public void GueltigeSchluesselWerdenAkzeptiert(string key)
    {
        Assert.True(CredentialKey.IsValid(key));
        Assert.Equal(key, CredentialKey.Validate(key));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("cred 1")]
    [InlineData("cred/1")]
    [InlineData("cred\\1")]
    [InlineData("..")]
    [InlineData("cred.1")]
    [InlineData("cr\u00e4d")]
    [InlineData("cred\n1")]
    public void UngueltigeSchluesselWerdenAbgelehnt(string? key)
    {
        Assert.False(CredentialKey.IsValid(key));
        Assert.Throws<ArgumentException>(() => CredentialKey.Validate(key));
    }

    [Fact]
    public void LaengengrenzeWirdEingehalten()
    {
        var maximum = new string('a', CredentialKey.MaximumLength);
        var zuLang = new string('a', CredentialKey.MaximumLength + 1);

        Assert.True(CredentialKey.IsValid(maximum));
        Assert.False(CredentialKey.IsValid(zuLang));
    }

    [Fact]
    public void CreateLiefertGebrauchsfertigeUnterschiedlicheSchluessel()
    {
        var erster = CredentialKey.Create();
        var zweiter = CredentialKey.Create();

        Assert.StartsWith(CredentialKey.Prefix, erster, StringComparison.Ordinal);
        Assert.True(CredentialKey.IsValid(erster));
        Assert.True(CredentialKey.IsValid(zweiter));
        Assert.NotEqual(erster, zweiter);
    }
}
