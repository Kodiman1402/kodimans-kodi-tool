namespace Kodimans.LocalAccess;

/// <summary>Minimal read-only filesystem boundary used by the sources analyzer.</summary>
/// <remarks>Attributes and opening are separate operations and do not provide an atomic security boundary.</remarks>
public interface IKodiFileSystem
{
    FileAttributes GetAttributes(string path);
    Stream OpenRead(string path);
}

/// <summary>Physical, read-only filesystem access for local Kodi analysis.</summary>
public sealed class KodiPhysicalFileSystem : IKodiFileSystem
{
    public FileAttributes GetAttributes(string path) => File.GetAttributes(path);

    public Stream OpenRead(string path) => new FileStream(path, FileMode.Open, FileAccess.Read,
        FileShare.ReadWrite | FileShare.Delete, 8192, FileOptions.Asynchronous | FileOptions.SequentialScan);
}
