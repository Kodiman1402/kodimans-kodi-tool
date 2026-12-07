using Kodimans.Core.Health;

namespace Kodimans.App;

/// <summary>
/// Schmale Hülle um <see cref="KodiLogDiagnosticsReader"/>: liest genau eine ausdrücklich
/// übergebene Protokolldatei rein lesend und liefert nur feste Anzahlangaben zurück.
/// Die Oberfläche ruft die synchrone Lesung über einen Hintergrundtask auf, damit sie
/// bedienbar und abbrechbar bleibt.
/// </summary>
public interface IKodiLogDiagnostics
{
    KodiLogDiagnosticsResult Read(string path, CancellationToken token);
}

internal sealed class KodiLogDiagnostics : IKodiLogDiagnostics
{
    public KodiLogDiagnosticsResult Read(string path, CancellationToken token) =>
        KodiLogDiagnosticsReader.Read(path, token);
}
