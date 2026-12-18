param([string]$Godot = "godot")
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$exe = (Get-Command $Godot -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$source = Join-Path (Split-Path $exe) "GodotSharp/Tools/nupkgs"
if (!(Test-Path (Join-Path $source "Godot.NET.Sdk.4.5.1.nupkg"))) {
    throw "Pass the full path to the Godot 4.5.1 .NET executable with -Godot."
}
New-Item -ItemType Directory -Force -Path ".godot/offline" | Out-Null
Copy-Item (Join-Path $source "*.nupkg") ".godot/offline" -Force
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
dotnet build
exit $LASTEXITCODE
