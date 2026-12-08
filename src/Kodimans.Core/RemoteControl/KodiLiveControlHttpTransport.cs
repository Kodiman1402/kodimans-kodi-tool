using Kodimans.Core.Networking;

namespace Kodimans.Core.RemoteControl;

/// <summary>
/// Konkreter HTTP-Transport der dreizehn freigegebenen Live-Control-Kommandos. Jedes Kommando wird
/// auf einen vorhandenen, geprüften Client abgebildet:
/// <list type="bullet">
/// <item>die acht <c>Input.*</c>-Kommandos auf <see cref="KodiNavigationHttpTransport"/> (Berechtigung und Methode),</item>
/// <item><c>Player.PlayPause</c>/<c>Player.Stop</c> auf <see cref="KodiPlaybackControlClient"/> (Berechtigung, Methode und genau ein aktiver Player),</item>
/// <item><c>Player.GetActivePlayers</c> lesend auf <see cref="KodiPlaybackStatusClient"/>,</item>
/// <item><c>Application.GetVolume</c>/<c>Application.SetVolume</c> auf <see cref="KodiVolumeControlClient"/>.</item>
/// </list>
/// Zugangsdaten werden nicht gespeichert: Sie gelten ausschließlich für die Aufrufe dieses
/// Transportobjekts und werden von der Oberfläche je Aktion neu übergeben. Der Transport sendet je
/// Aufruf genau eine Aktion ohne Wiederholung (M7-3) und liefert ausschließlich feste Zustände
/// (M7-4/M7-6). Ohne Zugangsdaten lehnt Kodi bei aktivierter HTTP-Anmeldung ab; der Aufruf endet
/// dann als „keine Antwort“ (401), ohne dass ein Servertext angezeigt wird.
/// </summary>
public sealed class KodiLiveControlHttpTransport : IKodiLiveControlTransport, IDisposable
{
    private readonly KodiHttpEndpoint endpoint;
    private readonly TimeSpan timeout;
    private readonly HttpMessageHandler? handler;
    private readonly KodiBasicCredentials? credentials;
    private bool disposed;

    public KodiLiveControlHttpTransport(string deviceId, KodiHttpEndpoint endpoint,
        TimeSpan? timeout = null, HttpMessageHandler? handler = null, KodiBasicCredentials? credentials = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        DeviceId = deviceId;
        this.endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        this.timeout = timeout ?? TimeSpan.FromSeconds(5);
        if (this.timeout <= TimeSpan.Zero || this.timeout > TimeSpan.FromMinutes(1))
            throw new ArgumentOutOfRangeException(nameof(timeout));
        this.handler = handler;
        this.credentials = credentials;
    }

    /// <summary>Gerät, an das die Aktionen gebunden sind; wird nicht an Kodi gesendet.</summary>
    public string DeviceId { get; }

