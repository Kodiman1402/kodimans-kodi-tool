namespace Kodimans.Core.FireTv;

public enum AdbInstallStatus
{
    Installed,
    RefusedNotAnApk,
    RefusedFileUnreadable,
    RefusedApkTooLarge,
    RefusedAbiMismatch,
    RefusedUnsupportedDevice,
    RefusedNotAuthorized,
    FailedNoDevice,
    FailedInsufficientStorage,
    FailedIncompatible,
    FailedSignature,
    FailedParse,
    FailedInternal,
    FailedUnknown,
    TimedOut,
    Cancelled
}

/// <summary>
/// Maps <c>adb install</c> output to fixed codes. Only documented markers are interpreted; the raw
/// output never leaves this type.
/// </summary>
public static class AdbInstallEvaluator
{
    public static AdbInstallStatus Evaluate(AdbProcessResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.State == AdbProcessState.TimedOut) return AdbInstallStatus.TimedOut;
        var text = result.StandardOutput + "\n" + result.StandardError;
        if (result.Succeeded && Contains(text, "Success")) return AdbInstallStatus.Installed;
        if (Contains(text, "INSTALL_FAILED_INSUFFICIENT_STORAGE")) return AdbInstallStatus.FailedInsufficientStorage;
        if (Contains(text, "INSTALL_FAILED_NO_MATCHING_ABIS") || Contains(text, "INSTALL_FAILED_CPU_ABI_INCOMPATIBLE"))
            return AdbInstallStatus.FailedIncompatible;
        if (Contains(text, "INSTALL_PARSE_FAILED")) return AdbInstallStatus.FailedParse;
        if (Contains(text, "INSTALL_FAILED_UPDATE_INCOMPATIBLE") || Contains(text, "signatures do not match"))
            return AdbInstallStatus.FailedSignature;
        if (Contains(text, "INSTALL_FAILED_INTERNAL_ERROR")) return AdbInstallStatus.FailedInternal;
        if (Contains(text, "unauthorized")) return AdbInstallStatus.RefusedNotAuthorized;
        if (Contains(text, "no devices/emulators found") || Contains(text, "device offline") || Contains(text, "device not found"))
            return AdbInstallStatus.FailedNoDevice;
        if (Contains(text, "failed to install") || Contains(text, "adb: failed")) return AdbInstallStatus.FailedUnknown;
        return result.Succeeded ? AdbInstallStatus.Installed : AdbInstallStatus.FailedUnknown;
    }

    public static string Describe(AdbInstallStatus status) => status switch
    {
        AdbInstallStatus.Installed => "Installation erfolgreich.",
        AdbInstallStatus.RefusedNotAnApk => "Die Datei ist keine APK.",
        AdbInstallStatus.RefusedFileUnreadable => "Die APK-Datei konnte nicht gelesen werden.",
        AdbInstallStatus.RefusedApkTooLarge => "Die APK überschreitet die Größenbegrenzung.",
        AdbInstallStatus.RefusedAbiMismatch => "Die APK passt nicht zur Prozessorarchitektur des Geräts.",
        AdbInstallStatus.RefusedUnsupportedDevice => "Das Gerät ist kein Android-Gerät (vermutlich Vega OS); APK-Installation ist nicht möglich.",
        AdbInstallStatus.RefusedNotAuthorized => "Das Gerät hat die ADB-Verbindung nicht autorisiert.",
        AdbInstallStatus.FailedNoDevice => "Kein verbundenes Gerät gefunden.",
        AdbInstallStatus.FailedInsufficientStorage => "Auf dem Gerät ist zu wenig Speicher frei.",
        AdbInstallStatus.FailedIncompatible => "Das Gerät lehnt die APK als inkompatibel ab.",
        AdbInstallStatus.FailedSignature => "Die Signatur passt nicht zur installierten App.",
        AdbInstallStatus.FailedParse => "Die APK konnte nicht gelesen werden.",
        AdbInstallStatus.FailedInternal => "Das Gerät meldet einen internen Installationsfehler.",
        AdbInstallStatus.TimedOut => "Die Installation hat das Zeitlimit überschritten.",
        AdbInstallStatus.Cancelled => "Die Installation wurde abgebrochen.",
        _ => "Die Installation ist fehlgeschlagen."
    };

    private static bool Contains(string text, string marker) =>
        text.Contains(marker, StringComparison.OrdinalIgnoreCase);
}
