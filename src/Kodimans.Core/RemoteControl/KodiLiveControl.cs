namespace Kodimans.Core.RemoteControl;

/// <summary>
/// Die freigegebenen Live-Control-Aktionen. Es gibt bewusst keinen frei wählbaren Methodennamen;
/// nur diese feste Auswahl kann den Transport erreichen (M7-1).
/// </summary>
public enum KodiLiveControlCommand
{
    InputLeft,
    InputRight,
    InputUp,
    InputDown,
    InputSelect,
    InputBack,
    InputHome,
    InputContextMenu,
    PlayerPlayPause,
    PlayerStop,
    ApplicationSetVolume,
    ApplicationGetVolume,
    PlayerGetActivePlayers,
}

/// <summary>Fester Ergebniszustand einer Live-Control-Aktion.</summary>
public enum KodiLiveControlState
{
    Accepted,
    Rejected,
    Unavailable,
    Busy,
    SessionInactive,
    InvalidParameter,
    NoActivePlayer,
    AmbiguousPlayers,
    PlayerChanged,
    OutcomeUnknown,
}

/// <summary>Rückmeldung des Transports; bewusst nur feste Zustände ohne Servertext.</summary>
public enum KodiLiveControlTransportResult
{
    Accepted,
    Rejected,
    Unavailable,
    NoActivePlayer,
    AmbiguousPlayers,
    PlayerChanged,
    OutcomeUnknown,
}

/// <summary>
/// Geprüfte Volume-Angabe für <see cref="KodiLiveControlCommand.ApplicationSetVolume"/>:
/// entweder ein ganzzahliger Wert 0–100 oder ein Schritt (increment/decrement).
/// </summary>
public readonly struct KodiVolumeArgument : IEquatable<KodiVolumeArgument>
{
    private readonly int absolute;
    private readonly int step;

    private KodiVolumeArgument(int absolute, int step)
    {
        this.absolute = absolute;
        this.step = step;
    }

    /// <summary>Absoluter Zielwert von 0 bis 100; sonst <see cref="ArgumentOutOfRangeException"/>.</summary>
    public static KodiVolumeArgument Absolute(int value)
    {
        if (value is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(value), "Nur 0 bis 100.");
        return new(value, 0);
    }

    /// <summary>Schrittweise lauter (Kodi increment).</summary>
    public static KodiVolumeArgument Increment() => new(-1, 1);

    /// <summary>Schrittweise leiser (Kodi decrement).</summary>
    public static KodiVolumeArgument Decrement() => new(-1, -1);

    public bool IsAbsolute => absolute >= 0;
    public int AbsoluteValue => IsAbsolute ? absolute : throw new InvalidOperationException("Kein absoluter Wert.");
    public int Step => step;

    public bool Equals(KodiVolumeArgument other) => absolute == other.absolute && step == other.step;
    public override bool Equals(object? obj) => obj is KodiVolumeArgument other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(absolute, step);
    public static bool operator ==(KodiVolumeArgument left, KodiVolumeArgument right) => left.Equals(right);
    public static bool operator !=(KodiVolumeArgument left, KodiVolumeArgument right) => !left.Equals(right);
}

/// <summary>
/// Abstrakter Transport, der ein freigegebenes Kommando an Kodi gibt. Die produktive Umsetzung ist
/// <see cref="KodiLiveControlHttpTransport"/>; Tests prüfen die Orchestrierung mit einem Ersatz.
/// </summary>
public interface IKodiLiveControlTransport
{
    string DeviceId { get; }
    Task<KodiLiveControlTransportResult> SendAsync(
        KodiLiveControlCommand command,
        KodiVolumeArgument? volume,
        CancellationToken cancellationToken);
}

/// <summary>Festes Ergebnis mit festem Anzeigetext; niemals Servertext (M7-4, M7-6).</summary>
public readonly record struct KodiLiveControlResult(KodiLiveControlCommand Command, KodiLiveControlState State)
{
    public string DisplayText => KodiLiveControl.Describe(Command, State);
}

