param(
    [string]$Godot,
    [string]$DriveFolder,
    [string]$Archives,
    [switch]$Check
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if (-not $Godot) {
    $Godot = (Get-ChildItem -LiteralPath (Join-Path $HOME 'Godot') -Recurse -File -Filter 'Godot_v4.5.1-stable_mono_win64.exe' -ErrorAction SilentlyContinue |
        Select-Object -First 1).FullName
    if (-not $Godot) { $Godot = 'godot' }
}
$engine = (Get-Command -Name $Godot -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$models = Join-Path $PSScriptRoot 'assets/models'
$expected = [ordered]@{
    'male-assasin' = '72c51b81d55dc5f7cdc843d1eecd2cb1a1a9d976f7f29615b5cb6414fa134fe0'
    'varkhen-the-obsidian-oathbreaker' = 'afc6afc5bfbd6021a6ebd51fa25129f397dc63e4c15574b0233310efd1a55252'
    'grim-knight-the-noble-revenant' = 'fa435bc9e126395ef2c6a47ccb4691811ca046a47fb327f3405de0cad39dcdbe'
}
$listing = $null
$stage = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N'))
try {
    New-Item -Path $stage -ItemType Directory | Out-Null
    New-Item -Path $models -ItemType Directory -Force | Out-Null
    foreach ($key in $expected.Keys) {
        $dest = Join-Path $models $key
        $local = Get-ChildItem -LiteralPath $dest -Recurse -File -ErrorAction SilentlyContinue |
            Where-Object { $_.Extension -in @('.glb', '.gltf', '.fbx') } | Select-Object -First 1
        if ($local) { continue }
        $archive = "$key.zip"
        if ($Archives) {
            $zip = Join-Path $Archives $archive
        } elseif ($DriveFolder) {
            if (!$listing) {
                if ($DriveFolder -notmatch '^https://drive\.google\.com/drive/folders/([A-Za-z0-9_-]+)') {
                    throw 'Use a Google Drive folder URL.'
                }
                $folderId = $Matches[1]
                $curl = if ($env:OS -eq 'Windows_NT') { 'curl.exe' } else { 'curl' }
                $page = Join-Path $stage 'folder.html'
                & $curl --fail --silent --show-error --location --retry 2 "https://drive.google.com/drive/folders/$folderId" --output $page
                if ($LASTEXITCODE) { throw 'Drive folder request failed. You can also use -Archives with a local folder.' }
                $listing = [IO.File]::ReadAllText($page)
            }
            $pattern = 'data-id="([A-Za-z0-9_-]{20,})"(?:(?!data-id=).){0,5000}?' + [regex]::Escape($archive)
            $match = [regex]::Match($listing, $pattern, [Text.RegularExpressions.RegexOptions]::Singleline)
            if (!$match.Success) { throw "Drive did not list $archive. Use -Archives with a local folder containing the three ZIPs." }
            $id = $match.Groups[1].Value
            $zip = Join-Path $stage $archive
            Write-Host "Downloading $archive"
            & $curl --fail --location --retry 2 "https://drive.usercontent.google.com/download?id=$id&export=download&confirm=t" --output $zip
            if ($LASTEXITCODE) { throw "Download failed for $archive." }
        } else {
            throw "Missing $key. Run once with -DriveFolder URL or -Archives PATH. No files were downloaded."
        }
        if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expected[$key]) {
            throw "$archive did not match the verified asset. Extraction cancelled."
        }
        $temp = Join-Path $stage $key
        Expand-Archive -LiteralPath $zip -DestinationPath $temp
        if (Test-Path $dest) {
            if (Get-ChildItem -LiteralPath $dest -Force) { throw "Preserving existing files at $dest. Move them before retrying." }
            Remove-Item -LiteralPath $dest
        }
        Move-Item -LiteralPath $temp -Destination $dest
    }
} finally {
    if (Test-Path $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
& "$PSScriptRoot/build-offline.ps1" -Godot $engine
if ($LASTEXITCODE) { throw 'MagiKill build failed.' }
if ($Check) {
    $console = $engine -replace 'win64\.exe$', 'win64_console.exe'
    if (!(Test-Path $console)) { $console = $engine }
    & $console --headless --path . --fixed-fps 60 -- --smoke-test --require-models
    if ($LASTEXITCODE) { throw 'Gameplay checks failed.' }
} else {
    & $engine --path .
}
