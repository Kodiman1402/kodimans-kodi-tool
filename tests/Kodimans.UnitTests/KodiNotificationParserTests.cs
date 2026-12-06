using System.Text;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class KodiNotificationParserTests
{
    [Theory]
    [InlineData("Player.OnPlay")]
    [InlineData("Player.OnStop")]
    [InlineData("System.OnQuit")]
    [InlineData("JSONRPC.NotifyAll")]
    [InlineData("Application.OnVolumeChanged")]
    [InlineData("custom.event")]
    [InlineData("Player2.OnPlay")]
    public void GueltigeNotificationsWerdenGelesen(string method)
    {
        var payload = Utf8("{\"jsonrpc\":\"2.0\",\"method\":\"" + method + "\"}");

        Assert.True(KodiNotificationParser.TryParse(payload, out var notification));
        Assert.Equal(method, notification!.Method);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ping")]
    [InlineData(".OnPlay")]
    [InlineData("Player.")]
    [InlineData("Player..OnPlay")]
    [InlineData("Player.On-Play")]
    [InlineData("Pla yer.OnPlay")]
    [InlineData("1Player.OnPlay")]
    [InlineData("Spieler.Ändern")]
    [InlineData("Player.OnPlay;Inject")]
    public void UngueltigeMethodennamenWerdenAbgelehnt(string method)
    {
        Assert.False(KodiNotificationParser.IsValidMethodName(method));
    }

    [Fact]
    public void ZuLangerMethodennameWirdAbgelehnt()
    {
        var method = new string('a', KodiNotificationParser.MaximumSegmentLength) + "." +
            new string('b', KodiNotificationParser.MaximumSegmentLength);

        Assert.Equal(KodiNotificationParser.MaximumMethodLength + 1, method.Length);
        Assert.False(KodiNotificationParser.IsValidMethodName(method));
    }

    [Fact]
    public void ZuLangerAbschnittWirdAbgelehnt()
    {
        var method = new string('a', KodiNotificationParser.MaximumSegmentLength + 1) + ".OnPlay";

        Assert.False(KodiNotificationParser.IsValidMethodName(method));
    }

    [Fact]
    public void LeereNutzlastWirdAbgelehnt()
    {
        Assert.False(KodiNotificationParser.TryParse(ReadOnlyMemory<byte>.Empty, out var notification));
        Assert.Null(notification);
    }

    [Theory]
    [InlineData("kein json")]
    [InlineData("[1,2,3]")]
    [InlineData("\"Player.OnPlay\"")]
    [InlineData("{\"jsonrpc\":\"2.0\"}")]
    [InlineData("{\"method\":\"Player.OnPlay\"}")]
    [InlineData("{\"jsonrpc\":\"1.0\",\"method\":\"Player.OnPlay\"}")]
    [InlineData("{\"jsonrpc\":2.0,\"method\":\"Player.OnPlay\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":\"pong\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\",\"params\":\"text\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\",\"params\":null}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\",\"result\":1}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\",\"method\":\"Player.OnStop\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":123}")]
    public void UngueltigeNachrichtenWerdenAbgelehnt(string payload)
    {
        Assert.False(KodiNotificationParser.TryParse(Utf8(payload), out var notification));
        Assert.Null(notification);
    }

    [Fact]
    public void TiefeVerschachtelungWirdAbgelehnt()
    {
        var nested = new string('[', KodiNotificationParser.MaximumDepth + 2) +
            new string(']', KodiNotificationParser.MaximumDepth + 2);
        var payload = Utf8("{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\",\"params\":" + nested + "}");

        Assert.False(KodiNotificationParser.TryParse(payload, out var notification));
        Assert.Null(notification);
    }

    [Fact]
    public void UngueltigesUtf8WirdAbgelehnt()
    {
        var payload = new byte[] { 0x7B, 0x22, 0xFF, 0x22, 0x3A, 0x31, 0x7D };

        Assert.False(KodiNotificationParser.TryParse(payload, out var notification));
        Assert.Null(notification);
    }

    [Fact]
    public void NutzdatenWerdenNichtUebernommen()
    {
        var payload = Utf8("{\"jsonrpc\":\"2.0\",\"method\":\"Player.OnPlay\"," +
            "\"params\":{\"data\":{\"item\":{\"title\":\"C:\\\\Geheim\\\\Film.mkv\"}}}}");

        Assert.True(KodiNotificationParser.TryParse(payload, out var notification));
        Assert.Equal("Player.OnPlay", notification!.Method);
        Assert.Equal("JSON-RPC-Notification", notification.ToString());
        var property = Assert.Single(typeof(KodiNotification).GetProperties());
        Assert.Equal("Method", property.Name);
    }

    private static byte[] Utf8(string value) => Encoding.UTF8.GetBytes(value);
}
