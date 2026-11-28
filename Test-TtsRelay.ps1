<#
.SYNOPSIS
    Sends one test message to the DCS TTS Relay (UDP, same JSON as Basic.SayViaRelay) -- no DCS needed.
.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File "D:\repos\DcsTtsRelay\Test-TtsRelay.ps1"
.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File "D:\repos\DcsTtsRelay\Test-TtsRelay.ps1" -Text "Marshal check" -Freq 305 -Voice "Microsoft David Desktop"
.NOTES
    The relay must be running (tray icon). Listen in SRS on the frequency. Result: the relay log
    (%LOCALAPPDATA%\GreenFlashSoftware\DcsTtsRelay\DcsTtsRelay.log, or tray icon > Open log).
#>
param(
    [string]$Text      = 'Hello world. This is the D C S text to speech relay, tested from the command line.',
    [string]$Freq      = '305',
    [string]$Mod       = 'AM',
    [int]   $Coalition = 2,
    [string]$Name      = 'TTS Test',
    [string]$Voice     = '',
    [string]$Gender    = 'male',
    [string]$Culture   = 'en-US',
    [int]   $Port      = 5019,
    [int]   $Count     = 1
)

$msg = [ordered]@{ command = 'say'; text = $Text; freq = $Freq; mod = $Mod; coalition = $Coalition; name = $Name;
                   gender = $Gender; culture = $Culture; server_name = 'Test-TtsRelay.ps1' }
if ($Voice) { $msg.voice = $Voice }

$udp = New-Object System.Net.Sockets.UdpClient
try {
    for ($i = 1; $i -le $Count; $i++) {
        $m = [ordered]@{}                                  # a copy (OrderedDictionary has no Clone in Windows PowerShell)
        foreach ($k in $msg.Keys) { $m[$k] = $msg[$k] }
        if ($Count -gt 1) { $m.text = "$Text Message $i of $Count." }
        $json  = $m | ConvertTo-Json -Compress
        $bytes = [Text.Encoding]::UTF8.GetBytes($json)
        [void]$udp.Send($bytes, $bytes.Length, '127.0.0.1', $Port)
        Write-Host "sent to 127.0.0.1:$Port -> $json"
    }
}
finally { $udp.Close() }

if (-not (Get-Process -Name DcsTtsRelay -ErrorAction SilentlyContinue)) {
    Write-Host 'WARNING: DcsTtsRelay is not running -- nobody is listening.' -ForegroundColor Yellow
}
