param([Parameter(Mandatory)][string]$StageName)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
if($root -ne (Get-Location).Path -or $StageName -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Run from the project root with a stage name.'}
$version='0.3.0-dev.4'
$paths=@("$root\releases\v$version","$root\releases\testing\v$version")
$zipName="Ridas.OreMonitor-$version.zip"
$b="$root\build\R1"
$stage="$b\$StageName"
$extract="$b\checked_$StageName"
$game='X:\Steam\steamapps\common\FortressCraft  Phoenix'
foreach($path in $paths+@($extract)){ if(Test-Path -LiteralPath $path){throw "Already allocated $path"} }
$expected=@('mod.config','plugin_Ridas.OreMonitor.dll','BlockPreview/Ridas.OreMonitor.png','OreMonitor/Menu_256.png','OreMonitor/oremonitor_assets','Xml/Items.xml','Xml/TerrainData.xml','Xml/ManufacturerRecipes.xml') | ForEach-Object { "Ridas.OreMonitor/1/$_" }
function Get-PayloadManifest([string]$folder) {
    $files=Get-ChildItem -File -Force -Recurse -LiteralPath $folder
    $result=foreach($file in $files){
        $relative=[IO.Path]::GetRelativePath($folder,$file.FullName).Replace('\','/')
        if ($relative -cnotin $expected -or $file.Length -lt 1) {throw "Unexpected payload $relative"}
        "$((Get-FileHash -LiteralPath $file.FullName).Hash)  $relative"
    }
    if($result.Count -ne $expected.Count){throw 'Invalid file count'}
    $result | Sort-Object
}
function Test-NativeContracts([string]$folder,[string]$log) {
    dotnet run --project tests/R1 -c Release -- "$game" "$folder/Ridas.OreMonitor/1" | Tee-Object -FilePath $log
    if($LASTEXITCODE -ne 0 -or @(Select-String -Path $log -Pattern '^PASS ').Count -lt 27){throw 'Native test failure'}
}
function Test-VersionFolder([string]$folder){
    foreach ($line in Get-Content -LiteralPath "$folder\SHA256SUMS.txt"){
        $sha,$file=$line -split '  ',2
        if((Get-FileHash -LiteralPath "$folder\$file").Hash -cne $sha){throw "Hash mismatch $file"}
    }
    if(@(Get-ChildItem -LiteralPath $folder -Force).Count -ne 4){throw 'Unexpected version directory'}
    Write-Output "Verified $folder\$zipName"
}
$manifest=Get-PayloadManifest $stage
$manifest | Set-Content "logs/R1/packaged-files.sha256"
Test-NativeContracts $stage "logs/R1/prepack-native.log"
python tests/R1/images.py
if($LASTEXITCODE){throw 'Render checks failed'}
$render=Get-Content logs/R1/visual05.log -Raw
if($render -notmatch 'R1 VISUAL RUN COMPLETE' -or $render -notmatch 'R1 GPU NVIDIA GeForce RTX 4090 Direct3D12' -or $render -match 'NullGfxDevice|Shader error|InvalidDataException' -or $render -notmatch 'return code 0'){throw 'HDRP proof incomplete'}
$release=$paths[0]
New-Item -ItemType Directory $release | Out-Null
$zip="$release\$zipName"
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try {
    $names=@($archive.Entries.FullName)
    if($names.Count -ne $expected.Count -or (Compare-Object $expected $names -CaseSensitive)){throw 'Unexpected archive layout'}
} finally { $archive.Dispose() }
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$extract)
$actual=Get-PayloadManifest $extract
if(Compare-Object $manifest $actual -CaseSensitive){throw 'Archive changed payload'}
Test-NativeContracts $extract 'logs/R1/extracted-native.log'
Copy-Item docs/CHANGELOG_dev4.md "$release\CHANGELOG.md"
Copy-Item docs/OWNER_INSTRUCTIONS_dev4_LT.md "$release\OWNER_INSTRUCTIONS_LT.md"
Get-ChildItem $release -File | Sort-Object Name | ForEach-Object {"$((Get-FileHash $_.FullName).Hash)  $($_.Name)"} | Set-Content -LiteralPath "$release\SHA256SUMS.txt" -Encoding ascii
Test-VersionFolder $release
New-Item -ItemType Directory $paths[1] | Out-Null
foreach($file in Get-ChildItem -LiteralPath $release -File) {
    $destination=Join-Path $paths[1] $file.Name
    [IO.File]::Copy($file.FullName,$destination,$false)
    if((Get-FileHash $file.FullName).Hash -ne (Get-FileHash $destination).Hash){throw 'Testing mirror mismatch'}
}
Test-VersionFolder $paths[1]
Get-Content "$release\SHA256SUMS.txt"
