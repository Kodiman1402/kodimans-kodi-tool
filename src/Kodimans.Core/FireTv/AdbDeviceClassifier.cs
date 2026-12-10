using System.Globalization;

namespace Kodimans.Core.FireTv;

public enum FireTvDeviceKind
{
    /// <summary>Android-based Fire OS: ADB, sideloading and file access are possible.</summary>
    FireOs,
    /// <summary>Other Android device: ADB works, but no Amazon specifics.</summary>
    Android,
    /// <summary>No Android build properties at all, for example a Vega OS device: ADB is not supported.</summary>
    Unsupported,
    Unknown
}

/// <summary>Only the few properties needed for classification; everything is optional.</summary>
public sealed record AdbDeviceProperties(string? Manufacturer, string? Brand, string? Model, int? SdkLevel,
    string? FireOsVersion, IReadOnlyList<string> SupportedAbis)
{
    public static AdbDeviceProperties Empty { get; } =
        new(null, null, null, null, null, Array.Empty<string>());

    /// <summary>
    /// <c>ro.build.characteristics</c>; only inspected for a documented non-Android marker. Kept as an
    /// extra property so the positional constructor stays unchanged for the tests.
    /// </summary>
    public string? Characteristics { get; init; }
}

/// <summary>
/// Reads the fixed <c>getprop</c> output and classifies the device. A missing Android SDK level is
/// the decisive Vega OS indicator: such a device cannot be handled through ADB and is reported as
/// unsupported instead of being treated as an Android device.
/// </summary>
public static class AdbDeviceClassifier
{
    public const string SdkLevelProperty = "ro.build.version.sdk";
    public const string ModelProperty = "ro.product.model";
    public const string ManufacturerProperty = "ro.product.manufacturer";
    public const string BrandProperty = "ro.product.brand";
    public const string FireOsProperty = "ro.build.version.fireos";
    public const string AbiListProperty = "ro.product.cpu.abilist";
    public const string AbiProperty = "ro.product.cpu.abi";
    public const string CharacteristicsProperty = "ro.build.characteristics";

    public static AdbDeviceProperties ParseProperties(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return AdbDeviceProperties.Empty;
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.Trim('\r', ' ', '\t');
            var separator = line.IndexOf("]: [", StringComparison.Ordinal);
            if (!line.StartsWith('[') || separator < 2) continue;
            var key = line[1..separator];
            var end = line.LastIndexOf("]", StringComparison.Ordinal);
            if (end <= separator + 4) continue;
            var value = line[(separator + 4)..end];
            if (key.Length > 0 && key.Length <= 96) values[key] = value;
        }

        int? sdk = int.TryParse(values.GetValueOrDefault(SdkLevelProperty), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed > 0
            ? parsed
            : null;
        var abis = (values.GetValueOrDefault(AbiListProperty) ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(IsKnownAbi)
            .ToArray();
        if (abis.Length == 0 && values.GetValueOrDefault(AbiProperty) is { Length: > 0 } single && IsKnownAbi(single))
            abis = new[] { single };

        return new(Trim(values.GetValueOrDefault(ManufacturerProperty)), Trim(values.GetValueOrDefault(BrandProperty)),
            Trim(values.GetValueOrDefault(ModelProperty)), sdk, Trim(values.GetValueOrDefault(FireOsProperty)),
            Array.AsReadOnly(abis))
        {
            Characteristics = Trim(values.GetValueOrDefault(CharacteristicsProperty))
        };
    }

    /// <summary>
    /// Classification order: an explicit Vega marker wins, because such a device must never be
    /// treated as Android even if a build property looks like one. Without an Android SDK level the
    /// device stays unsupported (or unknown when it reported nothing at all).
    /// </summary>
    public static FireTvDeviceKind Classify(AdbDeviceProperties properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        if (HasVegaMarker(properties)) return FireTvDeviceKind.Unsupported;
        if (properties.SdkLevel is null)
            return properties.Manufacturer is null && properties.Model is null && properties.Brand is null
                ? FireTvDeviceKind.Unknown
                : FireTvDeviceKind.Unsupported;
        var amazon = ContainsAmazon(properties.Manufacturer) || ContainsAmazon(properties.Brand) ||
            IsAmazonModelCode(properties.Model) || properties.FireOsVersion is not null;
        return amazon ? FireTvDeviceKind.FireOs : FireTvDeviceKind.Android;
    }

    public static string DescribeKind(FireTvDeviceKind kind) => kind switch
    {
        FireTvDeviceKind.FireOs => "Fire OS (Android-basiert)",
        FireTvDeviceKind.Android => "Android",
        FireTvDeviceKind.Unsupported => "kein Android (vermutlich Vega OS) – ADB nicht unterstützt",
        _ => "unbekannt"
    };

    private static bool ContainsAmazon(string? value) =>
        value is not null && value.Contains("amazon", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Amazon uses <c>AFT…</c> device codes for Fire TV models (for example AFTKA, AFTMM). Since Vega
    /// OS the prefix alone proves nothing, because Amazon ships Vega models under the same code
    /// (for example AFTCR001). It is only used as an additional hint next to the SDK level.
    /// </summary>
    private static bool IsAmazonModelCode(string? model) =>
        model is { Length: >= 4 } && model.StartsWith("AFT", StringComparison.OrdinalIgnoreCase);

    /// <summary>A device that reports itself as Vega OS has no ADB support at all.</summary>
    private static bool HasVegaMarker(AdbDeviceProperties properties) =>
        (properties.Characteristics is { Length: > 0 } characteristics &&
         characteristics.Contains("vega", StringComparison.OrdinalIgnoreCase)) ||
        (properties.Model is { Length: > 0 } model && model.Contains("vega", StringComparison.OrdinalIgnoreCase));

    private static string? Trim(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length > 96 ? trimmed[..96] : trimmed;
    }

    private static bool IsKnownAbi(string value) => value is "arm64-v8a" or "armeabi-v7a" or "armeabi" or "x86" or "x86_64";
}
