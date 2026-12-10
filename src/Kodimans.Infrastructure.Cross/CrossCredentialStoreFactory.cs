using Kodimans.Core.Security;

namespace Kodimans.Infrastructure.Cross;

/// <summary>
/// Wählt die Ablage für Zugangsdaten, die auf dem laufenden System tragfähig ist.
/// </summary>
/// <remarks>
/// macOS bekommt den Schlüsselbund. Für Windows und Linux gibt es in dieser Fassung keine
/// geschützte Ablage: Windows verwendet <c>DpapiCredentialStore</c> aus
/// <c>Kodimans.Infrastructure</c> (Projekt mit Windows-Bindung), Linux hat kein einheitliches
/// Sicherheitsmodul. Ohne geschützte Ablage wird bewusst nichts gespeichert, statt Klartext
/// stillschweigend zuzulassen; <paramref name="allowPlaintext"/> muss ausdrücklich gesetzt
/// werden und ist dann eine sichtbare Entscheidung.
/// </remarks>
public static class CrossCredentialStoreFactory
{
    /// <summary>Erzeugt die Ablage für das angegebene System.</summary>
    /// <param name="paths">Ablageorte der Anwendung.</param>
    /// <param name="allowPlaintext">Erlaubt die Klartextablage auf Systemen ohne Schlüsselbund.</param>
    /// <param name="keychainAccount">Kontoname im Schlüsselbund; ohne Angabe der angemeldete Benutzer.</param>
    /// <param name="runner">Ausführender Prozess für den Schlüsselbund; ohne Angabe der echte.</param>
    /// <exception cref="NotSupportedException">Keine geschützte Ablage vorhanden und Klartext nicht erlaubt.</exception>
    public static ICredentialStore Create(CrossAppPaths paths, bool allowPlaintext = false,
        string? keychainAccount = null, IProcessRunner? runner = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Platform == CrossHostPlatform.MacOs)
        {
            return new MacOsKeychainCredentialStore(paths.CredentialsDirectory, keychainAccount,
                MacOsKeychainCredentialStore.DefaultService, MacOsKeychainCredentialStore.DefaultSecurityExecutable,
                runner);
        }

        if (allowPlaintext)
        {
            return new PlainFileCredentialStore(paths.CredentialsDirectory);
        }

        throw new NotSupportedException("Für dieses System ist keine geschützte Ablage für Zugangsdaten " +
            "eingerichtet. Unter Windows gehört DpapiCredentialStore dazu; eine Klartextablage nur mit " +
            "ausdrücklicher Erlaubnis.");
    }
}
