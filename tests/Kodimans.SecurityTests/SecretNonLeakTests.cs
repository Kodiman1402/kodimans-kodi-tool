using System.Text;
using Kodimans.Core.Domain;
using Kodimans.Core.Networking;
using Kodimans.Infrastructure.Security;

namespace Kodimans.SecurityTests;

/// <summary>
/// Geheimnis-Scan: Zugangsdaten verlassen den Prozess nie im Klartext. DPAPI speichert nur
/// ein verschlüsseltes Blob, die Gerätedatei enthält ausschließlich einen Verweis und
/// unbekannte Geheimnisfelder werden abgelehnt.
/// </summary>
public sealed class SecretNonLeakTests
{
    private const string Key = "cred-sec01";
    private const string Secret = "S3hr-Geheim-4711!";

    [Fact]
    public async Task DpapiDateiEnthaeltKeinenKlartext()
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));
        await store.StoreAsync(Key, Secret);

        var file = Path.Combine(store.DirectoryPath, Key + DpapiCredentialStore.FileExtension);
        var bytes = await File.ReadAllBytesAsync(file);

        Assert.True(bytes.Length > 0);
        Assert.DoesNotContain(Secret, Encoding.UTF8.GetString(bytes));
        Assert.False(Contains(bytes, Encoding.UTF8.GetBytes(Secret)));
        Assert.Equal(Secret, await store.RetrieveAsync(Key));
    }

    [Theory]
    [InlineData("..")]
    [InlineData("cred/1")]
    [InlineData("cred 1")]
    public async Task DpapiSchluesselMitPfadanteilWirdAbgewiesen(string key)
    {
        using var temp = new TemporaryDirectory();
        var store = new DpapiCredentialStore(temp.Combine("credentials"));

        await Assert.ThrowsAsync<ArgumentException>(() => store.StoreAsync(key, Secret));
    }

    [Fact]
    public async Task GeraetedateiEnthaeltKeineZugangsdaten()
    {
        using var temp = new TemporaryDirectory();
        var devicesPath = temp.Combine("devices.json");
        var store = new DeviceStore(devicesPath);
        var device = new KodiDevice
        {
            Id = Guid.NewGuid(),
            Name = "Wohnzimmer",
            Host = "127.0.0.1",
            Port = 8080,
            Transport = KodiTransport.Http,
            Source = DeviceSource.Manual,
            UserName = "kodi",
            CredentialKey = Key,
        };

        await store.SaveAsync([device]);
        var text = await File.ReadAllTextAsync(devicesPath);

        Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwort", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Secret, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GeraetedateiMitGeheimnisfeldWirdAbgelehnt()
    {
        using var temp = new TemporaryDirectory();
        var devicesPath = temp.Combine("devices.json");
        await File.WriteAllTextAsync(devicesPath,
            "{\"version\":1,\"devices\":[{\"id\":\"" + Guid.NewGuid() +
            "\",\"name\":\"X\",\"host\":\"127.0.0.1\",\"port\":8080,\"transport\":\"http\",\"source\":\"Manual\"," +
            "\"password\":\"geheim\"}]}");
        var store = new DeviceStore(devicesPath);

        await Assert.ThrowsAsync<InvalidDataException>(() => store.LoadAsync());
    }

    private static bool Contains(byte[] haystack, byte[] needle)
    {
        if (needle.Length == 0)
        {
            return true;
        }

        for (var start = 0; start + needle.Length <= haystack.Length; start++)
        {
            var hit = true;
            for (var offset = 0; offset < needle.Length; offset++)
            {
                if (haystack[start + offset] != needle[offset])
                {
                    hit = false;
                    break;
                }
            }

            if (hit)
            {
                return true;
            }
        }

        return false;
    }
}
