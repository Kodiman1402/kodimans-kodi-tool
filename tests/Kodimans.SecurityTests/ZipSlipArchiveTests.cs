using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kodimans.Core.Backup;

namespace Kodimans.SecurityTests;

/// <summary>
/// Der userdata-Verifier liest ohne Extraktion. Ein Archiv, dessen Manifest einen Pfad
/// außerhalb von <c>userdata/</c> trägt (Zip-Slip), wird als ungültig verworfen, bevor
/// irgendetwas auf das Dateisystem gelangen kann.
/// </summary>
public sealed class ZipSlipArchiveTests
{
    private static readonly byte[] s_content = Encoding.UTF8.GetBytes("beweis");

    private static string Sha256Hex(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    private static MemoryStream BuildArchive(string manifestPath, string entryName, byte[] content)
    {
        var manifest = new
        {
            FormatVersion = BackupManifestValidator.SupportedFormatVersion,
            Entries = new[]
            {
                new
                {
                    Path = manifestPath,
                    SizeBytes = (long)content.Length,
                    Sha256 = Sha256Hex(content),
                    TimestampUtc = "2026-01-01T00:00:00Z",
                },
            },
        };
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest);
        var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using (var stream = zip.CreateEntry(UserDataBackupWriter.ManifestEntryName).Open())
            {
                stream.Write(manifestBytes);
            }

            using (var stream = zip.CreateEntry(entryName).Open())
            {
                stream.Write(content);
            }
        }

        buffer.Position = 0;
        return buffer;
    }

    [Fact]
    public async Task GueltigesArchivWirdVerifiziert()
    {
        using var archive = BuildArchive("userdata/test.txt", "userdata/test.txt", s_content);

        var result = await new UserDataBackupVerifier().VerifyAsync(archive);

        Assert.Equal(UserDataBackupVerificationState.Verified, result.State);
        Assert.Equal(1, result.FilesVerified);
    }

    [Theory]
    [InlineData("userdata/../evil.txt", "userdata/../evil.txt")]
    [InlineData("../../evil.txt", "../../evil.txt")]
    [InlineData("C:/evil.txt", "C:/evil.txt")]
    [InlineData("userdata\\evil.txt", "userdata\\evil.txt")]
    public async Task ZipSlipWirdOhneExtraktionAbgelehnt(string manifestPath, string entryName)
    {
        using var archive = BuildArchive(manifestPath, entryName, s_content);

        var result = await new UserDataBackupVerifier().VerifyAsync(archive);

        Assert.Equal(UserDataBackupVerificationState.Invalid, result.State);
        Assert.Equal(0, result.FilesVerified);
    }
}
