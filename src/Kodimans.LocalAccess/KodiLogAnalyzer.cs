using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace Kodimans.LocalAccess;

public enum KodiLogState { Complete, Partial, Missing, Unavailable }

/// <summary>Counts recognized prefixes only. No original log contents are returned.</summary>
public sealed record KodiLogSummary(string FileName, KodiLogState State, int LinesExamined,
    int DebugCount, int InfoCount, int WarningCount, int ErrorCount, int FatalCount);

/// <summary>Explicit, read-only snapshot of two fixed filenames directly under a Kodi data root.</summary>
public sealed class KodiLogAnalyzer
{
    private const int MaxBytes = 1024 * 1024;
    private const int MaxLines = 10000;
    // Kodi 21 timestamp/thread prefix; intentionally conservative rather than guessing older formats.
    private static readonly Regex Prefix = new(
        @"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}\s+T:\d+\s+(debug|info|warning|error|fatal)\s+<[^>\r\n]{1,32}>:",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(100));

    public async Task<IReadOnlyList<KodiLogSummary>> AnalyzeAsync(string dataDirectory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var results = new List<KodiLogSummary>(2);
        foreach (var name in new[] { "kodi.log", "kodi.old.log" })
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await InspectAsync(dataDirectory, name, cancellationToken).ConfigureAwait(false));
        }
        return results.AsReadOnly();
    }

    private static KodiLogSummary Empty(string name, KodiLogState state) => new(name, state, 0, 0, 0, 0, 0, 0);

    private static async Task<KodiLogSummary> InspectAsync(string directory, string name, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(directory)) return Empty(name, KodiLogState.Unavailable);
        try
        {
            string root = Path.GetFullPath(directory);
            var ancestors = new Stack<string>();
            for (var item = new DirectoryInfo(root); item is not null; item = item.Parent) ancestors.Push(item.FullName);
            while (ancestors.TryPop(out var ancestor))
            {
                token.ThrowIfCancellationRequested();
                if ((File.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0)
                    return Empty(name, KodiLogState.Unavailable);
            }
            string path = Path.Combine(root, name);
            if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                return Empty(name, KodiLogState.Unavailable);
            // Metadata checks and opening are not atomic. A running Kodi may rotate or modify the file.
            var before = new FileInfo(path);
            long originalLength = before.Length;
            DateTime originalWrite = before.LastWriteTimeUtc;
            await using var file = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, 8192, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var buffer = new byte[MaxBytes + 1];
            var length = 0;
            while (length < buffer.Length)
            {
                int read = await file.ReadAsync(buffer.AsMemory(length, buffer.Length - length), token).ConfigureAwait(false);
                if (read == 0) break;
                length += read;
            }
            bool truncated = length > MaxBytes;
            int usable = Math.Min(length, MaxBytes);
            // Never count a line cut by the byte limit.
            if (truncated)
            {
                while (usable > 0 && buffer[usable - 1] != (byte)'\n') usable--;
            }
            var contents = Encoding.UTF8.GetString(buffer, 0, usable);
            int lines = 0, debug = 0, info = 0, warning = 0, error = 0, fatal = 0;
            bool lineLimit = false;
            using var reader = new StringReader(contents);
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                token.ThrowIfCancellationRequested();
                if (lines == MaxLines) { lineLimit = true; break; }
                lines++;
                var match = Prefix.Match(line.Length > 128 ? line[..128] : line);
                if (!match.Success) continue;
                switch (match.Groups[1].Value.ToLowerInvariant())
                {
                    case "debug": debug++; break;
                    case "info": info++; break;
                    case "warning": warning++; break;
                    case "error": error++; break;
                    case "fatal": fatal++; break;
                }
            }
            token.ThrowIfCancellationRequested();
            var after = new FileInfo(path);
            bool changed = !after.Exists || after.Length != originalLength || after.LastWriteTimeUtc != originalWrite;
            return new(name, truncated || lineLimit || changed ? KodiLogState.Partial : KodiLogState.Complete,
                lines, debug, info, warning, error, fatal);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        { return Empty(name, KodiLogState.Missing); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException or RegexMatchTimeoutException)
        { return Empty(name, KodiLogState.Unavailable); }
    }
}
