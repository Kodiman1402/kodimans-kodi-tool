using System.Text;

namespace Kodimans.Core.Health;

/// <summary>
/// Explicit bounds of one read. Every value must be positive and below its hard maximum;
/// the defaults match the limits documented for M4 (64 MiB, 500 000 lines, 8192 characters).
/// </summary>
public sealed record KodiLogDiagnosticsOptions(long MaximumBytes, int MaximumLines, int MaximumLineLength)
{
    public const long HardMaximumBytes = 512L * 1024 * 1024;
    public const int HardMaximumLines = 5_000_000;
    public const int HardMaximumLineLength = 65_536;

    public static KodiLogDiagnosticsOptions Default { get; } = new(64L * 1024 * 1024, 500_000, 8_192);
}

/// <summary>
/// Outcome of one read: coverage plus fixed counts. No log content, line text, path,
/// user name or endpoint is retained, so the result can be shown and journaled as-is.
/// </summary>
public sealed record KodiLogDiagnosticsResult(LogAssessment Assessment, long BytesExamined,
    int SkippedLines, bool LimitReached);

/// <summary>
/// Reads one explicitly chosen Kodi log file read-only and classifies only the documented
/// Kodi prefix <c>yyyy-MM-dd HH:mm:ss.fff T:thread level</c>. Untrusted input never
/// propagates as an exception: invalid UTF-8, binary content, overlong lines, reached limits
/// and an incomplete last line produce a partial result instead. A read never claims health,
/// a root cause or anything about unexamined content.
/// </summary>
public static class KodiLogDiagnosticsReader
{
    private const int ReadBufferBytes = 65_536;

    public static KodiLogDiagnosticsResult Read(string path, CancellationToken cancellationToken = default) =>
        Read(path, KodiLogDiagnosticsOptions.Default, cancellationToken);

    public static KodiLogDiagnosticsResult Read(string path, KodiLogDiagnosticsOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(options);
        Validate(options);

        FileStream stream;
        try
        {
            // Read-only and shared; Delete is shared too so a concurrent log rotation
            // (rename) by a running Kodi instance is not blocked by the diagnose.
            stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, ReadBufferBytes, FileOptions.SequentialScan);
        }
        catch (FileNotFoundException) { return Unobserved(LogObservationState.Missing); }
        catch (DirectoryNotFoundException) { return Unobserved(LogObservationState.Missing); }
        catch (UnauthorizedAccessException) { return Unobserved(LogObservationState.Unavailable); }
        catch (IOException) { return Unobserved(LogObservationState.Unavailable); }
        catch (System.Security.SecurityException) { return Unobserved(LogObservationState.Unavailable); }

