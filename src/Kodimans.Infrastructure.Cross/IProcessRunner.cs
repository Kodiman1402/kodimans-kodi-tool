namespace Kodimans.Infrastructure.Cross;

/// <summary>Ergebnis eines ausgeführten Systembefehls ohne Rohdaten des Prozesses.</summary>
/// <param name="ExitCode">Rückgabewert des Programms.</param>
/// <param name="StandardOutput">Ausgabe auf der Standardausgabe.</param>
/// <param name="StandardError">Ausgabe auf der Standardfehlerausgabe.</param>
public sealed record ProcessRunResult(int ExitCode, string StandardOutput, string StandardError);

/// <summary>
/// Führt einen Systembefehl aus und liefert dessen Ausgabe zurück.
/// </summary>
/// <remarks>
/// Die Schnittstelle existiert, damit Prüfungen die Aufrufe nachbilden können: In dieser
/// Umgebung gibt es keinen macOS-Schlüsselbund, also ist der Schlüsselbund nur gegen einen
/// Stub belegt.
/// </remarks>
public interface IProcessRunner
{
    /// <summary>Startet das Programm und wartet auf dessen Ende.</summary>
    /// <param name="fileName">Absoluter Pfad des Programms.</param>
    /// <param name="arguments">Argumente in fester Reihenfolge.</param>
    /// <param name="standardInput">Text für die Standardeingabe; <c>null</c> lässt sie geschlossen.</param>
    /// <param name="cancellationToken">Bricht Warten und Prozess ab.</param>
    Task<ProcessRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string? standardInput,
        CancellationToken cancellationToken);
}

/// <summary>Führt Systembefehle als eigenen Prozess aus.</summary>
public sealed class SystemProcessRunner : IProcessRunner
{
    /// <inheritdoc />
    public async Task<ProcessRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments,
        string? standardInput, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(arguments);
        var startInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = standardInput is not null,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new System.Diagnostics.Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("Der Systembefehl konnte nicht gestartet werden.");
        }

        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        if (standardInput is not null)
        {
            await process.StandardInput.WriteAsync(standardInput.AsMemory(), cancellationToken).ConfigureAwait(false);
            await process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
            process.StandardInput.Close();
        }

        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return new ProcessRunResult(process.ExitCode, await output.ConfigureAwait(false),
            await error.ConfigureAwait(false));
    }
}
