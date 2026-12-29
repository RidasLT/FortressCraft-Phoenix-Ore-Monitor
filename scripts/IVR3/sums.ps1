# SHA-256 of everything IV.R3 must not change: owner originals, earlier releases and evidence, the installed mod and every other installed mod. Reads only.
param([Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$live="$env:LOCALAPPDATA\ProjectorGames\FortressCraftPhoenix\Mods"
$art="$root\unity\OreMonitorAssetProject\Assets\Ridas"
$sets=[ordered]@{
 assets="$root\assets"; releases="$root\releases"; backups="$root\backups"; mods=$live
 unityAudio="$art\Audio"; unityTextures="$art\Textures"; unityModels="$art\Models"; unityMeshes="$art\Meshes"
 testsIVR2="$root\tests\IVR2"; scriptsIVR2="$root\scripts\IVR2"; logsIVR2="$root\logs\IVR2"
}
$files=foreach($k in $sets.Keys){ if(Test-Path -LiteralPath $sets[$k]){ foreach($f in [IO.Directory]::EnumerateFiles($sets[$k],'*',[IO.SearchOption]::AllDirectories)){
 if($f -notmatch '\\obj\\|\\backups\\IVR3\\|\\v0\.4\.0-dev\.4\\'){ [pscustomobject]@{Set=$k;Path=$f} } } } }
$rows=$files | ForEach-Object -ThrottleLimit 6 -Parallel { [pscustomobject]@{Set=$_.Set;Hash=(Get-FileHash -LiteralPath $_.Path).Hash;Length=([IO.FileInfo]$_.Path).Length;Path=$_.Path} } | Sort-Object Set,Path
$rows | Export-Csv "$root\logs\IVR3\$Out.csv" -NoTypeInformation
$rows | Group-Object Set | ForEach-Object { "$($_.Name) $($_.Count) files, $([math]::Round(($_.Group|Measure-Object Length -Sum).Sum/1MB)) MB" }
