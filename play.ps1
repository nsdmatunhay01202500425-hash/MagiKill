param(
    [string]$Godot,
    [string]$DriveFolder,
    [string]$Archives,
    [switch]$Check,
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
$bundle = 'magikill_full_roster_bundle.zip'
$expected = 'd45dd19bdcff1a779aa712825f9de2e1b667aa3a744e50cc82ba3f162ff2a666'
$required = @('player_assassin_rigged','varkhen_aura_knight_rigged','grim_knight_mage_rigged',
    'kings_demon_necromancer_rigged','undead_marksman_rigged','cursed_soldier_rigged','scourger_beast_rigged',
    'arcane_revolver','medieval_longsword','stone_ruin_wall','dark_oak_tree','watchtower') |
    ForEach-Object { "models/$_.glb" }
$required += @('textures/aura_ember_particle.png','textures/aura_wisp_ribbon.png',
    'textures/magic_circle_fire.png','textures/magic_circle_lightning.png')
if (Test-Path -LiteralPath 'assets/models/scourger_beast_rigged.zip') {
    $required = $required | Where-Object { $_ -ne 'models/scourger_beast_rigged.glb' }
}
$missing = @($required | Where-Object { -not (Test-Path -LiteralPath "assets/$_") })
if ($missing.Count) {
    $stage = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
    try {
        New-Item -Path $stage -ItemType Directory | Out-Null
        if ($Archives) {
            $zip = if (Test-Path -LiteralPath $Archives -PathType Leaf) { $Archives } else { Join-Path $Archives $bundle }
        } elseif ($DriveFolder) {
            if ($DriveFolder -notmatch '^https://drive\.google\.com/drive/folders/([A-Za-z0-9_-]+)') { throw 'Expected Drive folder URL.' }
            $folder = $Matches[1]
            $curl = if ($env:OS -eq 'Windows_NT') { 'curl.exe' } else { 'curl' }
            $page = Join-Path $stage 'folder.html'
            & $curl --fail --silent --show-error --location --retry 2 "https://drive.google.com/drive/folders/$folder" --output $page
            if ($LASTEXITCODE) { throw 'Cannot list Drive folder. Use -Archives with a local ZIP.' }
            $pattern = 'data-id="([A-Za-z0-9_-]{20,})"(?:(?!data-id=).){0,5000}?' + [regex]::Escape($bundle)
            $match = [regex]::Match([IO.File]::ReadAllText($page),$pattern,[Text.RegularExpressions.RegexOptions]::Singleline)
            if (!$match.Success) { throw "Cannot find $bundle in shared folder." }
            $id = $match.Groups[1].Value
            $zip = Join-Path $stage $bundle
            & $curl --fail --location --retry 2 "https://drive.usercontent.google.com/download?id=$id&export=download&confirm=t" --output $zip
            if ($LASTEXITCODE) { throw 'Cannot retrieve ZIP. Use -Archives with a local ZIP.' }
        } else { throw "Missing full roster assets. Use -Archives with $bundle or -DriveFolder with the shared folder URL." }
        if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expected) { throw 'Unexpected roster bundle checksum.' }
        $src = Join-Path $stage 'roster'
        Expand-Archive -LiteralPath $zip -DestinationPath $src
        foreach ($file in $missing) {
            $dest = Join-Path $PSScriptRoot "assets/$file"
            New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
            Copy-Item -LiteralPath (Join-Path $src $file) -Destination $dest
        }
    } finally {
        if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    }
}
& "$PSScriptRoot/build-offline.ps1" -Godot $engine
if ($LASTEXITCODE) { throw 'MagiKill build failed.' }
if ($Check) {
    $console = $engine -replace 'win64\.exe$', 'win64_console.exe'
    if (!(Test-Path $console)) { $console = $engine }
    & $console --headless --path . --fixed-fps 60 -- --smoke-test
    if ($LASTEXITCODE) { throw 'Gameplay checks failed.' }
} elseif ($Inspect) {
    & $engine --path . --windowed --resolution 1280x720 --position '40,40' -- --inspect-models
} else {
    & $engine --path . --windowed --resolution 1280x720 --position '40,40'
}
