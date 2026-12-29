# Step 1 (default): packs a stage, unpacks the ZIP again, compares every file and runs the native contracts on the unpacked copy.
# Step 2 (-Publish): copies that very ZIP with changelog and owner instructions to releases\testing\v<version>. Never overwrites a release.
param([Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Stage,[switch]$Publish)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path; Set-Location $root
$version='0.3.0-dev.5'; $name="Ridas.OreMonitor-$version.zip"; $b="$root\build\R2"; $source="$b\stage\$Stage"; $pack="$b\pack\$Stage"; $zip="$pack\$name"; $checked="$pack\checked"
$expected='mod.config','plugin_Ridas.OreMonitor.dll','BlockPreview/Ridas.OreMonitor.png','OreMonitor/Menu_256.png','OreMonitor/oremonitor_assets','Xml/Items.xml','Xml/TerrainData.xml','Xml/ManufacturerRecipes.xml' | ForEach-Object { "Ridas.OreMonitor/1/$_" }
function Get-PayloadManifest([string]$folder) {
    $lines=foreach($f in Get-ChildItem -File -Force -Recurse -LiteralPath $folder){
        $relative=[IO.Path]::GetRelativePath($folder,$f.FullName).Replace('\','/')
        if($relative -cnotin $expected -or $f.Length -lt 1){throw "Unexpected file $relative"}
        "$((Get-FileHash -LiteralPath $f.FullName).Hash)  $relative"
    }
    if(@($lines).Count -ne $expected.Count){throw "Expected $($expected.Count) files"}
    $lines | Sort-Object
}
if(-not $Publish){
    if(Test-Path -LiteralPath $pack){throw "Already packed: $pack"}
    New-Item -ItemType Directory $pack | Out-Null
    $before=Get-PayloadManifest $source
    [IO.Compression.ZipFile]::CreateFromDirectory($source,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
    $archive=[IO.Compression.ZipFile]::OpenRead($zip); try{ $names=@($archive.Entries.FullName) } finally { $archive.Dispose() }
    if(Compare-Object $expected $names -CaseSensitive){throw 'Unexpected archive layout'}
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,$checked)
    if(Compare-Object $before (Get-PayloadManifest $checked) -CaseSensitive){throw 'The archive changed a file'}
    $before | Set-Content "logs\R2\package-$version-files.sha256"
    & "$b\native\Release\net10.0\Native.exe" 'X:\Steam\steamapps\common\FortressCraft  Phoenix' "$checked\Ridas.OreMonitor\1" "$b\dev4\Ridas.OreMonitor\1" | Tee-Object "logs\R2\native-extracted-$Stage.log" | Select-String 'FAIL|RESULT'
    if($LASTEXITCODE){throw 'Native contracts failed on the unpacked package'}
    $before; "packed $zip, $((Get-Item $zip).Length) bytes"; return
}
$release="$root\releases\testing\v$version"
if(Test-Path -LiteralPath $release){throw "Release exists: $release"}
if(-not (Test-Path -LiteralPath $zip)){throw "Pack the stage first: $Stage"}
New-Item -ItemType Directory $release | Out-Null
Copy-Item $zip $release
Copy-Item docs\CHANGELOG_dev5.md "$release\CHANGELOG.md"
Copy-Item docs\OWNER_INSTRUCTIONS_dev5_LT.md "$release\OWNER_INSTRUCTIONS_LT.md"
Get-ChildItem $release -File | Sort-Object Name | ForEach-Object {"$((Get-FileHash $_.FullName).Hash)  $($_.Name)"} | Set-Content -LiteralPath "$release\SHA256SUMS.txt" -Encoding ascii
foreach($line in Get-Content "$release\SHA256SUMS.txt"){ $sha,$file=$line -split '  ',2; if((Get-FileHash -LiteralPath "$release\$file").Hash -cne $sha){throw "Hash mismatch $file"} }
Get-Content "$release\SHA256SUMS.txt"; "released $release"