    /// <summary>
    /// Sendet genau ein freigegebenes Kommando. Ein Volume-Objekt ist ausschließlich bei
    /// <see cref="KodiLiveControlCommand.ApplicationSetVolume"/> zulässig; jede andere Kombination
    /// ist ein Programmierfehler und wird nicht gesendet.
    /// </summary>
    public async Task<KodiLiveControlTransportResult> SendAsync(KodiLiveControlCommand command,
        KodiVolumeArgument? volume, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        if (!Enum.IsDefined(command)) throw new ArgumentOutOfRangeException(nameof(command));
        if (command != KodiLiveControlCommand.ApplicationSetVolume && volume is not null)
            throw new ArgumentException("Nur Application.SetVolume akzeptiert eine Volume-Angabe.", nameof(volume));
        return command switch
        {
            KodiLiveControlCommand.InputLeft => await NavigateAsync(KodiNavigationAction.Left, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.InputRight => await NavigateAsync(KodiNavigationAction.Right, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.InputUp => await NavigateAsync(KodiNavigationAction.Up, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.InputDown => await NavigateAsync(KodiNavigationAction.Down, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.InputSelect => await NavigateAsync(KodiNavigationAction.Select, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.InputBack => await NavigateAsync(KodiNavigationAction.Back, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.InputHome => await NavigateAsync(KodiNavigationAction.Home, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.InputContextMenu => await NavigateAsync(KodiNavigationAction.ContextMenu, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.PlayerPlayPause => await ControlPlaybackAsync(KodiPlaybackAction.PlayPause, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.PlayerStop => await ControlPlaybackAsync(KodiPlaybackAction.Stop, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.ApplicationSetVolume => await SetVolumeAsync(volume, cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.ApplicationGetVolume => await ReadVolumeAsync(cancellationToken).ConfigureAwait(false),
            KodiLiveControlCommand.PlayerGetActivePlayers => await ReadPlayersAsync(cancellationToken).ConfigureAwait(false),
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
    }

    /// <summary>Ein Navigationskommando über den bestehenden, jeweils neu prüfenden Transport.</summary>
    private async Task<KodiLiveControlTransportResult> NavigateAsync(KodiNavigationAction action,
        CancellationToken cancellationToken)
    {
        using var transport = new KodiNavigationHttpTransport(DeviceId, endpoint, timeout, handler);
        return Map(await transport.SendAsync(action, credentials, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>
    /// Ein Wiedergabekommando. Der Status wird vorab gelesen, damit genau eine Player-ID gesendet
    /// wird; der Playback-Client prüft diesen Player unmittelbar vor der Aktion erneut.
    /// </summary>
    private async Task<KodiLiveControlTransportResult> ControlPlaybackAsync(KodiPlaybackAction action,
        CancellationToken cancellationToken)
    {
        using var status = new KodiPlaybackStatusClient(endpoint, timeout, handler);
        var playback = await status.ReadAsync(credentials, cancellationToken).ConfigureAwait(false);
        if (playback.State is KodiPlaybackState.AuthenticationRequired or KodiPlaybackState.Unavailable)
            return KodiLiveControlTransportResult.Unavailable;
        if (playback.State == KodiPlaybackState.NoActivePlayers)
            return KodiLiveControlTransportResult.NoActivePlayer;
        if (playback.Players.Count != 1)
            return KodiLiveControlTransportResult.AmbiguousPlayers;
        using var control = new KodiPlaybackControlClient(endpoint, timeout, handler);
        return Map(await control.ExecuteAsync(action, playback.Players[0].Id, credentials, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>
    /// Liest die aktiven Player. Gemeldet wird nur, ob eine gültige Antwort vorliegt, nie deren
    /// Inhalt (M7-6).
    /// </summary>
    private async Task<KodiLiveControlTransportResult> ReadPlayersAsync(CancellationToken cancellationToken)
    {
        using var status = new KodiPlaybackStatusClient(endpoint, timeout, handler);
        var playback = await status.ReadAsync(credentials, cancellationToken).ConfigureAwait(false);
        return playback.State switch
        {
            KodiPlaybackState.NoActivePlayers or KodiPlaybackState.Available or KodiPlaybackState.Partial
                => KodiLiveControlTransportResult.Accepted,
            _ => KodiLiveControlTransportResult.Unavailable,
        };
    }

    private async Task<KodiLiveControlTransportResult> SetVolumeAsync(KodiVolumeArgument? volume,
        CancellationToken cancellationToken)
    {
        if (volume is null)
            throw new ArgumentException("Application.SetVolume erwartet eine geprüfte Volume-Angabe.", nameof(volume));
        using var client = new KodiVolumeControlClient(endpoint, timeout, handler);
        return Map(await client.SetAsync(volume.Value, credentials, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>Liest die Lautstärke; gemeldet wird nur, ob eine gültige Antwort vorliegt.</summary>
    private async Task<KodiLiveControlTransportResult> ReadVolumeAsync(CancellationToken cancellationToken)
    {
        using var client = new KodiVolumeControlClient(endpoint, timeout, handler);
        var result = await client.ReadAsync(credentials, cancellationToken).ConfigureAwait(false);
        return Map(result.State);
    }

    private static KodiLiveControlTransportResult Map(KodiNavigationTransportResult result) => result switch
    {
        KodiNavigationTransportResult.Accepted => KodiLiveControlTransportResult.Accepted,
        KodiNavigationTransportResult.Rejected => KodiLiveControlTransportResult.Rejected,
        KodiNavigationTransportResult.Unavailable => KodiLiveControlTransportResult.Unavailable,
        _ => KodiLiveControlTransportResult.OutcomeUnknown,
    };

    private static KodiLiveControlTransportResult Map(KodiPlaybackControlState state) => state switch
    {
        KodiPlaybackControlState.Accepted => KodiLiveControlTransportResult.Accepted,
        KodiPlaybackControlState.Rejected => KodiLiveControlTransportResult.Rejected,
        KodiPlaybackControlState.NoActivePlayer => KodiLiveControlTransportResult.NoActivePlayer,
        KodiPlaybackControlState.AmbiguousPlayers => KodiLiveControlTransportResult.AmbiguousPlayers,
        KodiPlaybackControlState.PlayerChanged => KodiLiveControlTransportResult.PlayerChanged,
        KodiPlaybackControlState.Unavailable => KodiLiveControlTransportResult.Unavailable,
        _ => KodiLiveControlTransportResult.OutcomeUnknown,
    };

    private static KodiLiveControlTransportResult Map(KodiVolumeControlState state) => state switch
    {
        KodiVolumeControlState.Accepted => KodiLiveControlTransportResult.Accepted,
        KodiVolumeControlState.Rejected => KodiLiveControlTransportResult.Rejected,
        KodiVolumeControlState.Unavailable => KodiLiveControlTransportResult.Unavailable,
        _ => KodiLiveControlTransportResult.OutcomeUnknown,
    };

    public void Dispose() => disposed = true;
}
