using Kodimans.Core.Security;

namespace Kodimans.Infrastructure.Cross;

/// <summary>
/// Speichert Zugangsdaten im macOS-Schlüsselbund über das Systemprogramm <c>security</c>.
/// </summary>
/// <remarks>
/// <para>
/// Je Schlüssel entsteht ein eigener Eintrag: Dienstname <c>&lt;service&gt;/&lt;key&gt;</c>,
/// Konto ist der angemeldete Benutzer. Das Geheimnis wird über die Standardeingabe übergeben
/// und steht deshalb nicht in der Argumentliste des Prozesses. Ob <c>security</c> das
/// Passwort ohne angeschlossenes Terminal von der Standardeingabe liest, ist in dieser
/// Umgebung nicht prüfbar; der Lauf auf dem MacBook (Phase 7) muss das bestätigen. Schlägt
/// der Aufruf fehl, meldet der Store einen Fehler und speichert nichts.
/// </para>
/// <para>
/// Der Schlüsselbund kann seine Einträge nicht nach Dienstnamen auflisten, deshalb führt der
/// Store im Datenordner einen Index aus leeren Markern (eine Datei je Schlüssel, ohne
/// Geheimnis). Wird der Schlüsselbund außerhalb dieser Anwendung verändert, kann der Index
/// davon abweichen; <see cref="ListKeysAsync"/> meldet dann den Index, und ein Lesen eines
/// veralteten Eintrags ergibt <c>null</c> statt eines stillen Fehlers.
/// </para>
/// </remarks>
public sealed class MacOsKeychainCredentialStore : ICredentialStore
{
    /// <summary>Rückgabewert von <c>security</c> für „Eintrag nicht vorhanden“.</summary>
    public const int ItemNotFoundExitCode = 44;

    /// <summary>Vorgabe für das Systemprogramm.</summary>
    public const string DefaultSecurityExecutable = "/usr/bin/security";

    /// <summary>Vorgabe für den Dienstnamen im Schlüsselbund.</summary>
    public const string DefaultService = CrossAppPaths.ProductName;

    /// <summary>Endung der Indexmarker; die Marker enthalten kein Geheimnis.</summary>
    public const string IndexFileExtension = ".key";

    private readonly string indexDirectory;
    private readonly string account;
    private readonly string service;
    private readonly string securityExecutable;
    private readonly IProcessRunner runner;

    /// <param name="indexDirectory">Ordner der Indexmarker.</param>
    /// <param name="account">Kontoname im Schlüsselbund; ohne Angabe der angemeldete Benutzer.</param>
    /// <param name="service">Dienstname im Schlüsselbund.</param>
    /// <param name="securityExecutable">Pfad des Systemprogramms <c>security</c>.</param>
    /// <param name="runner">Ausführender Prozess; ohne Angabe <see cref="SystemProcessRunner"/>.</param>
    public MacOsKeychainCredentialStore(string indexDirectory, string? account = null,
        string service = DefaultService, string securityExecutable = DefaultSecurityExecutable,
        IProcessRunner? runner = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(indexDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(service);
        ArgumentException.ThrowIfNullOrWhiteSpace(securityExecutable);
        this.indexDirectory = Path.GetFullPath(indexDirectory);
        this.account = string.IsNullOrWhiteSpace(account) ? Environment.UserName : account;
        if (string.IsNullOrWhiteSpace(this.account))
        {
            throw new InvalidOperationException("Der Kontoname für den Schlüsselbund ist nicht bekannt.");
        }

        this.service = service;
        this.securityExecutable = securityExecutable;
        this.runner = runner ?? new SystemProcessRunner();
    }

    /// <summary>Vollständiger Pfad des Indexordners.</summary>
    public string IndexDirectoryPath => indexDirectory;

    /// <summary>Dienstname eines Schlüssels im Schlüsselbund.</summary>
    public string ServiceName(string key) => service + "/" + CredentialKey.Validate(key);

    /// <inheritdoc />
    public async Task StoreAsync(string key, string secret, CancellationToken cancellationToken = default)
    {
        CredentialKey.Validate(key);
        ArgumentNullException.ThrowIfNull(secret);
        if (secret.Length == 0)
        {
            throw new ArgumentException("Geheimnis ist leer.", nameof(secret));
        }

        if (secret.Length > PlainFileCredentialStore.MaximumSecretLength)
        {
            throw new ArgumentException("Geheimnis überschreitet das Längenlimit.", nameof(secret));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var result = await runner.RunAsync(securityExecutable,
            ["add-generic-password", "-U", "-a", account, "-s", ServiceName(key), "-w"], secret, cancellationToken)
            .ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Der Schlüsselbund hat den Eintrag nicht angenommen (Rückgabewert " + result.ExitCode + ").");
        }

        WriteIndex(key);
    }

    /// <inheritdoc />
    public async Task<string?> RetrieveAsync(string key, CancellationToken cancellationToken = default)
    {
        CredentialKey.Validate(key);
        cancellationToken.ThrowIfCancellationRequested();
        var result = await runner.RunAsync(securityExecutable,
            ["find-generic-password", "-a", account, "-s", ServiceName(key), "-w"], null, cancellationToken)
            .ConfigureAwait(false);
        if (result.ExitCode == ItemNotFoundExitCode)
        {
            return null;
        }

        if (result.ExitCode != 0)
        {
            throw new InvalidDataException(
                "Der Zugangsdateneintrag ist nicht lesbar (Rückgabewert " + result.ExitCode + ").");
        }

        var secret = result.StandardOutput.TrimEnd('\r', '\n');
        if (secret.Length == 0)
        {
            throw new InvalidDataException("Der Zugangsdateneintrag ist leer.");
        }

        return secret;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        CredentialKey.Validate(key);
        cancellationToken.ThrowIfCancellationRequested();
        var result = await runner.RunAsync(securityExecutable,
            ["delete-generic-password", "-a", account, "-s", ServiceName(key)], null, cancellationToken)
            .ConfigureAwait(false);
        if (result.ExitCode == ItemNotFoundExitCode)
        {
            DeleteIndex(key);
            return false;
        }

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Der Schlüsselbund hat den Eintrag nicht gelöscht (Rückgabewert " + result.ExitCode + ").");
        }

        DeleteIndex(key);
        return true;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListKeysAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(indexDirectory))
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }

        var keys = new List<string>();
        foreach (var file in Directory.EnumerateFiles(indexDirectory, "*" + IndexFileExtension,
            SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = Path.GetFileNameWithoutExtension(file);
            if (CredentialKey.IsValid(name))
            {
                keys.Add(name);
            }
        }

        keys.Sort(StringComparer.Ordinal);
        return Task.FromResult<IReadOnlyList<string>>(keys.AsReadOnly());
    }

    private void WriteIndex(string key)
    {
        SecureFileSystem.EnsureDirectory(indexDirectory);
        var path = IndexPath(key);
        File.WriteAllBytes(path, []);
        SecureFileSystem.RestrictFile(path);
    }

    private void DeleteIndex(string key)
    {
        try
        {
            File.Delete(IndexPath(key));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }

    private string IndexPath(string key) => Path.Combine(indexDirectory, key + IndexFileExtension);
}
