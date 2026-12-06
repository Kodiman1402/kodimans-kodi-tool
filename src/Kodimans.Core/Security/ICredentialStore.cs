namespace Kodimans.Core.Security;

/// <summary>
/// Ablage für Zugangsdaten, die ausschließlich über einen Schlüssel adressiert
/// werden. Ein <see cref="Domain.KodiDevice"/> hält nur den Schlüssel, nie das
/// Geheimnis selbst.
/// </summary>
/// <remarks>
/// Vertrag für alle Implementierungen:
/// <list type="bullet">
///   <item>Geheimnisse werden nie protokolliert, in Ausnahmemeldungen aufgeführt oder an die Oberfläche zurückgegeben.</item>
///   <item>Ein nicht vorhandener Eintrag ist kein Fehler: <see cref="RetrieveAsync"/> liefert <c>null</c>, <see cref="RemoveAsync"/> liefert <c>false</c>.</item>
///   <item>Ungültige Schlüssel werden mit <see cref="ArgumentException"/> abgewiesen (siehe <see cref="CredentialKey"/>).</item>
///   <item>Ein vorhandener, aber nicht lesbarer Eintrag wird als <see cref="InvalidDataException"/> gemeldet, niemals stillschweigend als „nicht vorhanden“.</item>
///   <item>Schreibvorgänge sind für den aufrufenden Prozess atomar: Ein Abbruch darf keinen halben Eintrag hinterlassen.</item>
/// </list>
/// Die Umsetzung selbst (DPAPI, Schlüsselbund, Sicherheitsmodul) ist Sache der Infrastruktur.
/// </remarks>
public interface ICredentialStore
{
    /// <summary>Legt ein Geheimnis unter dem Schlüssel ab oder ersetzt es.</summary>
    /// <exception cref="ArgumentException">Schlüssel oder Geheimnis ist leer bzw. der Schlüssel ungültig.</exception>
    Task StoreAsync(string key, string secret, CancellationToken cancellationToken = default);

    /// <summary>Liest ein Geheimnis; <c>null</c>, wenn der Schlüssel nicht belegt ist.</summary>
    /// <exception cref="InvalidDataException">Der Eintrag ist vorhanden, aber nicht entschlüsselbar.</exception>
    Task<string?> RetrieveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Entfernt einen Eintrag; <c>false</c>, wenn er nicht vorhanden war.</summary>
    Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Listet die belegten Schlüssel in sortierter Reihenfolge auf.</summary>
    Task<IReadOnlyList<string>> ListKeysAsync(CancellationToken cancellationToken = default);
}
