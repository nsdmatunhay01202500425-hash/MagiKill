param(
    [string]$Godot,
    [switch]$Check,
    [switch]$Arena,
    [switch]$Motion,
    [switch]$Inspect
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if (-not $Godot) {
    $Godot = (Get-ChildItem -LiteralPath (Join-Path $HOME 'Godot') -Recurse -File -Filter 'Godot_v4.5.1-stable_mono_win64.exe' -ErrorAction SilentlyContinue |
        Select-Object -First 1).FullName
    if (-not $Godot) { $Godot = 'godot' }
}
$engine = (Get-Command -Name $Godot -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$required = @('player_assassin_rigged','varkhen_aura_knight_rigged','grim_knight_mage_rigged',
    'kings_demon_necromancer_rigged','undead_marksman_rigged','cursed_soldier_rigged','scourger_beast_rigged',
    'arcane_revolver','stone_sword','demon_sword','gold_spear','egyptian_spear','stone_ruin_wall','dark_oak_tree','watchtower') |
    ForEach-Object { "models/$_.glb" }
$required += @('textures/aura_ember_particle.png','textures/aura_wisp_ribbon.png',
    'textures/magic_circle_fire.png','textures/magic_circle_lightning.png')
if ((Test-Path -LiteralPath 'assets/models/scourger_beast_rigged.zip.001') -and
    (Test-Path -LiteralPath 'assets/models/scourger_beast_rigged.zip.002')) {
    $required = $required | Where-Object { $_ -ne 'models/scourger_beast_rigged.glb' }
}
$missing = @($required | Where-Object { -not (Test-Path -LiteralPath "assets/$_") })
if ($missing.Count) {
    throw "Extract the complete MagiKill archive. Missing files: $($missing -join ', ')"
}
& "$PSScriptRoot/build-offline.ps1" -Godot $engine
if ($LASTEXITCODE) { throw 'MagiKill build failed.' }
if ($Check) {
    $console = $engine -replace 'win64\.exe$', 'win64_console.exe'
    if (!(Test-Path $console)) { $console = $engine }
    & $console --headless --path . --fixed-fps 60 -- --smoke-test
    if ($LASTEXITCODE) { throw 'Gameplay checks failed.' }
} elseif ($Arena) {
    & $engine --path . --windowed --resolution 1280x720 --position '40,40' -- --arena
} elseif ($Motion) {
    & $engine --path . --windowed --resolution 1280x720 --position '40,40' -- --motion-reel
} elseif ($Inspect) {
    & $engine --path . --windowed --resolution 1280x720 --position '40,40' -- --inspect-models
} else {
    & $engine --path . --windowed --resolution 1280x720 --position '40,40'
}
