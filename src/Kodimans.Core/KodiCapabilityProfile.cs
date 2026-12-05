namespace Kodimans.Core;

public enum CapabilityState { NotChecked, Available, Unavailable }

public enum KodiCapability
{
    Reachable, Version, JsonRpc, WebSocket, PlaybackControl, AddonQuery,
    LocalFileAccess, RemoteFileAccess, LogAccess, Backup, Restore, Restart, Shutdown
}

/// <summary>Availability is an observation, never inferred from another capability.</summary>
public sealed record CapabilityObservation
{
    public CapabilityObservation(KodiCapability capability, CapabilityState state, string explanation)
    {
        if (string.IsNullOrWhiteSpace(explanation)) throw new ArgumentException("Eine Begründung ist erforderlich.", nameof(explanation));
        Capability = capability;
        State = state;
        Explanation = explanation;
    }
    public KodiCapability Capability { get; }
    public CapabilityState State { get; }
    public string Explanation { get; }
}

/// <summary>Per-device snapshot; missing observations remain explicitly untested.</summary>
public sealed class KodiCapabilityProfile
{
    private readonly Dictionary<KodiCapability, CapabilityObservation> observations = new();
    public KodiCapabilityProfile(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId)) throw new ArgumentException("Geräte-ID erforderlich.", nameof(deviceId));
        DeviceId = deviceId;
    }
    public string DeviceId { get; }
    public CapabilityObservation Get(KodiCapability capability) => observations.TryGetValue(capability, out var value)
        ? value : new(capability, CapabilityState.NotChecked, "Noch nicht geprüft.");
    public void Record(CapabilityObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        observations[observation.Capability] = observation;
    }
}