        using (stream)
        {
            var counters = new Counters();
            var buffer = new byte[ReadBufferBytes];
            var lineBuffer = new byte[options.MaximumLineLength];
            // Strict decoding: an invalid byte sequence becomes a skipped line, never an exception.
            var decoder = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            var lineLength = 0;
            var lineTooLong = false;
            var skippedLines = 0;
            var limitReached = false;
            var cancelled = false;
            long bytesExamined = 0;

            while (true)
            {
                if (cancellationToken.IsCancellationRequested) { cancelled = true; break; }

                int read;
                try
                {
                    read = stream.Read(buffer, 0, buffer.Length);
                }
                catch (IOException) { return Unobserved(LogObservationState.Unavailable); }

                if (read <= 0) break;
                bytesExamined += read;

                for (var index = 0; index < read; index++)
                {
                    var current = buffer[index];
                    if (current == (byte)'\n')
                    {
                        if (lineTooLong)
                        {
                            // An overlong line is counted but never decoded or classified.
                            skippedLines++;
                            counters.Add(LineOutcome.Invalid);
                        }
                        else
                        {
                            if (lineLength > 0 && lineBuffer[lineLength - 1] == (byte)'\r') lineLength--;
                            var outcome = ClassifyLine(lineBuffer, lineLength, decoder);
                            if (outcome == LineOutcome.Invalid) skippedLines++;
                            counters.Add(outcome);
                        }

                        lineLength = 0;
                        lineTooLong = false;
                        if (counters.Lines >= options.MaximumLines) { limitReached = true; break; }
                    }
                    else if (lineLength < lineBuffer.Length)
                    {
                        lineBuffer[lineLength++] = current;
                    }
                    else
                    {
                        lineTooLong = true;
                    }
                }

                if (limitReached) break;
                if (bytesExamined >= options.MaximumBytes) { limitReached = true; break; }
            }

            if (!cancelled && !limitReached && (lineLength > 0 || lineTooLong))
            {
                // A log that ends inside a line was cut off; its tail is not evaluated in full.
                skippedLines++;
            }

            var state = cancelled
                ? LogObservationState.Cancelled
                : skippedLines > 0 || limitReached
                    ? LogObservationState.PartiallyRead
                    : LogObservationState.Read;

            var observation = new LogObservation(state, counters.Lines, counters.Recognized,
                counters.Warnings, counters.Errors, counters.Fatals);
            return new(LogObservationRules.Evaluate(observation), bytesExamined, skippedLines, limitReached);
        }
    }

    private static KodiLogDiagnosticsResult Unobserved(LogObservationState state) =>
        new(LogObservationRules.Evaluate(new LogObservation(state, 0, 0, 0, 0, 0)), 0, 0, false);

    private static void Validate(KodiLogDiagnosticsOptions options)
    {
        if (options.MaximumBytes is < 1 or > KodiLogDiagnosticsOptions.HardMaximumBytes)
            throw new ArgumentOutOfRangeException(nameof(options));
        if (options.MaximumLines is < 1 or > KodiLogDiagnosticsOptions.HardMaximumLines)
            throw new ArgumentOutOfRangeException(nameof(options));
        if (options.MaximumLineLength is < 1 or > KodiLogDiagnosticsOptions.HardMaximumLineLength)
            throw new ArgumentOutOfRangeException(nameof(options));
    }

    private static LineOutcome ClassifyLine(byte[] buffer, int length, UTF8Encoding decoder)
    {
        if (length == 0) return LineOutcome.Unrecognized;

        string line;
        try
        {
            line = decoder.GetString(buffer, 0, length);
        }
        catch (ArgumentException)
        {
            // Invalid UTF-8, including lone continuation bytes and truncated sequences.
            return LineOutcome.Invalid;
        }

        if (line.Contains('\0', StringComparison.Ordinal)) return LineOutcome.Invalid;
        var span = line.AsSpan();
        if (!HasKodiPrefix(span)) return LineOutcome.Unrecognized;

        return ReadLevel(span) switch
        {
            "warning" => LineOutcome.Warning,
            "error" => LineOutcome.Error,
            "fatal" => LineOutcome.Fatal,
            "debug" or "info" or "notice" => LineOutcome.Recognized,
            _ => LineOutcome.Unrecognized
        };
    }

    /// <summary>Expects exactly <c>yyyy-MM-dd HH:mm:ss.fff T:thread</c> followed by a level.</summary>
    private static bool HasKodiPrefix(ReadOnlySpan<char> line)
    {
        if (line.Length < 27) return false;
        if (line[4] != '-' || line[7] != '-' || line[10] != ' ' || line[13] != ':' ||
            line[16] != ':' || line[19] != '.' || line[23] != ' ' || line[24] != 'T' || line[25] != ':')
            return false;

        for (var index = 0; index < 4; index++) if (!char.IsAsciiDigit(line[index])) return false;
        if (!char.IsAsciiDigit(line[5]) || !char.IsAsciiDigit(line[6])) return false;
        if (!char.IsAsciiDigit(line[8]) || !char.IsAsciiDigit(line[9])) return false;
        if (!char.IsAsciiDigit(line[11]) || !char.IsAsciiDigit(line[12])) return false;
        if (!char.IsAsciiDigit(line[14]) || !char.IsAsciiDigit(line[15])) return false;
        if (!char.IsAsciiDigit(line[17]) || !char.IsAsciiDigit(line[18])) return false;
        for (var index = 20; index < 23; index++) if (!char.IsAsciiDigit(line[index])) return false;
        if (!char.IsAsciiDigit(line[26])) return false;

        var position = 26;
        while (position < line.Length && char.IsAsciiDigit(line[position])) position++;
        return position > 26 && position < line.Length && line[position] == ' ';
    }

    /// <summary>Returns the fixed level word after the thread number, or an empty span.</summary>
    private static ReadOnlySpan<char> ReadLevel(ReadOnlySpan<char> line)
    {
        var position = 26;
        while (position < line.Length && line[position] == ' ') position++;
        while (position < line.Length && char.IsAsciiDigit(line[position])) position++;
        while (position < line.Length && line[position] == ' ') position++;
        var start = position;
        while (position < line.Length && char.IsAsciiLetter(line[position])) position++;
        if (position == start || position - start > 8) return ReadOnlySpan<char>.Empty;

        var word = line[start..position];
        if (word.Equals("warning", StringComparison.OrdinalIgnoreCase)) return Keywords.Warning;
        if (word.Equals("error", StringComparison.OrdinalIgnoreCase)) return Keywords.Error;
        if (word.Equals("fatal", StringComparison.OrdinalIgnoreCase)) return Keywords.Fatal;
        if (word.Equals("debug", StringComparison.OrdinalIgnoreCase)) return Keywords.Debug;
        if (word.Equals("info", StringComparison.OrdinalIgnoreCase)) return Keywords.Info;
        if (word.Equals("notice", StringComparison.OrdinalIgnoreCase)) return Keywords.Notice;
        return ReadOnlySpan<char>.Empty;
    }

    private static class Keywords
    {
        public const string Warning = "warning";
        public const string Error = "error";
        public const string Fatal = "fatal";
        public const string Debug = "debug";
        public const string Info = "info";
        public const string Notice = "notice";
    }

    private enum LineOutcome { Unrecognized, Recognized, Warning, Error, Fatal, Invalid }

    private sealed class Counters
    {
        public int Lines { get; private set; }
        public int Recognized { get; private set; }
        public int Warnings { get; private set; }
        public int Errors { get; private set; }
        public int Fatals { get; private set; }

        public void Add(LineOutcome outcome)
        {
            Lines++;
            switch (outcome)
            {
                case LineOutcome.Recognized: Recognized++; break;
                case LineOutcome.Warning: Recognized++; Warnings++; break;
                case LineOutcome.Error: Recognized++; Errors++; break;
                case LineOutcome.Fatal: Recognized++; Fatals++; break;
                default: break;
            }
        }
    }
}

