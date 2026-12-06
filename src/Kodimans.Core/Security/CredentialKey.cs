namespace Kodimans.Core.Security;

/// <summary>
/// Regeln für die Namen von Zugangsdateneinträgen. Ein Schlüssel ist ein reiner
/// Verweis; er enthält selbst niemals ein Geheimnis und darf deshalb in
/// Protokollen und in der Oberfläche erscheinen.
/// </summary>
/// <remarks>
/// Erlaubt sind ausschließlich ASCII-Buchstaben, Ziffern, <c>-</c> und <c>_</c>.
/// Damit sind Pfadtrenner, Punktfolgen, Leerzeichen, Steuerzeichen und
/// Unicode-Verwechslungen ausgeschlossen, bevor ein Schlüssel zu einem Dateinamen
/// einer Implementierung von <see cref="ICredentialStore"/> wird.
/// </remarks>
public static class CredentialKey
{
    /// <summary>Maximale Länge eines Schlüssels.</summary>
    public const int MaximumLength = 64;

    /// <summary>Präfix für automatisch erzeugte Schlüssel.</summary>
    public const string Prefix = "cred-";

    /// <summary>Prüft einen Schlüssel ohne Ausnahme.</summary>
    public static bool IsValid(string? key)
    {
        if (key is null || key.Length is < 1 or > MaximumLength)
        {
            return false;
        }

        foreach (var character in key)
        {
            var allowed = character is >= 'a' and <= 'z'
                or >= 'A' and <= 'Z'
                or >= '0' and <= '9'
                or '-'
                or '_';
            if (!allowed)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Erzwingt einen gültigen Schlüssel.</summary>
    /// <exception cref="ArgumentException">Der Schlüssel ist ungültig.</exception>
    public static string Validate(string? key)
    {
        if (!IsValid(key))
        {
            throw new ArgumentException(
                "Zugangsdatenschlüssel muss 1 bis " + MaximumLength +
                " Zeichen aus A-Z, a-z, 0-9, '-' und '_' enthalten.",
                nameof(key));
        }

        return key!;
    }

    /// <summary>Erzeugt einen neuen, garantiert gültigen Schlüssel.</summary>
    public static string Create() => Prefix + Guid.NewGuid().ToString("N");
}
