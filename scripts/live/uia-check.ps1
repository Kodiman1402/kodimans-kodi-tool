# Oberflächenprüfung der installierten Anwendung über UI Automation, ergänzt um Gegenproben
# direkt am Kodi-Gerät (JSON-RPC, Port 9090). Aufruf siehe scripts/live/README.md.
#
# Sicherheit: Diese Datei enthält kein Passwort. Ein Passwort wird ausschließlich über den
# Parameter -Password übergeben und nie gespeichert oder protokolliert — die Ausgabe nennt nur
# die Länge. Adressen haben bewusst keinen Vorgabewert: -Address muss beim Aufruf angegeben werden.
param(
    [Parameter(Mandatory = $true)][ValidateSet('open', 'dump', 'fill', 'test', 'session', 'live', 'close', 'texts', 'vega', 'discovery', 'pwd', 'remember', 'profile', 'use', 'load', 'loadcheck', 'liveall', 'multiprofile', 'playback', 'rpctest')][string]$Step,
    [string]$ProfileName = 'Wohnzimmer',
    [string]$Address = '',
    [string]$User = 'kodi',
    [string]$Password = '',
    [string]$WsAddress = '',
    [string]$LiveButton = 'Live-Steuerung: Hoch',
    [string]$VolumeTarget = '40',
    [string]$SecondName = 'Abnahme-Testprofil',
    [string]$SecondAddress = '',
    [string]$ExePath = 'C:\Program Files\Kodimans Kodi Tool\Kodimans.App.exe',
    # Adresse für die Vega-Diagnose: 192.0.2.10 liegt im reservierten TEST-NET-1-Bereich (RFC 2606),
    # ist also kein Gerät im Netz. Port ohne Vorgabewert in der Anwendung, hier 5555 zum Prüfen.
    [string]$VegaHost = '192.0.2.10',
    [string]$VegaPort = '5555'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms

# RPC-Ziel für die Gegenproben wird aus -Address abgeleitet; in der Datei steht keine Adresse.
$script:RpcHost = ''
if ($Address) {
    try { $script:RpcHost = ([Uri]$Address).Host } catch { $script:RpcHost = '' }
}
if (-not $WsAddress -and $script:RpcHost) { $WsAddress = "ws://$($script:RpcHost):9090/jsonrpc" }

$exe = $ExePath
$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]

function Get-AppWindow {
    $p = Get-Process -Name 'Kodimans.App' -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $p) { return $null }
    for ($i = 0; $i -lt 60; $i++) {
        $p.Refresh()
        if ($p.MainWindowHandle -ne 0) { return $AE::FromHandle($p.MainWindowHandle) }
        Start-Sleep -Milliseconds 250
    }
    return $null
}

function Find-Name($root, $name) {
    $c = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $name)
    return $root.FindFirst($TS::Descendants, $c)
}

function Find-Edit($root, $name) {
    $c1 = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $name)
    $c2 = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Edit)
    $and = New-Object System.Windows.Automation.AndCondition($c1, $c2)
    return $root.FindFirst($TS::Descendants, $and)
}

function Invoke-Named($root, $name) {
    $el = Find-Name $root $name
    if (-not $el) { return "NICHT GEFUNDEN: $name" }
    if (-not $el.Current.IsEnabled) { return "GESPERRT: $name" }
    $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    return "geklickt: $name"
}

function Set-Text($root, $name, $value) {
    $el = Find-Edit $root $name
    if (-not $el) { return "NICHT GEFUNDEN: $name" }
    $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($value)
    return "gesetzt: $name = $value"
}

function Type-Secret($root, $name, $secret) {
    $el = Find-Edit $root $name
    if (-not $el) { return "NICHT GEFUNDEN: $name" }
    if (-not $el.Current.IsEnabled) { return "GESPERRT: $name" }
    $el.SetFocus()
    Start-Sleep -Milliseconds 250
    # Vorhandenen Inhalt vollständig ersetzen (ein Passwortfeld bietet kein ValuePattern).
    [System.Windows.Forms.SendKeys]::SendWait('^a')
    Start-Sleep -Milliseconds 100
    [System.Windows.Forms.SendKeys]::SendWait('{DEL}')
    Start-Sleep -Milliseconds 150
    $escaped = $secret -replace '([+^%~()\[\]{}])', '{$1}'
    [System.Windows.Forms.SendKeys]::SendWait($escaped)
    return "getippt in: $name (Länge $($secret.Length))"
}

