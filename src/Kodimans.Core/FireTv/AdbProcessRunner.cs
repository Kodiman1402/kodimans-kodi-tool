using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Kodimans.Core.FireTv;

public enum AdbProcessState { Completed, Failed, TimedOut, OutputTruncated, NotStarted }

/// <summary>
/// Fixed result of one bounded child process invocation. The captured text is limited and is
/// meant for parsing only; it is never written to the diagnostic journal.
/// </summary>
public sealed record AdbProcessResult(AdbProcessState State, int ExitCode, string StandardOutput, string StandardError)
{
    public bool Succeeded => State == AdbProcessState.Completed && ExitCode == 0;
}

public interface IAdbProcessRunner
{
    Task<AdbProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, TimeSpan timeout,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Starts an executable with an explicit argument list only: no shell, no command string and no
/// quoting rules, so argument injection is impossible. Capture is bounded, the child process runs
/// under a time limit and is terminated together with its own children on cancellation or timeout.
/// Nothing is written to disk or to the journal.
/// </summary>
public sealed class SystemAdbProcessRunner : IAdbProcessRunner
{
    public const int MaximumCapturedCharacters = 64 * 1024;

    public async Task<AdbProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(executablePath)) throw new ArgumentException("Ungültiger ProgrammPfad.", nameof(executablePath));
        ArgumentNullException.ThrowIfNull(arguments);
        if (timeout <= TimeSpan.Zero || timeout > TimeSpan.FromHours(2)) throw new ArgumentOutOfRangeException(nameof(timeout));
        cancellationToken.ThrowIfCancellationRequested();

        var startInfo = new ProcessStartInfo(executablePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments)
        {
            if (argument is null) throw new ArgumentException("Ungültiges Argument.", nameof(arguments));
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        var output = new BoundedTextBuffer(MaximumCapturedCharacters);
        var error = new BoundedTextBuffer(MaximumCapturedCharacters);
        var truncated = false;
        process.OutputDataReceived += (_, args) => { if (args.Data is not null && !output.Append(args.Data)) truncated = true; };
        process.ErrorDataReceived += (_, args) => { if (args.Data is not null && !error.Append(args.Data)) truncated = true; };

        try
        {
            if (!process.Start()) return new(AdbProcessState.NotStarted, -1, string.Empty, string.Empty);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return new(AdbProcessState.NotStarted, -1, string.Empty, string.Empty);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Terminate(process);
            throw;
        }
        catch (OperationCanceledException)
        {
            Terminate(process);
            return new(AdbProcessState.TimedOut, -1, output.ToString(), error.ToString());
        }

        DrainOutput(process);
        var state = truncated ? AdbProcessState.OutputTruncated : process.ExitCode == 0 ? AdbProcessState.Completed : AdbProcessState.Failed;
        return new(state, process.ExitCode, output.ToString(), error.ToString());
    }

    /// <summary>Waits for the asynchronous read handlers without any upper bound beyond the process exit.</summary>
    private static void DrainOutput(Process process)
    {
        try { process.WaitForExit(); }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception) { }
    }

    private static void Terminate(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException or Win32Exception) { }
        try
        {
            process.WaitForExit(2000);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception) { }
    }

    /// <summary>Stop adding text once the limit is reached; memory stays bounded and the process keeps running.</summary>
    private sealed class BoundedTextBuffer(int maximum)
    {
        private readonly StringBuilder _builder = new();
        private readonly int _maximum = maximum;
        private bool _full;

        public bool Append(string line)
        {
            if (_full) return false;
            // Newline plus line; the CR of adb on Windows is already stripped by the reader.
            if (_builder.Length + line.Length + 1 > _maximum)
            {
                _full = true;
                return false;
            }
            _builder.AppendLine(line);
            return true;
        }

        public override string ToString() => _builder.ToString();
    }
}
