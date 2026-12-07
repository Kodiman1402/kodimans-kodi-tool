using Kodimans.Core.Diagnostics;

namespace Kodimans.Core.Backup;

public enum UserDataBackupOperationStatus
{
    Completed, RefusedKodiRunning, RefusedSourceBusy, RefusedUnavailable
}

/// <summary>Feste Zustände; <c>Backup</c> ist nur bei <see cref="UserDataBackupOperationStatus.Completed"/> gesetzt.</summary>
public sealed record UserDataBackupOperation(UserDataBackupOperationStatus Status, UserDataBackupResult? Backup);

/// <summary>
/// Führt die M6-2-Vorprüfung aus und startet erst danach den Writer. Bei laufendem Kodi, exklusiv
/// belegter Datei oder nicht entscheidbarer Prüfung wird der Start mit festem Zustand verweigert;
/// es wird kein Ziel angelegt und keine Quelldatei verändert. Ein Fehlschlag des Writers wird nach
/// einem Journaleintrag weitergereicht, damit die Oberfläche eine feste Meldung anzeigen kann.
/// </summary>
public sealed class UserDataBackupService
{
    private readonly UserDataBackupWriter _writer;
    private readonly KodiBackupPreflight _preflight;
    private readonly DiagnosticEventLog? _log;

    public UserDataBackupService(UserDataBackupWriter? writer = null, KodiBackupPreflight? preflight = null,
        DiagnosticEventLog? log = null)
    {
        _writer = writer ?? new UserDataBackupWriter();
        _preflight = preflight ?? new KodiBackupPreflight();
        _log = log;
    }

    public async Task<UserDataBackupOperation> CreateAsync(string userDataDirectory, string destinationPath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var check = _preflight.Check(userDataDirectory, cancellationToken);
        if (check.Status != KodiBackupPreflightStatus.Ready)
        {
            _log?.Record(DiagnosticEventCode.UserDataBackupRefused);
            return new(check.Status switch
            {
                KodiBackupPreflightStatus.KodiRunning => UserDataBackupOperationStatus.RefusedKodiRunning,
                KodiBackupPreflightStatus.SourceBusy => UserDataBackupOperationStatus.RefusedSourceBusy,
                _ => UserDataBackupOperationStatus.RefusedUnavailable
            }, null);
        }

        _log?.Record(DiagnosticEventCode.UserDataBackupStarted);
        try
        {
            var result = await _writer.CreateAsync(userDataDirectory, destinationPath, cancellationToken).ConfigureAwait(false);
            _log?.Record(DiagnosticEventCode.UserDataBackupCompleted);
            return new(UserDataBackupOperationStatus.Completed, result);
        }
        catch (OperationCanceledException)
        {
            _log?.Record(DiagnosticEventCode.UserDataBackupCancelled);
            throw;
        }
        catch
        {
            _log?.Record(DiagnosticEventCode.UserDataBackupFailed);
            throw;
        }
    }
}