function Read-Text($root, $id) {
    if ($id -like 'Network*') { return (Read-Live $root) }
    $c = New-Object System.Windows.Automation.PropertyCondition($AE::AutomationIdProperty, $id)
    $el = $root.FindFirst($TS::Descendants, $c)
    if (-not $el) { return "(kein Element $id)" }
    return $el.Current.Name
}

# Liest den eingetragenen Wert eines Eingabefelds (Name = zugänglicher Name aus dem XAML).
function Read-Value($root, $name) {
    $el = Find-Edit $root $name
    if (-not $el) { return '(Feld nicht gefunden)' }
    return $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
}

# Liest den sichtbaren Text eines Elements gezielt über seine AutomationId (ohne Vorher/Nachher-Vergleich).
function Read-ById($root, $id) {
    $c = New-Object System.Windows.Automation.PropertyCondition($AE::AutomationIdProperty, $id)
    $el = $root.FindFirst($TS::Descendants, $c)
    if (-not $el) { return $null }
    return $el.Current.Name
}

# Statusmeldungen der Netzwerkseite liegen in einem LiveRegion-Textblock ohne AutomationId;
# deshalb über die Eigenschaft LiveSetting suchen statt über den Namen.
function Read-Live($root) {
    $c = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
    $found = @()
    foreach ($el in $root.FindAll($TS::Descendants, $c)) {
        try {
            $live = $el.GetCurrentPropertyValue([System.Windows.Automation.AutomationElementIdentifiers]::LiveSettingProperty)
            if ($live -ne [System.Windows.Automation.AutomationLiveSetting]::Off) {
                $n = $el.Current.Name
                if (-not [string]::IsNullOrWhiteSpace($n)) { $found += $n }
            }
        } catch { }
    }
    if ($found.Count -eq 0) { return '(Status nicht automatisch lesbar - texts verwenden)' }
    return ($found -join ' || ')
}

# Liest die Versionsangabe aus der Seitenleiste (Form "ALPHA · 0.3.8"). Die Version steht bewusst
# nicht im Skript: geprüft wird, dass die installierte Anwendung eine Angabe macht.
function Read-VersionLabel($root) {
    $c = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
    $hit = @($root.FindAll($TS::Descendants, $c)) | Where-Object { $_.Current.Name -like 'ALPHA*' } | Select-Object -First 1
    if (-not $hit) { return '(keine Versionsangabe gefunden)' }
    return $hit.Current.Name
}

# Sammelt alle LiveRegion-Texte; Aufrufer vergleichen vor/nach einer Aktion und melden nur die neue Zeile.
function Get-LiveTexts($root) {
    $c = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
    $found = @()
    foreach ($el in $root.FindAll($TS::Descendants, $c)) {
        try {
            $live = $el.GetCurrentPropertyValue([System.Windows.Automation.AutomationElementIdentifiers]::LiveSettingProperty)
            if ($live -ne [System.Windows.Automation.AutomationLiveSetting]::Off) {
                $n = $el.Current.Name
                if (-not [string]::IsNullOrWhiteSpace($n)) { $found += $n }
            }
        } catch { }
    }
    return $found
}

# Klickt ein Element und meldet genau die Statusmeldung, die vorher nicht sichtbar war.
function Invoke-AndReport($root, $name, $waitSeconds = 4) {
    $before = Get-LiveTexts $root
    $r = Invoke-Named $root $name
    Start-Sleep -Seconds $waitSeconds
    $new = @(Get-LiveTexts $root | Where-Object { $before -notcontains $_ })
    $r
    if ($new.Count -eq 0) { 'Status: (keine neue Meldung)' } else { "Status: $($new -join ' || ')" }
}

