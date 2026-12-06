using Kodimans.Core.Diagnostics;

namespace Kodimans.UnitTests;

public sealed class ApplicationErrorClassifierTests
{
    [Theory]
    [InlineData(ApplicationErrorOrigin.UiThread, DiagnosticEventCode.UnhandledUiException)]
    [InlineData(ApplicationErrorOrigin.Task, DiagnosticEventCode.UnhandledTaskException)]
    [InlineData(ApplicationErrorOrigin.BackgroundThread, DiagnosticEventCode.UnhandledBackgroundException)]
    public void JedeHerkunftHatEinenFestenCode(ApplicationErrorOrigin origin, DiagnosticEventCode expected)
    {
        Assert.Equal(expected, ApplicationErrorClassifier.Classify(origin));
    }

    [Theory]
    [InlineData(ApplicationErrorOrigin.UiThread, true)]
    [InlineData(ApplicationErrorOrigin.Task, true)]
    [InlineData(ApplicationErrorOrigin.BackgroundThread, false)]
    public void NurBehebbareFehlerErlaubenWeiterarbeit(ApplicationErrorOrigin origin, bool expected)
    {
        Assert.Equal(expected, ApplicationErrorClassifier.CanContinueAfter(origin));
    }

    [Theory]
    [InlineData(ApplicationErrorOrigin.UiThread)]
    [InlineData(ApplicationErrorOrigin.Task)]
    [InlineData(ApplicationErrorOrigin.BackgroundThread)]
    public void BenutzermeldungEnthaeltKeineTechnischenDetails(ApplicationErrorOrigin origin)
    {
        var message = ApplicationErrorClassifier.UserMessageFor(origin);

        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.DoesNotContain("Exception", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\\", message, StringComparison.Ordinal);
        Assert.DoesNotContain(":/", message, StringComparison.Ordinal);
        Assert.DoesNotContain("C:", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UnbekannteHerkunftWirdAbgelehnt()
    {
        const ApplicationErrorOrigin unknown = (ApplicationErrorOrigin)42;

        Assert.Throws<ArgumentOutOfRangeException>(() => ApplicationErrorClassifier.Classify(unknown));
        Assert.Throws<ArgumentOutOfRangeException>(() => ApplicationErrorClassifier.CanContinueAfter(unknown));
        Assert.Throws<ArgumentOutOfRangeException>(() => ApplicationErrorClassifier.UserMessageFor(unknown));
    }
}
