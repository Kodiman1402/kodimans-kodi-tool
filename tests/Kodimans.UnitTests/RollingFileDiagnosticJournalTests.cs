using System.Globalization;
using System.Text.RegularExpressions;
using Kodimans.Core.Diagnostics;
using Kodimans.Infrastructure.Diagnostics;

namespace Kodimans.UnitTests;

public sealed partial class RollingFileDiagnosticJournalTests
{
    [Fact]
    public void SchreibtUtcZeileMitCodeUndSchweregradOhneFreitext()
    {
        using var directory = new TemporaryDirectory();
        var journal = new RollingFileDiagnosticJournal(directory.Path);
        var entry = new DiagnosticEvent(
            new DateTimeOffset(2026, 12, 6, 13, 30, 15, 250, TimeSpan.FromHours(2)),
            DiagnosticEventCode.LocalScanFailed,
            DiagnosticSeverity.Error);

        journal.Write(entry);

        var lines = File.ReadAllLines(journal.CurrentFilePath);
        Assert.Single(lines);
        Assert.StartsWith("2026-12-06T11:30:15.250Z ERROR ", lines[0], StringComparison.Ordinal);
        Assert.EndsWith(" LocalScanFailed", lines[0], StringComparison.Ordinal);
        Assert.Matches(Zeilenmuster(), lines[0]);
    }

    [Fact]
    public void JedeZeileEntsprichtDemInhaltsarmenFormat()
    {
        using var directory = new TemporaryDirectory();
        var journal = new RollingFileDiagnosticJournal(directory.Path);

        foreach (var code in Enum.GetValues<DiagnosticEventCode>())
        {
            journal.Write(new DiagnosticEvent(DateTimeOffset.UtcNow, code, DiagnosticSeverity.Information));
        }

        var lines = File.ReadAllLines(journal.CurrentFilePath);
        Assert.Equal(Enum.GetValues<DiagnosticEventCode>().Length, lines.Length);
        Assert.All(lines, line => Assert.Matches(Zeilenmuster(), line));
    }

    [Fact]
    public void VerzeichnisWirdBeiBedarfAngelegt()
    {
        using var directory = new TemporaryDirectory();
        var target = directory.Combine(Path.Combine("neu", "logs"));
        var journal = new RollingFileDiagnosticJournal(target);

        journal.Write(new DiagnosticEvent(DateTimeOffset.UtcNow, DiagnosticEventCode.ApplicationStarted, DiagnosticSeverity.Information));

        Assert.True(File.Exists(journal.CurrentFilePath));
    }

    [Fact]
    public void RotationHaeltGroesseUndAnzahlEin()
    {
        using var directory = new TemporaryDirectory();
        var journal = new RollingFileDiagnosticJournal(directory.Path, maximumFileBytes: 1024, maximumFiles: 3);

        for (var index = 0; index < 300; index++)
        {
            journal.Write(new DiagnosticEvent(
                DateTimeOffset.UtcNow.AddSeconds(index),
                DiagnosticEventCode.LocalScanStarted,
                DiagnosticSeverity.Information));
        }

        var files = Directory.GetFiles(directory.Path);
        Assert.Equal(3, files.Length);
        Assert.True(File.Exists(journal.CurrentFilePath));
        Assert.True(File.Exists(journal.CurrentFilePath + ".1"));
        Assert.True(File.Exists(journal.CurrentFilePath + ".2"));
        Assert.False(File.Exists(journal.CurrentFilePath + ".3"));
        Assert.All(files, file => Assert.InRange(new FileInfo(file).Length, 1, 1024));
    }

    [Fact]
    public void OhneArchivWirdDieAktiveDateiGeleert()
    {
        using var directory = new TemporaryDirectory();
        var journal = new RollingFileDiagnosticJournal(directory.Path, maximumFileBytes: 1024, maximumFiles: 1);

        for (var index = 0; index < 200; index++)
        {
            journal.Write(new DiagnosticEvent(
                DateTimeOffset.UtcNow.AddSeconds(index),
                DiagnosticEventCode.LocalScanStarted,
                DiagnosticSeverity.Information));
        }

        Assert.Single(Directory.GetFiles(directory.Path));
        Assert.InRange(new FileInfo(journal.CurrentFilePath).Length, 1, 1024);
    }

    [Fact]
    public void ParalleleSchreiberVerlierenKeineZeile()
    {
        using var directory = new TemporaryDirectory();
        var journal = new RollingFileDiagnosticJournal(directory.Path, maximumFileBytes: 4 * 1024 * 1024);

        Parallel.For(0, 200, index => journal.Write(new DiagnosticEvent(
            DateTimeOffset.UtcNow.AddTicks(index),
            DiagnosticEventCode.LocalScanCompleted,
            DiagnosticSeverity.Information)));

        Assert.Equal(200, File.ReadAllLines(journal.CurrentFilePath).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void LeeresVerzeichnisWirdAbgelehnt(string path)
    {
        Assert.Throws<ArgumentException>(() => new RollingFileDiagnosticJournal(path));
    }

    [Fact]
    public void GrenzenWerdenAbgelehnt()
    {
        using var directory = new TemporaryDirectory();

        Assert.Throws<ArgumentOutOfRangeException>(() => new RollingFileDiagnosticJournal(directory.Path, 512));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RollingFileDiagnosticJournal(directory.Path, RollingFileDiagnosticJournal.MaximumFileBytesLimit + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RollingFileDiagnosticJournal(directory.Path, 4096, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RollingFileDiagnosticJournal(directory.Path, 4096, RollingFileDiagnosticJournal.MaximumFilesLimit + 1));
    }

    [Fact]
    public void NullEintragWirdAbgelehnt()
    {
        using var directory = new TemporaryDirectory();
        var journal = new RollingFileDiagnosticJournal(directory.Path);

        Assert.Throws<ArgumentNullException>(() => journal.Write(null!));
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z (INFORMATION|WARNING|ERROR) +[A-Za-z]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Zeilenmuster();
}
