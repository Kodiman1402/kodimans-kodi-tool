# Rotiert das Passwort des Kodi-HTTP-Webservers (Port 8080) über JSON-RPC.
# Aufruf: rotate-webserver-password.ps1 -HostName <Adresse> [-NewPassword <Text>] [-Prefix <Text>] [-NoClipboard]
# Ohne -NewPassword wird ein zufälliges Passwort aus Buchstaben und Ziffern erzeugt (24 Zeichen),
# damit es sich ohne Sonderzeichen im Passwortfeld der Anwendung tippen lässt.
#
# Sicherheit: Das Passwort wird NICHT auf der Konsole ausgegeben und NICHT in eine Datei
# geschrieben — es landet nur in der Zwischenablage (abschaltbar mit -NoClipboard), damit es
# nicht in Protokollen, Transkripten oder Logs auftaucht. Diese Datei enthält kein Passwort und
# keine Adresse; das Ziel muss beim Aufruf angegeben werden.
param(
    [Parameter(Mandatory = $true)][string]$HostName,
    [string]$NewPassword = '',
    [int]$RpcPort = 9090,
    [int]$HttpPort = 8080,
    [string]$UserName = 'kodi',
    # Nur für die Tippbarkeit im Passwortfeld; der Zufallsanteil bleibt 20 Zeichen lang.
    [string]$Prefix = 'Kodi',
    [switch]$NoClipboard
)

$ErrorActionPreference = 'Stop'

function Invoke-KodiRpc($method, $params) {
    $body = @{ jsonrpc = '2.0'; id = 1; method = $method; params = $params }
    $json = ConvertTo-Json $body -Compress -Depth 8
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $client.Connect($HostName, $RpcPort)
        $client.ReceiveTimeout = 4000
        $stream = $client.GetStream()
        $writer = New-Object System.IO.StreamWriter($stream)
        $writer.AutoFlush = $true
        $writer.WriteLine($json)
        $sb = New-Object System.Text.StringBuilder
        $buffer = New-Object byte[] 8192
        $deadline = [DateTime]::UtcNow.AddSeconds(5)
        $idle = 0
        while ([DateTime]::UtcNow -lt $deadline) {
            if ($stream.DataAvailable) {
                $read = $stream.Read($buffer, 0, $buffer.Length)
                if ($read -le 0) { break }
                [void]$sb.Append([System.Text.Encoding]::UTF8.GetString($buffer, 0, $read))
                $idle = 0
            }
            elseif ($sb.Length -gt 0) { $idle++; if ($idle -ge 4) { break }; Start-Sleep -Milliseconds 50 }
            else { Start-Sleep -Milliseconds 50 }
        }
        $text = $sb.ToString().Trim()
        if (-not $text) { return $null }
        $lines = @($text -split "`n" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        $answer = $lines | Where-Object { $_ -match '"id"\s*:\s*1\b' } | Select-Object -First 1
        if (-not $answer) { $answer = $lines[0] }
        return (ConvertFrom-Json $answer)
    }
    finally { $client.Close() }
}

function Test-HttpAuth($password) {
    $pair = "$UserName`:$password"
    $header = @{ Authorization = 'Basic ' + [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($pair)) }
    $body = '{"jsonrpc":"2.0","id":1,"method":"JSONRPC.Ping"}'
    try {
        $r = Invoke-WebRequest -Uri "http://$HostName`:$HttpPort/jsonrpc" -Method Post -Body $body `
            -ContentType 'application/json' -Headers $header -TimeoutSec 10 -SkipHttpErrorCheck
        return "HTTP $($r.StatusCode)"
    }
    catch { return "Fehler: $($_.Exception.Message)" }
}

function Test-HttpAnonymous {
    $body = '{"jsonrpc":"2.0","id":1,"method":"JSONRPC.Ping"}'
    try {
        $r = Invoke-WebRequest -Uri "http://$HostName`:$HttpPort/jsonrpc" -Method Post -Body $body `
            -ContentType 'application/json' -TimeoutSec 10 -SkipHttpErrorCheck
        return "HTTP $($r.StatusCode)"
    }
    catch { return "Fehler: $($_.Exception.Message)" }
}

$generated = $false
if (-not $NewPassword) {
    $bytes = New-Object byte[] 24
    [System.Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
    $alnum = ([Convert]::ToBase64String($bytes) -replace '[^A-Za-z0-9]', '')
    $NewPassword = $Prefix + $alnum.Substring(0, 20)
    $generated = $true
}

"Vorher ohne Anmeldung: $(Test-HttpAnonymous)"
$result = Invoke-KodiRpc 'Settings.SetSettingValue' @{ setting = 'services.webserverpassword'; value = $NewPassword }
if ($null -eq $result) { 'SetSettingValue: keine Antwort'; exit 1 }
if ($result.error) { "SetSettingValue abgelehnt: $($result.error.message)"; exit 2 }
"SetSettingValue: result=$($result.result)"

Start-Sleep -Seconds 2
"Nachher ohne Anmeldung: $(Test-HttpAnonymous)"
"Nachher mit neuem Passwort: $(Test-HttpAuth $NewPassword)"
if ($generated) {
    $length = $NewPassword.Length
    if ($NoClipboard) {
        "Neues Passwort erzeugt (Länge $length). -NoClipboard gesetzt: es wird weder angezeigt noch kopiert."
    }
    else {
        Set-Clipboard -Value $NewPassword
        "Neues Passwort erzeugt (Länge $length) und in die Zwischenablage gelegt."
        'Es wird hier bewusst nicht angezeigt und nicht in eine Datei geschrieben.'
    }
}
