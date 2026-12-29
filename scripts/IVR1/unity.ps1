# Runs the project-local Unity Editor in batch mode and prints only the relevant log lines.
param([Parameter(Mandatory)][string]$Project,[Parameter(Mandatory)][string]$Method,[Parameter(Mandatory)][string]$Log,[string[]]$Extra=@(),[switch]$NoQuit,[string]$Match='LAB |R2 ',[int]$Lines=60,[int]$TimeoutSec=1500)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot)
$file=Join-Path $root "logs\IVR1\$Log.log"
$args=@('-batchmode','-force-d3d12','-projectPath',"`"$(Join-Path $root $Project)`"",'-logFile',"`"$file`"",'-executeMethod',$Method)
if(-not $NoQuit){$args+='-quit'}
$args+=$Extra
$t=Get-Date
$p=Start-Process 'E:\Unity\PhoenixToolchain\6000.2.7f2\Editor\Unity.exe' -ArgumentList $args -PassThru -WindowStyle Hidden
if(-not $p.WaitForExit($TimeoutSec*1000)){ Stop-Process -Id $p.Id -Force; "TIMEOUT, stopped own Unity process $($p.Id)" }
"exit $($p.ExitCode) in $([int]((Get-Date)-$t).TotalSeconds) s, log logs\IVR1\$Log.log"
Select-String -Path $file -Pattern "$Match|error CS|Exception:|Scripts have compiler|DOTS_INSTANCING|BatchDrawCommand" | Where-Object { $_.Line -notmatch '^\s+at ' } | Select-Object -First $Lines | ForEach-Object { $_.Line.Trim() }
exit $p.ExitCode

