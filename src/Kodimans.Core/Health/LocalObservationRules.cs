namespace Kodimans.Core.Health;

/// <summary>Availability and coverage of an explicitly supplied observation.</summary>
public enum LocalObservationCoverage { NotChecked, Unavailable, Partial, Complete }
public enum StorageFinding { NotEvaluated, UnderOneGiB, UnderFiveGiB, NoThresholdCrossed }
public enum XmlSyntaxObservation { NotChecked, Valid, Invalid, Missing, Unavailable, TooLarge }
public enum LocalXmlFile { GuiSettings, AdvancedSettings, Sources, Profiles, Passwords, Favourites }

/// <summary>No paths, drive names, XML contents, add-on IDs or user-defined text are accepted.</summary>
public sealed record StorageObservation(LocalObservationCoverage Coverage, long? FreeBytes);
public sealed record XmlObservation(LocalXmlFile File, XmlSyntaxObservation State);
public sealed record AddonGraphObservation(LocalObservationCoverage Coverage,
    int RequiredOutsideInventory, int OptionalOutsideInventory, int AmbiguousReferences, int CyclicGroups);

/// <summary>Thresholds are simple space warnings, not predictions or a health score.</summary>
public sealed record StorageAssessment(LocalObservationCoverage Coverage, long? FreeBytes,
    StorageFinding Finding, long ThresholdOneBytes, long ThresholdFiveBytes);
/// <summary>Syntax status only; valid XML is not necessarily a valid Kodi configuration.</summary>
public sealed record XmlAssessment(IReadOnlyList<XmlObservation> Files);
/// <summary>Outside-inventory references are not proven missing: system add-ons may be unexamined.</summary>
public sealed record AddonGraphAssessment(LocalObservationCoverage Coverage,
    int RequiredOutsideInventory, int OptionalOutsideInventory, int AmbiguousReferences, int CyclicGroups);

/// <summary>
/// Side-effect-free interpretation of caller-provided observations. No result claims a healthy
/// system or diagnoses causes. The caller must supply data from an actual explicit inspection.
/// </summary>
public static class LocalObservationRules
{
    public const long OneGiB = 1024L * 1024 * 1024;
    public const long FiveGiB = 5 * OneGiB;
    public const int MaximumGraphReferences = 100_000;
    public const int MaximumGraphGroups = 5_000;

    public static StorageAssessment AssessStorage(StorageObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (!Enum.IsDefined(observation.Coverage)) throw new ArgumentOutOfRangeException(nameof(observation));
        var known = observation.Coverage is LocalObservationCoverage.Partial or LocalObservationCoverage.Complete;
        if (known != observation.FreeBytes.HasValue || observation.FreeBytes is < 0)
            throw new ArgumentException("Widersprüchliche Speicherbeobachtung.", nameof(observation));
        var finding = observation.FreeBytes switch
        {
            null => StorageFinding.NotEvaluated,
            < OneGiB => StorageFinding.UnderOneGiB,
            < FiveGiB => StorageFinding.UnderFiveGiB,
            _ => StorageFinding.NoThresholdCrossed
        };
        return new(observation.Coverage, observation.FreeBytes, finding, OneGiB, FiveGiB);
    }

    public static XmlAssessment AssessXml(IReadOnlyList<XmlObservation> observations)
    {
        ArgumentNullException.ThrowIfNull(observations);
        if (observations.Count > Enum.GetValues<LocalXmlFile>().Length) throw new ArgumentOutOfRangeException(nameof(observations));
        var seen = new HashSet<LocalXmlFile>();
        var result = new List<XmlObservation>(observations.Count);
        foreach (var observation in observations)
        {
            if (observation is null || !Enum.IsDefined(observation.File) || !Enum.IsDefined(observation.State) || !seen.Add(observation.File))
                throw new ArgumentException("Ungültige oder doppelte XML-Beobachtung.", nameof(observations));
            result.Add(observation);
        }
        // A missing entry is not converted into Valid or Missing; it remains absent/unobserved.
        return new(result.AsReadOnly());
    }

    public static AddonGraphAssessment AssessAddonGraph(AddonGraphObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (!Enum.IsDefined(observation.Coverage)) throw new ArgumentOutOfRangeException(nameof(observation));
        if (observation.RequiredOutsideInventory < 0 || observation.OptionalOutsideInventory < 0 ||
            observation.AmbiguousReferences < 0 || observation.CyclicGroups < 0 ||
            (long)observation.RequiredOutsideInventory + observation.OptionalOutsideInventory + observation.AmbiguousReferences > MaximumGraphReferences ||
            observation.CyclicGroups > MaximumGraphGroups)
            throw new ArgumentOutOfRangeException(nameof(observation), "Ungültige Graphzählwerte.");
        if (observation.Coverage is LocalObservationCoverage.NotChecked or LocalObservationCoverage.Unavailable &&
            (observation.RequiredOutsideInventory != 0 || observation.OptionalOutsideInventory != 0 ||
             observation.AmbiguousReferences != 0 || observation.CyclicGroups != 0))
            throw new ArgumentException("Nicht geprüfte Daten dürfen keine Graphbefunde enthalten.", nameof(observation));
        return new(observation.Coverage, observation.RequiredOutsideInventory,
            observation.OptionalOutsideInventory, observation.AmbiguousReferences, observation.CyclicGroups);
    }
}
