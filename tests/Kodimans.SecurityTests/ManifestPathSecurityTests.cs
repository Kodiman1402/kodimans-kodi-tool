using Kodimans.Core.Backup;

namespace Kodimans.SecurityTests;

/// <summary>
/// Pfadgrenzen des Manifest-Validators: Zip-Slip, absolute Pfade, alternative Trenner,
/// Windows-Gerätenamen und Steuerzeichen werden ausschließlich lexikalisch abgelehnt.
/// </summary>
public sealed class ManifestPathSecurityTests
{
    private const string ValidHash = "0000000000000000000000000000000000000000000000000000000000000000";

    private static BackupManifest WithPath(string path) =>
        new(BackupManifestValidator.SupportedFormatVersion, [new BackupManifestEntry(path, 1, ValidHash)]);

    [Theory]
    [InlineData("../evil.txt")]
    [InlineData("userdata/../../evil.txt")]
    [InlineData("userdata/./evil.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("C:/Windows/win.ini")]
    [InlineData("userdata\\evil.txt")]
    [InlineData("userdata/CON")]
    [InlineData("userdata/NUL.txt")]
    [InlineData("userdata/evil.txt ")]
    [InlineData("userdata/ev:il.txt")]
    public void PfadgrenzenWerdenAbgelehnt(string path)
    {
        var result = BackupManifestValidator.Validate(WithPath(path));

        Assert.False(result.IsValid);
        Assert.Equal(ManifestValidationError.InvalidPath, result.Error);
    }

    [Fact]
    public void GueltigerRelativerPfadWirdAkzeptiert()
    {
        var result = BackupManifestValidator.Validate(WithPath("userdata/addons/plugin.video.test/addon.xml"));

        Assert.True(result.IsValid, result.Error.ToString());
    }

    [Fact]
    public void DateiDarfNichtAuchElternverzeichnisEinesAnderenEintragsSein()
    {
        var manifest = new BackupManifest(
            BackupManifestValidator.SupportedFormatVersion,
            [
                new BackupManifestEntry("userdata/a", 1, ValidHash),
                new BackupManifestEntry("userdata/a/b", 1, ValidHash),
            ]);

        var result = BackupManifestValidator.Validate(manifest);

        Assert.Equal(ManifestValidationError.ConflictingPath, result.Error);
    }
}
