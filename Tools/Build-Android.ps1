param(
    [string]$UnityPath,
    [string]$NdkPath,
    [string]$ExportDirectory = (Join-Path ([IO.Path]::GetTempPath()) ('TopDownAndroid-' + [Guid]::NewGuid().ToString('N'))),
    [switch]$LanDevelopment
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $UnityPath) {
    $versionLine = Get-Content -LiteralPath (Join-Path $projectRoot 'ProjectSettings/ProjectVersion.txt') |
        Where-Object { $_ -match '^m_EditorVersion: ' } | Select-Object -First 1
    $version = $versionLine -replace '^m_EditorVersion: ', ''
    $UnityPath = Join-Path (Split-Path -Parent $projectRoot) "$version/Editor/Unity.exe"
}
$UnityPath = (Resolve-Path -LiteralPath $UnityPath).Path
$exportRoot = [IO.Path]::GetFullPath($ExportDirectory)
if ($exportRoot -match '[^\x00-\x7F]') { throw 'ExportDirectory must have an ASCII-only path.' }
if (Test-Path -LiteralPath $exportRoot) { throw "Choose a new, empty export location: $exportRoot" }

$androidTools = Join-Path (Split-Path -Parent $UnityPath) 'Data/PlaybackEngines/AndroidPlayer'
if ($NdkPath) {
    $ndkRoot = (Resolve-Path -LiteralPath $NdkPath).Path
}
else {
    $ndkCandidates = @(
        (Join-Path $androidTools 'NDK')
        (Join-Path $androidTools 'SDK/ndk/27.2.12479018')
        (Join-Path $projectRoot 'Library/AndroidToolchain/android-ndk-r27c')
        (Join-Path $env:LOCALAPPDATA 'TopDownGameToolchain/android-ndk-r27c')
    )
    $ndkRoot = $ndkCandidates | Where-Object {
        Test-Path -LiteralPath (Join-Path $_ 'source.properties')
    } | Select-Object -First 1
}
if (-not $ndkRoot -or
    -not (Test-Path -LiteralPath (Join-Path $ndkRoot 'source.properties')) -or
    (Get-Content -LiteralPath (Join-Path $ndkRoot 'source.properties') -Raw) -notmatch '(?m)^Pkg\.Revision\s*=\s*27\.2\.12479018\s*$') {
    throw 'Install Android NDK r27c (27.2.12479018) and provide its folder via -NdkPath.'
}
$aliases = @{
    'android-ndk-r27c' = $ndkRoot
    'ndkRootPath' = $ndkRoot
    'sdkRootPath' = (Join-Path $androidTools 'SDK')
    'jdkRootPath' = (Join-Path $androidTools 'OpenJDK')
    'gradlePath' = (Join-Path $androidTools 'Tools/gradle')
}
foreach ($target in $aliases.Values) {
    if (-not (Test-Path -LiteralPath $target -PathType Container)) { throw "Missing Android tool: $target" }
}

New-Item -ItemType Directory -Path $exportRoot | Out-Null
foreach ($folder in @('Assets', 'Packages', 'ProjectSettings', 'Library')) {
    $source = Join-Path $projectRoot $folder
    if (-not (Test-Path -LiteralPath $source)) { continue }
    $copyArgs = @($source, (Join-Path $exportRoot $folder), '/E', '/COPY:DAT', '/DCOPY:T', '/R:1', '/W:1', '/MT:8', '/NFL', '/NDL', '/NJH', '/NJS', '/NP')
    if ($folder -eq 'Assets') { $copyArgs += @('/XD', (Join-Path $source 'Screenshots')) }
    if ($folder -eq 'Library') { $copyArgs += @('/XD', (Join-Path $source 'AndroidToolchain')) }
    & robocopy @copyArgs
    if ($LASTEXITCODE -ge 8) { throw "Copy of $folder failed with code $LASTEXITCODE. Export retained: $exportRoot" }
}
$aliasRoot = Join-Path $exportRoot 'Library/AndroidToolchain'
New-Item -ItemType Directory -Path $aliasRoot -Force | Out-Null
foreach ($entry in $aliases.GetEnumerator()) {
    New-Item -ItemType Junction -Path (Join-Path $aliasRoot $entry.Key) -Target $entry.Value | Out-Null
}

$logDirectory = Join-Path $projectRoot 'Logs'
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
$buildName = if ($LanDevelopment) { 'Android-LAN' } else { 'Android' }
$entryPoint = if ($LanDevelopment) { 'BuildBatchLan' } else { 'BuildBatch' }
$apkFile = "TanTichNhatThuc-$buildName.apk"
$buildFolder = "Builds/$buildName"
$logPath = Join-Path $logDirectory ($buildName + 'Batch-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
Write-Output "Building in $exportRoot. Log: $logPath"
$unityArgs = @('-batchmode', '-nographics', '-projectPath', ('"' + $exportRoot + '"'), '-buildTarget', 'Android', '-executeMethod', "TopDownGame.EditorTools.AndroidApkBuilder.$entryPoint", '-quit', '-logFile', ('"' + $logPath + '"'))
$previousNdkPath = $env:TOPDOWN_ANDROID_NDK_ROOT
try {
    $env:TOPDOWN_ANDROID_NDK_ROOT = $ndkRoot
    $process = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -WindowStyle Hidden -PassThru -Wait
}
finally {
    $env:TOPDOWN_ANDROID_NDK_ROOT = $previousNdkPath
}
$statusPath = Join-Path $exportRoot 'Logs/AndroidBuildStatus.txt'
if (Test-Path -LiteralPath $statusPath) { Copy-Item -LiteralPath $statusPath -Destination $logDirectory -Force }
$summaryPath = Join-Path $exportRoot "$buildFolder/BuildSummary.txt"
$apkPath = Join-Path $exportRoot "$buildFolder/$apkFile"
if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $summaryPath) -or
    (Get-Content -LiteralPath $summaryPath -Raw) -notmatch '^Succeeded;' -or -not (Test-Path -LiteralPath $apkPath)) {
    throw "Android build failed. See $logPath. Export retained: $exportRoot"
}
$outputDirectory = Join-Path $projectRoot $buildFolder
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
Copy-Item -LiteralPath $apkPath, $summaryPath -Destination $outputDirectory -Force
$outputApk = Join-Path $outputDirectory $apkFile
$hash = (Get-FileHash -LiteralPath $outputApk -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText($outputApk + '.sha256', "$hash  $apkFile`n")
Write-Output "APK: $outputApk"
Write-Output "SHA256: $hash"
Write-Output "Export cache retained: $exportRoot"
