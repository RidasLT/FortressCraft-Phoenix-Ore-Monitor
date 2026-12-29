# SHA-256 of everything IV.R4 must not change: owner originals, earlier releases and their evidence, the installed mod and every other installed mod. Reads only.
param([Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$live="$env:LOCALAPPDATA\ProjectorGames\FortressCraftPhoenix\Mods"
$art="$root\unity\OreMonitorAssetProject\Assets\Ridas"
$sets=[ordered]@{
 assets="$root\assets"; releases="$root\releases"; backups="$root\backups"; mods=$live
 unityAudio="$art\Audio"; unityTextures="$art\Textures"; unityModels="$art\Models"; unityMeshes="$art\Meshes"; unityLens="$art\Lens"; unityMaterials="$art\Materials"
 testsIVR3="$root\tests\IVR3"; scriptsIVR3="$root\scripts\IVR3"; logsIVR3="$root\logs\IVR3"; buildIVR3="$root\build\IVR3\unpacked"; docs="$root\docs"
}
$files=foreach($k in $sets.Keys){ if(Test-Path -LiteralPath $sets[$k]){ foreach($f in [IO.Directory]::EnumerateFiles($sets[$k],'*',[IO.SearchOption]::AllDirectories)){
 if($f -notmatch '\\obj\\|\\bin\\|\\backups\\IVR4\\|\\v0\.4\.0-dev\.5\\|\\docs\\(STAGE_4_R4|CHANGELOG_dev6|OWNER_INSTRUCTIONS_dev6)|\\docs\\design\\STAGE_5_APPROVED_VISUAL_DESIGN\.md$'){ [pscustomobject]@{Set=$k;Path=$f} } } } }
$rows=$files | ForEach-Object -ThrottleLimit 6 -Parallel { [pscustomobject]@{Set=$_.Set;Hash=(Get-FileHash -LiteralPath $_.Path).Hash;Length=([IO.FileInfo]$_.Path).Length;Path=$_.Path} } | Sort-Object Set,Path
$rows | Export-Csv "$root\logs\IVR4\$Out.csv" -NoTypeInformation
$rows | Group-Object Set | ForEach-Object { "$($_.Name) $($_.Count) files, $([math]::Round(($_.Group|Measure-Object Length -Sum).Sum/1MB)) MB" }
