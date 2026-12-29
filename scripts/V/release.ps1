# Packs build/V/stage/<Stage> once every suite has passed on exactly these files, and extracts the ZIP again to build/V/unpacked.
# Installs nothing, uploads nothing. After it: check.ps1 -Name zip (harness-zip carries the very plugin of the ZIP).
param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+$')][string]$Stage)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
Set-Location $root
$version='0.5.0'
$b="$root\build\V"
$source="$b\stage\$Stage"
$target="$root\releases\testing\v$version"
$out="$b\unpacked"
foreach($dir in $target,$out,"$b\harness-zip"){if(Test-Path -LiteralPath $dir){throw "Already exists $dir"}}
$dir="$source\Ridas.OreMonitor\1"
$plugin="$dir\plugin_Ridas.OreMonitor.dll"
$sha=(Get-FileHash $plugin).Hash
if($sha -ne (Get-FileHash "$b\harness-$Stage\Ridas.OreMonitor.dll").Hash){throw 'Harness mismatch'}
# The owner-tested model and audio bundle of 0.4.0-dev.5 is shipped unchanged. Face and LCD bundle are the pinned Stage V derivatives.
$pins=@{
 'OreMonitor\oremonitor_assets'="$b\baseline\Ridas.OreMonitor\1\OreMonitor\oremonitor_assets"
 'OreMonitor\Marks.bin'="$b\baseline\Ridas.OreMonitor\1\OreMonitor\Marks.bin"
 'OreMonitor\Menu_256.png'="$b\baseline\Ridas.OreMonitor\1\OreMonitor\Menu_256.png"
 'BlockPreview\Ridas.OreMonitor.png'="$b\baseline\Ridas.OreMonitor\1\BlockPreview\Ridas.OreMonitor.png"
 'OreMonitor\Face.png'="$b\display\Face.png"
 'OreMonitor\oremonitor_fade'="$b\lcd2\oremonitor_fade"
}
foreach($k in $pins.Keys){ if((Get-FileHash "$dir\$k").Hash -ne (Get-FileHash $pins[$k]).Hash){throw "Drift $k"} }
if((Get-FileHash "$dir\OreMonitor\oremonitor_fade").Hash -ne 'ED8798A2F073090E63E2C6CD1D1C565AEFDA4E2CDDCA86F3E7730B995D7342CA'){throw 'LCD bundle is not the pinned one'}
$suites=Import-PowerShellDataFile "$PSScriptRoot/suites.psd1"
foreach($suite in $suites.new+$suites.a+$suites.b+$suites.c+$suites.perf+$suites.post){
    $test,$part=$suite -split ':'
    $log='logs/V/'+((@($test,$part.Replace('+','-'),$Stage)|Where-Object {$_}) -join '-')+'.log'
    if(!(Select-String -Quiet -Path $log -Pattern 'RESULT \d+ passed, 0 failed|RESULT PASS|^PASS all 11')){throw "Not passed $log"}
    if($test -notin 'core','native','identity','pingpong','pixels' -and !(Select-String -Quiet -Path $log -Pattern "plugin sha256=$sha")){throw "Other plugin in $log"}
}
function Get-OreFiles([string]$path){
    Get-ChildItem -LiteralPath $path -File -Recurse|ForEach-Object {
        (Get-FileHash $_.FullName).Hash+'  '+[IO.Path]::GetRelativePath($path,$_.FullName).Replace('\','/')
    }|Sort-Object
}
$prior=Get-OreFiles $source
if($prior.Count -ne 11){throw 'Manifest mismatch'}
New-Item -ItemType Directory -Path $target | Out-Null
$zip="$target\Ridas.OreMonitor-$version.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($source,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$arc=[IO.Compression.ZipFile]::OpenRead($zip)
try{
    if($arc.Entries.Count -ne 11){throw 'Unexpected entry count'}
    foreach($e in $arc.Entries){
        if(!$e.FullName.StartsWith('Ridas.OreMonitor/1/') -or $e.FullName.Contains('..') -or $e.Length -lt 1){throw $e.FullName}
    }
}finally{$arc.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$out)
$after=Get-OreFiles $out
if(Compare-Object $prior $after){throw 'Unpack differs'}
$after|Set-Content logs/V/unpacked.sha256 -Encoding ascii
Copy-Item "$b\harness-$Stage" "$b\harness-zip" -Recurse
Copy-Item "$b/CHANGELOG.md","$b/OWNER_INSTRUCTIONS_LT.md" $target
$hashes=Get-OreFiles $target
$hashes|Set-Content "$target/SHA256SUMS.txt" -Encoding ascii
foreach($line in (Get-Content "$target/SHA256SUMS.txt")){
    $sum,$name=$line -split '  '
    if((Get-FileHash "$target/$name").Hash -ne $sum){throw $line}
}
$hashes
"Validated 11 extracted files. The manifest matches."
$zip
