using Kodimans.LocalAccess;

namespace Kodimans.SecurityTests;

/// <summary>
/// Die XML-Parser der lokalen Analyse verbieten DTD- und Entitätsverarbeitung
/// (<c>DtdProcessing.Prohibit</c>, <c>XmlResolver = null</c>). Ein Manifest mit DOCTYPE
/// wird deshalb verworfen, statt eine externe Entität aufzulösen.
/// </summary>
public sealed class XmlDtdProhibitionTests
{
    private const string ValidManifest =
        "<?xml version=\"1.0\"?><addon id=\"plugin.good\" version=\"1.0.0\" name=\"Gut\">" +
        "<requires><import addon=\"xbmc.python\" version=\"3.0.0\"/></requires></addon>";

    private const string EntityManifest =
        "<?xml version=\"1.0\"?>" +
        "<!DOCTYPE addon [<!ENTITY xxe SYSTEM \"file:///c:/windows/win.ini\">]>" +
        "<addon id=\"plugin.xxe\" version=\"1.0.0\" name=\"&xxe;\"><requires></requires></addon>";

    [Fact]
    public async Task GueltigesManifestWirdGelesen()
    {
        using var temp = new TemporaryDirectory();
        var addons = temp.Combine("addons");
        WriteAddon(addons, "plugin.good", ValidManifest);

        var inventory = await new KodiAddonInventoryAnalyzer().AnalyzeAsync(addons);

        Assert.Single(inventory.Addons);
        Assert.Equal("plugin.good", inventory.Addons[0].Id);
        Assert.Equal(AddonInventoryState.Complete, inventory.State);
    }

    [Fact]
    public async Task DtdUndExterneEntitaetWerdenAbgelehnt()
    {
        using var temp = new TemporaryDirectory();
        var addons = temp.Combine("addons");
        WriteAddon(addons, "plugin.xxe", EntityManifest);

        var inventory = await new KodiAddonInventoryAnalyzer().AnalyzeAsync(addons);

        Assert.Empty(inventory.Addons);
        Assert.True(inventory.Skipped >= 1);
        Assert.Equal(AddonInventoryState.Partial, inventory.State);
    }

    private static void WriteAddon(string addonsDirectory, string id, string manifest)
    {
        var directory = Path.Combine(addonsDirectory, id);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "addon.xml"), manifest);
    }
}
