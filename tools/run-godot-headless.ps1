[CmdletBinding()]
param(
    [string]$Scene = "",
    [switch]$SingleThreaded,
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$GodotArguments = @()
)

$ErrorActionPreference = "Stop"

$workspaceRoot = Split-Path -Parent $PSScriptRoot
$projectRoot = Join-Path $workspaceRoot "dack"
$godotExecutable = Join-Path $workspaceRoot "Godot_v4.7.1-stable_mono_win64\Godot_v4.7.1-stable_mono_win64_console.exe"
$logDirectory = Join-Path $projectRoot ".godot\headless-logs"

if (-not (Test-Path -LiteralPath $godotExecutable)) {
    throw "Godot console executable not found: $godotExecutable"
}

New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss-fff"
$logPath = Join-Path $logDirectory "godot-headless-$timestamp.log"

$launchArguments = @(
    "--headless"
    "--audio-driver"
    "Dummy"
    "--path"
    $projectRoot
    "--log-file"
    $logPath
)

if ($SingleThreaded) {
    $launchArguments += "--single-threaded-scene"
}

if (-not [string]::IsNullOrWhiteSpace($Scene)) {
    $launchArguments += $Scene
}

$launchArguments += $GodotArguments

Write-Host "DACK headless log: $logPath"
& $godotExecutable @launchArguments
$exitCode = $LASTEXITCODE

if ($exitCode -ne 0) {
    Write-Error "Godot headless run failed with exit code $exitCode. Log: $logPath"
}

exit $exitCode
