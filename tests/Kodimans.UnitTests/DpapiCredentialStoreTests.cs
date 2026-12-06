using System.Text;
using Kodimans.Infrastructure.Security;

namespace Kodimans.UnitTests;

public sealed class DpapiCredentialStoreTests
{
    private const string Schluessel = "cred-test01";
    private const string Geheimnis = "S3hr-geheim!";

    [Fact]
    public async Task GeheimnisWirdVerschluesseltGespeichertUndWiederGelesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));

        await store.StoreAsync(Schluessel, Geheimnis);

        Assert.Equal(Geheimnis, await store.RetrieveAsync(Schluessel));
        Assert.Equal(new[] { Schluessel }, await store.ListKeysAsync());
    }

    [Fact]
    public async Task DateiEnthaeltKeinenKlartext()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));
        await store.StoreAsync(Schluessel, Geheimnis);

        var datei = Path.Combine(store.DirectoryPath, Schluessel + DpapiCredentialStore.FileExtension);
        var inhalt = await File.ReadAllBytesAsync(datei);
        var klartext = Encoding.UTF8.GetBytes(Geheimnis);

        Assert.True(inhalt.Length > 0);
        Assert.False(EnthaeltFolge(inhalt, klartext));
    }

    [Fact]
    public async Task SpeichernUeberschreibtVorhandenenEintrag()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));

        await store.StoreAsync(Schluessel, "erster Wert");
        await store.StoreAsync(Schluessel, "zweiter Wert");

        Assert.Equal("zweiter Wert", await store.RetrieveAsync(Schluessel));
        Assert.Single(Directory.GetFiles(store.DirectoryPath));
    }

    [Fact]
    public async Task EntfernenMeldetObEintragVorhandenWar()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));
        await store.StoreAsync(Schluessel, Geheimnis);

        Assert.True(await store.RemoveAsync(Schluessel));
        Assert.False(await store.RemoveAsync(Schluessel));
        Assert.Null(await store.RetrieveAsync(Schluessel));
        Assert.Empty(await store.ListKeysAsync());
    }

    [Fact]
    public async Task UnbelegterSchluesselLiefertNichts()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));

        Assert.Null(await store.RetrieveAsync(Schluessel));
        Assert.Empty(await store.ListKeysAsync());
    }

    [Fact]
    public async Task SchluesselWerdenSortiertAufgelistet()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));

        await store.StoreAsync("cred-c", "1");
        await store.StoreAsync("cred-a", "2");
        await store.StoreAsync("cred-b", "3");

        Assert.Equal(new[] { "cred-a", "cred-b", "cred-c" }, await store.ListKeysAsync());
    }

    [Fact]
    public async Task AblageverzeichnisWirdBeiBedarfAngelegt()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine(Path.Combine("unterordner", "credentials")));

        await store.StoreAsync(Schluessel, Geheimnis);

        Assert.True(Directory.Exists(store.DirectoryPath));
        Assert.Equal(Geheimnis, await store.RetrieveAsync(Schluessel));
    }

    [Fact]
    public void LeererAblagepfadWirdAbgewiesen()
    {
        Assert.Throws<ArgumentException>(() => new DpapiCredentialStore(" "));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("cred/1")]
    [InlineData("..")]
    [InlineData("cred 1")]
    public async Task UngueltigeSchluesselWerdenAbgewiesen(string key)
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));

        await Assert.ThrowsAsync<ArgumentException>(() => store.StoreAsync(key, Geheimnis));
        await Assert.ThrowsAsync<ArgumentException>(() => store.RetrieveAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => store.RemoveAsync(key));
    }

    [Fact]
    public async Task UngueltigesGeheimnisWirdAbgewiesen()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));

        await Assert.ThrowsAsync<ArgumentException>(() => store.StoreAsync(Schluessel, string.Empty));
        await Assert.ThrowsAsync<ArgumentNullException>(() => store.StoreAsync(Schluessel, null!));
        await Assert.ThrowsAsync<ArgumentException>(
            () => store.StoreAsync(Schluessel, new string('x', DpapiCredentialStore.MaximumSecretLength + 1)));
    }

    [Fact]
    public async Task BeschaedigterEintragWirdAlsFehlerGemeldet()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));
        Directory.CreateDirectory(store.DirectoryPath);
        await File.WriteAllBytesAsync(Eintragspfad(store), [1, 2, 3, 4, 5, 6, 7, 8]);

        await Assert.ThrowsAsync<InvalidDataException>(() => store.RetrieveAsync(Schluessel));
    }

    [Fact]
    public async Task LeererEintragWirdAlsFehlerGemeldet()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));
        Directory.CreateDirectory(store.DirectoryPath);
        await File.WriteAllBytesAsync(Eintragspfad(store), []);

        await Assert.ThrowsAsync<InvalidDataException>(() => store.RetrieveAsync(Schluessel));
    }

    [Fact]
    public async Task FremderEintragWirdBeimAuflistenIgnoriert()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));
        await store.StoreAsync("cred-gut", "wert");
        Directory.CreateDirectory(store.DirectoryPath);
        await File.WriteAllTextAsync(Path.Combine(store.DirectoryPath, "fremd datei.cred"), "x");

        Assert.Equal(new[] { "cred-gut" }, await store.ListKeysAsync());
    }

    private static string Eintragspfad(DpapiCredentialStore store) =>
        Path.Combine(store.DirectoryPath, Schluessel + DpapiCredentialStore.FileExtension);

    private static bool EnthaeltFolge(byte[] haystack, byte[] needle)
    {
        if (needle.Length == 0)
        {
            return true;
        }

        for (var start = 0; start + needle.Length <= haystack.Length; start++)
        {
            var treffer = true;
            for (var offset = 0; offset < needle.Length; offset++)
            {
                if (haystack[start + offset] == needle[offset])
                {
                    continue;
                }

                treffer = false;
                break;
            }

            if (treffer)
            {
                return true;
            }
        }

        return false;
    }
}