# Roher JSON-RPC-Aufruf an den Dienst des Geräts (Port 9090, ohne Anmeldung), nur für die
# Gegenprobe von Wirkungen. Gibt das geparste Antwortobjekt zurück; Notifications ohne id
# werden übersprungen, ein Zeitlimit verhindert Hängenbleiben.
function Invoke-KodiRpc($method, $paramsJson = '', $rpcHost = '', $rpcPort = 9090) {
    if (-not $rpcHost) { $rpcHost = $script:RpcHost }
    if (-not $rpcHost) { return $null }
    $body = if ($paramsJson) {
        @{ jsonrpc = '2.0'; id = 1; method = $method; params = (ConvertFrom-Json $paramsJson) }
    } else {
        @{ jsonrpc = '2.0'; id = 1; method = $method }
    }
    $json = ConvertTo-Json $body -Compress -Depth 8
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $client.Connect($rpcHost, $rpcPort)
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
            elseif ($sb.Length -gt 0) {
                $idle++
                if ($idle -ge 4) { break }
                Start-Sleep -Milliseconds 50
            }
            else { Start-Sleep -Milliseconds 50 }
        }
        $text = $sb.ToString().Trim()
        if (-not $text) { return $null }
        $lines = @($text -split "`n" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        $answer = $lines | Where-Object { $_ -match '"id"\s*:\s*1\b' } | Select-Object -First 1
        if (-not $answer) { $answer = $lines[0] }
        try { return (ConvertFrom-Json $answer) } catch { return $null }
    }
    finally { $client.Close() }
}

# Zustand der Wiedergabe am Gerät: Player-Typ, Nummer und Geschwindigkeit (1 = läuft, 0 = Pause).
function Get-PlayerSummary {
    if (-not $script:RpcHost) { return '(kein RPC-Ziel: -Address angeben)' }
    $a = Invoke-KodiRpc 'Player.GetActivePlayers'
    if ($null -eq $a) { return '(keine Antwort vom Gerät)' }
    if ($a.error) { return "Fehler: $($a.error.message)" }
    if (-not $a.result -or @($a.result).Count -eq 0) { return 'kein aktiver Player' }
    $parts = foreach ($p in @($a.result)) {
        $pr = Invoke-KodiRpc 'Player.GetProperties' ('{"playerid":' + $p.playerid + ',"properties":["speed"]}')
        if ($null -eq $pr) { "$($p.type)#$($p.playerid) speed=(keine Antwort)" }
        elseif ($pr.error) { "$($p.type)#$($p.playerid) speed=?" }
        else { "$($p.type)#$($p.playerid) speed=$($pr.result.speed)" }
    }
    return ($parts -join ' | ')
}

# Drückt einen Live-Knopf und liest den Status exakt über die AutomationId.
function Invoke-LiveAndReport($root, $name, $waitBudget = 24) {
    $btn = Find-Name $root $name
    if (-not $btn) { return "NICHT GEFUNDEN: $name" }
    if (-not $btn.Current.IsEnabled) { return "GESPERRT: $name" }
    $btn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    $status = $null
    for ($i = 0; $i -lt $waitBudget; $i++) {
        Start-Sleep -Milliseconds 250
        $status = Read-ById $root 'NetworkLiveControlStatus'
        if ($null -eq $status) { return "$name | (Statusfeld nicht lesbar)" }
        if ($status -and $status -notmatch 'wird gesendet') { break }
    }
    if ([string]::IsNullOrWhiteSpace($status)) { $status = '(leer)' }
    return "$name | $status"
}

