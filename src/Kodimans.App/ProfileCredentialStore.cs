using System.IO;
using System.Text.Json;
using Kodimans.Core.Security;

namespace Kodimans.App;

/// <summary>
/// Bindet Benutzername und Passwort eines Geräteprofils an die vorhandene
/// Zugangsdatenablage (<see cref="ICredentialStore"/>). Auf der Platte liegt nur ein
/// DPAPI-Blob des angemeldeten Windows-Benutzers; die Gerätedatei selbst bleibt frei von
/// Zugangsdaten. Der Schlüssel wird aus der Profilkennung abgeleitet und ist deshalb
/// gültig nach <see cref="CredentialKey"/>, ohne dass die Gerätedatei verändert wird.
/// </summary>
/// <remarks>
/// Es werden keine Geheimnisse protokolliert oder an die Oberfläche zurückgegeben; die
/// Oberfläche erhält sie ausschließlich, um das Passwortfeld zu füllen.
/// </remarks>
public sealed class ProfileCredentialStore(ICredentialStore store)
{
    /// <summary>Präfix aller profilgebundenen Zugangsdatenschlüssel.</summary>
    public const string KeyPrefix = CredentialKey.Prefix;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    /// <summary>Leitet den Ablageschlüssel aus der Profilkennung ab.</summary>
    public static string KeyFor(Guid profileId) => KeyPrefix + profileId.ToString("N");

    /// <summary>Legt Benutzername und Passwort für ein Profil ab oder ersetzt sie.</summary>
    /// <exception cref="ArgumentException">Benutzername oder Passwort ist leer.</exception>
    public async Task StoreAsync(Guid profileId, string userName, string password,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrEmpty(password);
        var payload = JsonSerializer.Serialize(new SecretPayload(userName, password), SerializerOptions);
        await store.StoreAsync(KeyFor(profileId), payload, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Liest die gespeicherten Zugangsdaten eines Profils. <c>null</c> bedeutet: Für dieses
    /// Profil wurde nichts gespeichert. Ein unlesbarer Eintrag ist ein Fehler und wird nicht
    /// als „nichts gespeichert“ ausgegeben.
    /// </summary>
    /// <exception cref="InvalidDataException">Der Eintrag ist vorhanden, aber nicht lesbar.</exception>
    public async Task<ProfileCredential?> RetrieveAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        var raw = await store.RetrieveAsync(KeyFor(profileId), cancellationToken).ConfigureAwait(false);
        if (raw is null) return null;
        try
        {
            var payload = JsonSerializer.Deserialize<SecretPayload>(raw, SerializerOptions);
            if (payload is null || string.IsNullOrWhiteSpace(payload.UserName) || payload.Password is null)
                throw new InvalidDataException("Profil-Zugangsdaten sind unvollständig.");
            return new ProfileCredential(payload.UserName, payload.Password);
        }
        catch (JsonException)
        {
            throw new InvalidDataException("Profil-Zugangsdaten sind unlesbar.");
        }
    }

    /// <summary>Entfernt die gespeicherten Zugangsdaten eines Profils.</summary>
    public Task<bool> RemoveAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        store.RemoveAsync(KeyFor(profileId), cancellationToken);

    private sealed record SecretPayload(string UserName, string Password);
}

/// <summary>Zugangsdaten, die zu einem Geräteprofil gespeichert wurden.</summary>
/// <remarks>Die Zeichenkette dieser Struktur enthält niemals das Passwort.</remarks>
public readonly record struct ProfileCredential(string UserName, string Password)
{
    public override string ToString() => "[Zugangsdaten]";
}
