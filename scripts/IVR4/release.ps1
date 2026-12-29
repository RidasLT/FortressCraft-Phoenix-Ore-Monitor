# Packs build/IVR4/stage/<Name> once every suite has passed on exactly these files, and extracts the ZIP again to build/IVR4/unpacked.
# Installs nothing. After it: check.ps1 -Name zip.
param([ValidatePattern('^[a-z0-9-]+$')][string]$Stage='candidate')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
Set-Location $root
$version='0.4.0-dev.5'
$b="$root\build\IVR4"
$source="$b\stage\$Stage"
$target="$root\releases\testing\v$version"
$out="$b\unpacked"
foreach($dir in $target,$out){if(Test-Path -LiteralPath $dir){throw "Already exists $dir"}}
$plugin="$source\Ridas.OreMonitor\1\plugin_Ridas.OreMonitor.dll"
if((Get-FileHash $plugin).Hash -ne (Get-FileHash "$b\harness\Ridas.OreMonitor.dll").Hash){throw 'Harness mismatch'}
if((Get-FileHash "$source\Ridas.OreMonitor\1\OreMonitor\oremonitor_assets").Hash -ne (Get-FileHash "$root\build\IVR3\unpacked\Ridas.OreMonitor\1\OreMonitor\oremonitor_assets").Hash){throw 'Bundle drift'}
$suites=Import-PowerShellDataFile "$PSScriptRoot/suites.psd1"
$sha=(Get-FileHash $plugin).Hash
foreach($suite in $suites.a+$suites.b+$suites.c+$suites.perf+$suites.post){
    $test,$part=$suite -split ':'
    $log='logs/IVR4/'+((@($test,$part.Replace('+','-'),$Stage)|Where-Object {$_}) -join '-')+'.log'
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
$after|Set-Content logs/IVR4/unpacked.sha256 -Encoding ascii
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
