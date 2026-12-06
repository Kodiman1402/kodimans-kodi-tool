namespace Kodimans.Core.Networking;

/// <summary>One-request Basic credentials. Never persist or log this object.</summary>
public sealed class KodiBasicCredentials
{
    public string UserName { get; }
    internal string Password { get; }

    public KodiBasicCredentials(string userName, string password)
    {
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentNullException.ThrowIfNull(password);
        if (string.IsNullOrWhiteSpace(userName) || userName.Length > 1024 || password.Length > 1024 ||
            userName.Contains(':') || userName.Any(char.IsControl) || password.Any(char.IsControl))
            throw new ArgumentException("Ungültige Zugangsdaten.");
        UserName = userName;
        Password = password;
    }

    public override string ToString() => "[Zugangsdaten]";
}
