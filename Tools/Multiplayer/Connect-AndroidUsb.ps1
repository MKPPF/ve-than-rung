param(
    [string]$AdbPath = 'adb',
    [string]$Serial,
    [ValidateRange(1, 65535)][int]$HostPort = 18765,
    [ValidateRange(1, 65535)][int]$PhonePort = 8765
)

$ErrorActionPreference = 'Stop'
$hostAddress = "http://127.0.0.1:$HostPort"
$phoneAddress = "http://127.0.0.1:$PhonePort"
$server = Invoke-RestMethod -Uri "$hostAddress/health" -TimeoutSec 6
if (-not $server.ok -or -not $server.serverId) {
    throw 'The running matchmaking server has no server ID. Update the Docker service first.'
}

$devices = & $AdbPath devices
if ($LASTEXITCODE -ne 0) { throw 'Could not read connected Android devices.' }
$ready = @($devices | ForEach-Object {
    if ($_ -match '^(\S+)\s+device\s*$') { $Matches[1] }
})
if (-not $Serial) {
    if ($ready.Count -ne 1) { throw 'Connect and authorize one Android phone, or supply -Serial.' }
    $Serial = $ready[0]
}
if ($Serial -notin $ready) { throw 'The selected Android device is not connected and authorized.' }

& $AdbPath -s $Serial reverse "tcp:$PhonePort" "tcp:$HostPort"
if ($LASTEXITCODE -ne 0) { throw 'ADB could not set the USB forwarding.' }

$healthRequest = ('{{ printf "GET /health HTTP/1.0\r\n\r\n"; sleep 1; }} | toybox nc -w 5 127.0.0.1 {0}' -f $PhonePort)
$phone = & $AdbPath -s $Serial shell $healthRequest
if ($LASTEXITCODE -ne 0 -or -not ($phone -match [regex]::Escape($server.serverId))) {
    throw 'The Android and Windows addresses did not reach the same server.'
}

Write-Output "Windows: $hostAddress"
Write-Output "Android: $phoneAddress"
Write-Output "Server ID: $($server.serverId.Substring(0, [Math]::Min(8, $server.serverId.Length)))"