switch ($Step) {
    'open' {
        if (-not (Get-Process -Name 'Kodimans.App' -ErrorAction SilentlyContinue)) {
            Start-Process -FilePath $exe | Out-Null
        }
        $w = Get-AppWindow
        if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        "Fenster: $($w.Current.Name)"
        Invoke-Named $w 'Kodi-Verbindung'
    }
    'dump' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        "Fenster: $($w.Current.Name)"
        $types = @([System.Windows.Automation.ControlType]::Button, [System.Windows.Automation.ControlType]::Edit,
            [System.Windows.Automation.ControlType]::CheckBox)
        foreach ($t in $types) {
            $c = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $t)
            $all = $w.FindAll($TS::Descendants, $c)
            foreach ($el in $all) {
                $n = $el.Current.Name; if ([string]::IsNullOrWhiteSpace($n)) { continue }
                "$($t.ProgrammaticName -replace 'ControlType\.','') | $n | enabled=$($el.Current.IsEnabled)"
            }
        }
    }
    'fill' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        if (-not $Address) { 'Kein -Address übergeben (diese Datei enthält bewusst keine Adressvorgabe).'; exit 1 }
        Set-Text $w 'Kodi HTTP-Adresse' $Address
        $cb = Find-Name $w 'HTTP-Basic-Anmeldung verwenden'
        if ($cb) {
            $tp = $cb.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
            if ($tp.Current.ToggleState -ne [System.Windows.Automation.ToggleState]::On) { $tp.Toggle(); 'Checkbox aktiviert' } else { 'Checkbox war aktiv' }
        } else { 'Checkbox nicht gefunden' }
        Set-Text $w 'Benutzername' $User
        if ($Password) { Type-Secret $w 'Passwort' $Password }
        Set-Text $w 'Kodi WebSocket-Adresse' $WsAddress
        "Status: $(Read-Text $w 'NetworkStatus')"
    }
    'test' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        Invoke-AndReport $w 'Verbindung testen' 5
    }
    'session' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        Invoke-AndReport $w 'WebSocket-Sitzung verbinden' 4
    }
    'live' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        $btn = Find-Name $w $LiveButton
        if (-not $btn) { "Knopf nicht gefunden: $LiveButton" } else { "Knopf enabled=$($btn.Current.IsEnabled)" }
        Invoke-LiveAndReport $w $LiveButton 40
    }
    'pwd' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        if ($Password) { Type-Secret $w 'Passwort' $Password } else { 'kein Passwort übergeben' }
    }
    'remember' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        $cb = Find-Name $w 'Passwort im Profil speichern'
        if (-not $cb) { 'Kästchen nicht gefunden' } else {
            $tp = $cb.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
            if ($tp.Current.ToggleState -ne [System.Windows.Automation.ToggleState]::On) { $tp.Toggle() }
            "Kästchen 'Passwort im Profil speichern' = $($tp.Current.ToggleState) (enabled=$($cb.Current.IsEnabled))"
        }
    }
    'profile' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        Set-Text $w 'Profilname' $ProfileName
        Invoke-Named $w 'Profil speichern'
        Start-Sleep -Seconds 3
        "Profile: $((Find-Name $w 'Gespeicherte Geräteprofile').Current.Name)"
    }
    'load' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        Invoke-AndReport $w 'Profile laden' 3
        $list = Find-Name $w 'Gespeicherte Geräteprofile'
        if (-not $list) { 'Profilliste nicht gefunden'; exit 1 }
        $items = $list.FindAll($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)))
        "Profile in der Liste: $($items.Count)"
    }
    'use' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        Invoke-Named $w 'Profile laden' | Out-Null
        Start-Sleep -Seconds 2
        $list = Find-Name $w 'Gespeicherte Geräteprofile'
        if (-not $list) { 'Profilliste nicht gefunden'; exit 1 }
        $itemCond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)
        $items = $list.FindAll($TS::Descendants, $itemCond)
        "Profile in der Liste: $($items.Count)"
        if ($items.Count -eq 0) { 'kein Profil vorhanden'; exit 1 }
        $first = $items[0]
        $first.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
        Start-Sleep -Milliseconds 500
        "ausgewählt: $($first.Current.Name)"
        Invoke-AndReport $w 'Profil übernehmen' 3
        $cb = Find-Name $w 'Passwort im Profil speichern'
        if ($cb) { "Kästchen 'Passwort im Profil speichern' = $((($cb.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)).Current.ToggleState))" }
    }
    'liveall' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        $c = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)
        $live = @($w.FindAll($TS::Descendants, $c) | Where-Object { $_.Current.Name -like 'Live-Steuerung:*' })
        "Live-Knöpfe gefunden: $($live.Count)"
        if ($null -eq (Read-ById $w 'NetworkLiveControlStatus')) {
            'Hinweis: Statusfeld nicht über AutomationId lesbar; Ausgabe erfolgt über die LiveRegion-Texte.'
        }
        Set-Text $w 'Zielwert der Lautstärke' $VolumeTarget | Out-Null
        Start-Sleep -Milliseconds 400
        "Zielwert der Lautstärke: $VolumeTarget"
        foreach ($b in $live) {
            $name = $b.Current.Name
            if (-not $b.Current.IsEnabled) { "$name | GESPERRT"; continue }
            try { $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
            catch { "$name | Klick fehlgeschlagen: $($_.Exception.Message)"; continue }
            $status = $null
            for ($i = 0; $i -lt 24; $i++) {
                Start-Sleep -Milliseconds 250
                $status = Read-ById $w 'NetworkLiveControlStatus'
                if ($null -eq $status) { break }
                if ($status -and $status -notmatch 'wird gesendet') { break }
            }
            if ($null -eq $status) { $status = (Get-LiveTexts $w) -join ' || ' }
            if ([string]::IsNullOrWhiteSpace($status)) { $status = '(leer)' }
            "$name | $status"
            Start-Sleep -Milliseconds 300
        }
    }
    'loadcheck' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        $before = Get-LiveTexts $w
        Invoke-Named $w 'Profile laden' | Out-Null
        Start-Sleep -Seconds 2
        $new = @(Get-LiveTexts $w | Where-Object { $before -notcontains $_ })
        if ($new.Count -eq 0) { 'Status: (keine neue Meldung)' } else { "Status: $($new -join ' || ')" }
        $take = Find-Name $w 'Profil übernehmen'
        if ($take) { "Profil übernehmen enabled=$($take.Current.IsEnabled)" } else { 'Profil übernehmen nicht gefunden' }
        $list = Find-Name $w 'Gespeicherte Geräteprofile'
        if ($list) {
            $sel = $list.GetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern).Current.GetSelection()
            "Auswahl nach Laden: $($sel.Count) -> $(($sel | ForEach-Object { $_.Current.Name }) -join ', ')"
        }
        $addr = Find-Edit $w 'Kodi HTTP-Adresse'
        if ($addr) { "Adresse nach Laden: '$($addr.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value)'" }
    }
    'multiprofile' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        $list = Find-Name $w 'Gespeicherte Geräteprofile'
        if (-not $list) { 'Profilliste nicht gefunden'; exit 1 }
        $itemCond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)
        Invoke-Named $w 'Profile laden' | Out-Null
        Start-Sleep -Seconds 2
        $items = @($list.FindAll($TS::Descendants, $itemCond))
        "Profile zu Beginn: $($items.Count) -> $((($items | ForEach-Object { $_.Current.Name }) -join ' | '))"
        if ($items.Count -lt 1) { 'Abbruch: kein Ausgangsprofil vorhanden.'; exit 1 }

        if (-not $SecondAddress) { 'Kein -SecondAddress übergeben (diese Datei enthält bewusst keine Adressvorgabe).'; exit 1 }
        Set-Text $w 'Profilname' $SecondName | Out-Null
        Set-Text $w 'Kodi HTTP-Adresse' $SecondAddress | Out-Null
        Start-Sleep -Milliseconds 400
        Invoke-Named $w 'Profil speichern' | Out-Null
        Start-Sleep -Seconds 3
        Invoke-Named $w 'Profile laden' | Out-Null
        Start-Sleep -Seconds 2
        $items = @($list.FindAll($TS::Descendants, $itemCond))
        "Profile nach dem Anlegen: $($items.Count) -> $((($items | ForEach-Object { $_.Current.Name }) -join ' | '))"

        $second = $items | Where-Object { $_.Current.Name -like "$SecondName*" } | Select-Object -First 1
        if (-not $second) { 'Abbruch: das zweite Profil steht nicht in der Liste.'; exit 1 }
        $second.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
        Start-Sleep -Milliseconds 500
        "ausgewählt: $($second.Current.Name)"
        Invoke-Named $w 'Profil übernehmen' | Out-Null
        Start-Sleep -Seconds 3
        "nach Übernehmen (zweites): Profilname='$(Read-Value $w 'Profilname')' Adresse='$(Read-Value $w 'Kodi HTTP-Adresse')'"

        $first = $items | Where-Object { $_.Current.Name -notlike "$SecondName*" } | Select-Object -First 1
        if ($first) {
            $first.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
            Start-Sleep -Milliseconds 500
            "ausgewählt: $($first.Current.Name)"
            Invoke-Named $w 'Profil übernehmen' | Out-Null
            Start-Sleep -Seconds 3
            "nach Übernehmen (erstes): Profilname='$(Read-Value $w 'Profilname')' Adresse='$(Read-Value $w 'Kodi HTTP-Adresse')'"
        }

        Invoke-Named $w 'Profile laden' | Out-Null
        Start-Sleep -Seconds 2
        $items = @($list.FindAll($TS::Descendants, $itemCond))
        $second = $items | Where-Object { $_.Current.Name -like "$SecondName*" } | Select-Object -First 1
        if ($second) {
            $second.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
            Start-Sleep -Milliseconds 400
            Invoke-Named $w 'Profil entfernen' | Out-Null
            Start-Sleep -Seconds 2
        }
        Invoke-Named $w 'Profile laden' | Out-Null
        Start-Sleep -Seconds 2
        $items = @($list.FindAll($TS::Descendants, $itemCond))
        "Profile nach dem Aufräumen: $($items.Count) -> $((($items | ForEach-Object { $_.Current.Name }) -join ' | '))"
    }

    'playback' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        "Gerät vor dem Klick: $(Get-PlayerSummary)"
        Invoke-LiveAndReport $w 'Live-Steuerung: Wiedergabe oder Pause'
        "Gerät danach (1. Klick): $(Get-PlayerSummary)"
        Start-Sleep -Seconds 1
        Invoke-LiveAndReport $w 'Live-Steuerung: Wiedergabe oder Pause'
        "Gerät danach (2. Klick): $(Get-PlayerSummary)"
        Start-Sleep -Seconds 1
        Invoke-LiveAndReport $w 'Live-Steuerung: Wiedergabe stoppen'
        "Gerät danach (Stopp): $(Get-PlayerSummary)"
    }

    'rpctest' {
        $a = Invoke-KodiRpc 'JSONRPC.Ping'
        if ($null -eq $a) { 'RPC: keine Antwort (null)' } else { "RPC: $($a.result)" }
        "Gerät: $(Get-PlayerSummary)"
    }

    'texts' {
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        $c = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
        foreach ($el in $w.FindAll($TS::Descendants, $c)) {
            $n = $el.Current.Name
            if ([string]::IsNullOrWhiteSpace($n) -or $n.Length -gt 400) { continue }
            "- $n"
        }
    }
    # Abnahme der Vega-Diagnose am installierten Paket: Version aus der Seitenleiste, Fähigkeitsliste
    # mit Grund, Live-Region-Feld und eine echte Prüfung gegen eine reservierte Adresse (kein Gerät).
    'vega' {
        if (-not (Get-Process -Name 'Kodimans.App' -ErrorAction SilentlyContinue)) {
            Start-Process -FilePath $exe | Out-Null
        }
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        "Fenstertitel: $($w.Current.Name)"
        "Seitenleiste: $(Read-VersionLabel $w)"
        Invoke-Named $w 'Vega OS (Diagnose)' | Out-Null
        Start-Sleep -Milliseconds 800
        $btn = Find-Name $w 'Eingegebene Adresse genau einmal prüfen'
        if (-not $btn) { 'Abbruch: die Seite Vega OS (Diagnose) ist nicht erreichbar.'; exit 1 }
        "Knopf Adresse-pruefen: enabled=$($btn.Current.IsEnabled), Button-Typ=$($btn.Current.ControlType.ProgrammaticName)"
        $live = Read-ById $w 'VegaDiagnosisStatus'
        if ($null -eq $live) { 'Abbruch: das Live-Region-Feld VegaDiagnosisStatus fehlt.'; exit 1 }
        "Live-Region-Feld VegaDiagnosisStatus: vorhanden (Text: '$live')"
        $caps = Find-Name $w 'Fähigkeiten und Sperren für Vega OS'
        if (-not $caps) { 'Abbruch: die Fähigkeitsliste fehlt.'; exit 1 }
        $tc = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
        $texts = @($caps.FindAll($TS::Descendants, $tc) | ForEach-Object { $_.Current.Name } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        $rows = 0; $withReason = 0
        for ($i = 0; $i -lt $texts.Count; $i++) {
            if ($texts[$i] -like '*· verfügbar' -or $texts[$i] -like '*· gesperrt') {
                $rows++
                $reason = if ($i + 1 -lt $texts.Count) { $texts[$i + 1] } else { '' }
                if (-not [string]::IsNullOrWhiteSpace($reason)) { $withReason++ }
                "  - $($texts[$i])"
            }
        }
        "Fähigkeitszeilen: $rows, davon mit genanntem Grund: $withReason"
        if ($rows -eq 0 -or $withReason -ne $rows) { 'Abbruch: Zeilen ohne Grund oder Liste leer.'; exit 1 }
        Set-Text $w 'Adresse des Geräts als IPv4 oder Name' $VegaHost | Out-Null
        Set-Text $w 'Port des Geräts' $VegaPort | Out-Null
        "Eingetragen: $VegaHost Port $VegaPort (reservierter TEST-NET-1-Bereich, kein Gerät im Netz)"
        $before = $live
        Invoke-Named $w 'Eingegebene Adresse genau einmal prüfen' | Out-Null
        $after = $before
        for ($i = 0; $i -lt 40; $i++) {
            Start-Sleep -Milliseconds 500
            $after = Read-ById $w 'VegaDiagnosisStatus'
            if ($after -and $after -ne $before) { break }
        }
        "Status nach der Prüfung: $after"
        if (-not $after -or $after -eq $before) { 'Abbruch: der Status hat sich nicht geändert.'; exit 1 }
    }

    # Abnahme der Gerätesuche am installierten Paket: Statusfeld, echte SSDP-Anfrage und Liste.
    # Eine leere Liste ist kein Fehler: SSDP bleibt im eigenen Subnetz, und ohne DIAL-Antwort
    # findet die Suche nichts. Geprüft wird, dass sich der Status ändert und die Liste lesbar ist.
    'discovery' {
        if (-not (Get-Process -Name 'Kodimans.App' -ErrorAction SilentlyContinue)) {
            Start-Process -FilePath $exe | Out-Null
        }
        $w = Get-AppWindow; if (-not $w) { 'Fenster nicht gefunden'; exit 1 }
        "Fenstertitel: $($w.Current.Name)"
        "Seitenleiste: $(Read-VersionLabel $w)"
        Invoke-Named $w 'Fire TV (ADB)' | Out-Null
        Start-Sleep -Milliseconds 800
        $live = Read-ById $w 'FireTvDiscoveryStatus'
        if ($null -eq $live) { 'Abbruch: das Live-Region-Feld FireTvDiscoveryStatus fehlt.'; exit 1 }
        "Live-Region-Feld FireTvDiscoveryStatus: vorhanden (Text: '$live')"
        $btn = Find-Name $w 'Geräte im lokalen Netz suchen'
        if (-not $btn) { 'Abbruch: der Suchknopf ist nicht erreichbar.'; exit 1 }
        "Knopf Geräte-suchen: enabled=$($btn.Current.IsEnabled)"
        $btn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        $after = $null
        for ($i = 0; $i -lt 40; $i++) {
            Start-Sleep -Milliseconds 500
            $after = Read-ById $w 'FireTvDiscoveryStatus'
            if ($after -and -not $after.StartsWith('Suche läuft')) { break }
        }
        "Status nach der Suche: $after"
        if (-not $after -or $after -notmatch 'Kandidat|Keine Antwort|konnte nicht gesendet|abgebrochen') {
            'Abbruch: kein fester Endstatus nach der Suche.'; exit 1
        }
        $list = Find-Name $w 'Im Netz gefundene Geräte'
        if (-not $list) { 'Abbruch: die Kandidatenliste ist nicht erreichbar.'; exit 1 }
        $li = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)
        $count = @($list.FindAll($TS::Descendants, $li)).Count
        "Listeneinträge: $count"
        for ($k = 0; $k -lt $count; $k++) {
            $entries = @($list.FindAll($TS::Descendants, $li))
            if ($k -ge $entries.Count) { break }
            $entry = $entries[$k]
            $name = $entry.Current.Name
            try { $entry.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select() }
            catch { "  Auswahl nicht möglich: $name"; continue }
            Start-Sleep -Milliseconds 300
            $detail = Find-Name $w 'Gerätebeschreibung des gewählten Kandidaten laden'
            if (-not $detail -or -not $detail.Current.IsEnabled) { "  Details-Knopf gesperrt für: $name"; continue }
            $detail.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
            $text = $null
            for ($j = 0; $j -lt 24; $j++) {
                Start-Sleep -Milliseconds 500
                $text = Read-ById $w 'FireTvDiscoveryStatus'
                if ($text -and -not $text.StartsWith('Gerätebeschreibung wird gelesen')) { break }
            }
            "  $name -> $text"
        }
    }

    'close' {
        $p = Get-Process -Name 'Kodimans.App' -ErrorAction SilentlyContinue
        if ($p) { $p.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2; 'geschlossen' } else { 'lief nicht' }
    }
}
