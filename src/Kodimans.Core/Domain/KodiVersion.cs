namespace Kodimans.Core.Domain;

/// <summary>
/// Numerische Kodi-Version in der Form <c>Major.Minor.Patch</c>, wie sie
/// <c>Application.GetProperties</c> für <c>version</c> liefert.
/// </summary>
/// <remarks>
/// Der Typ ist ein reiner Werteträger: Er prüft keine Plausibilität der
/// Komponenten, vergleicht keine Versionen und parst keine Zeichenketten.
/// Eine nicht ermittelte Version wird durch <see cref="Zero"/> dargestellt und
/// darf nicht mit der realen Version 0.0.0 verwechselt werden.
/// </remarks>
public readonly record struct KodiVersion(int Major, int Minor, int Patch)
{
    /// <summary>Noch nicht ermittelte Version (0.0.0).</summary>
    public static readonly KodiVersion Zero = default;

    /// <summary>Anzeigeform <c>Major.Minor.Patch</c> ohne Kulturformatierung.</summary>
    public override string ToString() => $"{Major}.{Minor}.{Patch}";
}