/// <summary>
/// Einheitliche Live-Control-Fassade: feste Kommandoauswahl, eine Aktion zur Zeit,
/// Sitzungs-Sperre und feste Anzeigetexte. Kein Freitext und kein Parameterobjekt
/// gelangt ungeprüft in eine Anfrage (M7-1 bis M7-7).
/// </summary>
public sealed class KodiLiveControl(IKodiLiveControlTransport transport, Func<bool> isSessionActive) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool disposed;

    /// <summary>Gerät, an das Aktionen gebunden sind.</summary>
    public string DeviceId => transport.DeviceId;

    /// <summary>
    /// Führt genau eine freigegebene Aktion aus. Es wird höchstens eine Aktion gleichzeitig
    /// gesendet; ein zweiter Aufruf während einer laufenden Aktion liefert sofort
    /// <see cref="KodiLiveControlState.Busy"/> statt zu warten oder zu wiederholen.
    /// </summary>
    public async Task<KodiLiveControlResult> ExecuteAsync(
        KodiLiveControlCommand command,
        KodiVolumeArgument? volume = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (!Enum.IsDefined(command)) throw new ArgumentOutOfRangeException(nameof(command));
        cancellationToken.ThrowIfCancellationRequested();

        if (command == KodiLiveControlCommand.ApplicationSetVolume && volume is null)
            return new(command, KodiLiveControlState.InvalidParameter);
        if (command != KodiLiveControlCommand.ApplicationSetVolume && volume is not null)
            return new(command, KodiLiveControlState.InvalidParameter);

        if (!isSessionActive())
            return new(command, KodiLiveControlState.SessionInactive);

        if (!gate.Wait(0))
            return new(command, KodiLiveControlState.Busy);

        KodiLiveControlTransportResult result;
        try
        {
            result = await transport.SendAsync(command, volume, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return new(command, KodiLiveControlState.OutcomeUnknown);
        }
        catch
        {
            return new(command, KodiLiveControlState.OutcomeUnknown);
        }
        finally
        {
            gate.Release();
        }

        return new(command, Map(result));
    }

    private static KodiLiveControlState Map(KodiLiveControlTransportResult result) => result switch
    {
        KodiLiveControlTransportResult.Accepted => KodiLiveControlState.Accepted,
        KodiLiveControlTransportResult.Rejected => KodiLiveControlState.Rejected,
        KodiLiveControlTransportResult.Unavailable => KodiLiveControlState.Unavailable,
        KodiLiveControlTransportResult.NoActivePlayer => KodiLiveControlState.NoActivePlayer,
        KodiLiveControlTransportResult.AmbiguousPlayers => KodiLiveControlState.AmbiguousPlayers,
        KodiLiveControlTransportResult.PlayerChanged => KodiLiveControlState.PlayerChanged,
        KodiLiveControlTransportResult.OutcomeUnknown => KodiLiveControlState.OutcomeUnknown,
        _ => KodiLiveControlState.OutcomeUnknown,
    };

    /// <summary>Fester Anzeigetext; Abfragen melden nur „Antwort erhalten“ oder „keine Antwort“ (M7-6).</summary>
    internal static string Describe(KodiLiveControlCommand command, KodiLiveControlState state)
    {
        var isQuery = command is KodiLiveControlCommand.ApplicationGetVolume or KodiLiveControlCommand.PlayerGetActivePlayers;
        if (isQuery)
            return state == KodiLiveControlState.Accepted ? "Antwort erhalten." : "keine Antwort.";
        return state switch
        {
            KodiLiveControlState.Accepted => "Aktion bestätigt.",
            KodiLiveControlState.Rejected => "Kodi hat die Aktion abgelehnt.",
            KodiLiveControlState.Unavailable => "Kodi ist nicht erreichbar.",
            KodiLiveControlState.Busy => "Eine Aktion läuft bereits.",
            KodiLiveControlState.SessionInactive => "Keine aktive Sitzung.",
            KodiLiveControlState.InvalidParameter => "Ungültiger Parameter.",
            KodiLiveControlState.NoActivePlayer => "Kein aktiver Player.",
            KodiLiveControlState.AmbiguousPlayers => "Mehrere aktive Player; keine Aktion gesendet.",
            KodiLiveControlState.PlayerChanged => "Aktiver Player hat sich geändert; keine Aktion gesendet.",
            _ => "Ergebnis ungewiss.",
        };
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        gate.Dispose();
    }
}
