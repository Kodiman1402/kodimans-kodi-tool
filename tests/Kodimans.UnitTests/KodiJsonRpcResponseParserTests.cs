using System.Text;
using Kodimans.Core.Networking;

namespace Kodimans.UnitTests;

public sealed class KodiJsonRpcResponseParserTests
{
    [Theory]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"pong\"}", "pong", null)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"result\":\"pong\",\"id\":7}", "pong", null)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":true}", null, null)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":{\"a\":1}}", null, null)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":[]}", null, null)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"error\":{\"code\":-32601}}", null, -32601)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"error\":{\"code\":-32700,\"message\":\"m\",\"data\":{\"x\":1}}}", null, -32700)]
    public void GueltigeAntwortenWerdenGelesen(string payload, string? expectedText, int? expectedCode)
    {
        Assert.True(KodiJsonRpcResponseParser.TryParse(Encoding.UTF8.GetBytes(payload), 7, out var response));
        Assert.NotNull(response);
        Assert.Equal(expectedText, response!.ResultText);
        Assert.Equal(expectedCode, response.ErrorCode);
        Assert.Equal(expectedCode is null ? KodiJsonRpcCallOutcome.Result : KodiJsonRpcCallOutcome.ErrorResponse, response.Outcome);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    [InlineData("null")]
    [InlineData("kein json")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"a\",\"error\":{\"code\":1}}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":8,\"result\":\"a\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":\"7\",\"result\":\"a\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7.5,\"result\":\"a\"}")]
    [InlineData("{\"jsonrpc\":\"2.0.1\",\"id\":7,\"result\":\"a\"}")]
    [InlineData("{\"id\":7,\"result\":\"a\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"a\",\"params\":{}}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"a\",\"result\":\"b\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"error\":\"kaputt\"}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"error\":{\"message\":\"m\"}}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"error\":{\"code\":\"-1\"}}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"error\":{\"code\":1,\"extra\":2}}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":{\"a\":{\"a\":{\"a\":{\"a\":{\"a\":{\"a\":{\"a\":{\"a\":1}}}}}}}}}")]
    public void UngueltigeAntwortenWerdenAbgelehnt(string payload)
    {
        Assert.False(KodiJsonRpcResponseParser.TryParse(Encoding.UTF8.GetBytes(payload), 7, out var response));
        Assert.Null(response);
    }

    [Fact]
    public void NichtUtf8WirdAbgelehnt()
    {
        Assert.False(KodiJsonRpcResponseParser.TryParse(new byte[] { 0x7B, 0xFF, 0x7D }, 7, out var response));
        Assert.Null(response);
    }

    [Fact]
    public void ZuLangerErgebnistextWirdVerworfenOhneDieAntwortZuVerwerfen()
    {
        var payload = Encoding.UTF8.GetBytes("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"" +
            new string('x', KodiJsonRpcResponseParser.MaximumResultTextLength + 1) + "\"}");

        Assert.True(KodiJsonRpcResponseParser.TryParse(payload, 7, out var response));
        Assert.Equal(KodiJsonRpcCallOutcome.Result, response!.Outcome);
        Assert.Null(response.ResultText);
    }

    [Fact]
    public void SteuerzeichenImErgebnistextWerdenVerworfen()
    {
        var payload = Encoding.UTF8.GetBytes("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"a\\u0000b\"}");

        Assert.True(KodiJsonRpcResponseParser.TryParse(payload, 7, out var response));
        Assert.Equal(KodiJsonRpcCallOutcome.Result, response!.Outcome);
        Assert.Null(response.ResultText);
    }

    [Fact]
    public void LeereNutzlastWirdAbgelehnt()
    {
        Assert.False(KodiJsonRpcResponseParser.TryParse(ReadOnlyMemory<byte>.Empty, 7, out var response));
        Assert.Null(response);
    }
}
