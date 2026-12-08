# Roher JSON-RPC-Aufruf an den Dienst eines Kodi-Geräts (Port 9090).
# Aufruf: kodi-rpc.ps1 -HostName <Adresse> -Method <Methode> [-ParamsJson '<json>'] [-Port 9090]
#
# Sicherheit: Diese Datei enthält bewusst keine Adresse, keinen Benutzernamen und kein Passwort.
# Das Ziel muss beim Aufruf angegeben werden. Port 9090 prüft in Kodi 21 keine Anmeldung —
# wer den Port im Netz erreicht, kann ohne Zugangsdaten JSON-RPC senden (siehe SECURITY.md).
param(
    [Parameter(Mandatory = $true)][string]$Method,
    [Parameter(Mandatory = $true)][string]$HostName,
    [string]$ParamsJson = '',
    [int]$Port = 9090
)

$ErrorActionPreference = 'Stop'
$body = if ($ParamsJson) {
    @{ jsonrpc = '2.0'; id = 1; method = $Method; params = (ConvertFrom-Json $ParamsJson) }
} else {
    @{ jsonrpc = '2.0'; id = 1; method = $Method }
}
$json = ConvertTo-Json $body -Compress -Depth 8

$client = New-Object System.Net.Sockets.TcpClient
try {
    $client.Connect($HostName, $Port)
    $client.ReceiveTimeout = 4000
    $stream = $client.GetStream()
    $writer = New-Object System.IO.StreamWriter($stream)
    $writer.AutoFlush = $true
    $writer.WriteLine($json)
    Start-Sleep -Milliseconds 400
    $buffer = New-Object byte[] 8192
    $read = $stream.Read($buffer, 0, $buffer.Length)
    [System.Text.Encoding]::UTF8.GetString($buffer, 0, $read)
}
finally {
    $client.Close()
}
