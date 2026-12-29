$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
Set-Location $root
$version='0.4.0-dev.2'
$b="$root\build\IVR1"
$source="$b\stage\candidate"
$target="$root\releases\v$version"
$test="$root\releases\testing\v$version"
$out="$b\unpacked"
foreach($dir in $target,$test,$out){if(Test-Path -LiteralPath $dir){throw "Already exists $dir"}}
$plugin="$source\Ridas.OreMonitor\1\plugin_Ridas.OreMonitor.dll"
if((Get-FileHash $plugin).Hash -ne (Get-FileHash "$b\harness\Ridas.OreMonitor.dll").Hash){throw 'Harness mismatch'}
if((Get-FileHash "$source\Ridas.OreMonitor\1\OreMonitor\oremonitor_assets").Hash -ne (Get-FileHash "$b\baseline\Ridas.OreMonitor\1\OreMonitor\oremonitor_assets").Hash){throw 'Bundle drift'}
foreach($suite in 'core','native','leak','perf','fade','field','mount','audio'){
    if(!(Select-String -Quiet -Path "logs/IVR1/$suite-candidate.log" -Pattern 'RESULT \d+ passed, 0 failed')){throw $suite}
}
function Get-OreFiles([string]$path){
    Get-ChildItem -LiteralPath $path -File -Recurse|ForEach-Object {
        (Get-FileHash $_.FullName).Hash+'  '+[IO.Path]::GetRelativePath($path,$_.FullName).Replace('\','/')
    }|Sort-Object
}
$prior=Get-OreFiles $source
if($prior.Count -ne 22){throw 'Manifest mismatch'}
New-Item -ItemType Directory -Path $target | Out-Null
$zip="$target\Ridas.OreMonitor-$version.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($source,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$arc=[IO.Compression.ZipFile]::OpenRead($zip)
try{
    if($arc.Entries.Count -ne 22){throw 'Unexpected entry count'}
    foreach($e in $arc.Entries){
        if(!$e.FullName.StartsWith('Ridas.OreMonitor/1/') -or $e.FullName.Contains('..') -or $e.Length -lt 1){throw $e.FullName}
    }
}finally{$arc.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$out)
$after=Get-OreFiles $out
if(Compare-Object $prior $after){throw 'Unpack differs'}
$after|Set-Content logs/IVR1/unpacked.sha256 -Encoding ascii
Copy-Item "$b/CHANGELOG.md","$b/OWNER_INSTRUCTIONS_LT.md" $target
$hashes=Get-OreFiles $target
$hashes|Set-Content "$target/SHA256SUMS.txt" -Encoding ascii
Copy-Item -LiteralPath $target -Destination $test -Recurse
foreach($dir in $target,$test){
    foreach($line in (Get-Content "$dir/SHA256SUMS.txt")){
        $sha,$name=$line -split '  '
        if((Get-FileHash "$dir/$name").Hash -ne $sha){throw $line}
    }
}
if(Compare-Object (Get-OreFiles $target) (Get-OreFiles $test)){throw 'Mirror mismatch'}
$hashes
"Validated 22 extracted files. Both manifests match."
$zip
"$test\Ridas.OreMonitor-$version.zip"
