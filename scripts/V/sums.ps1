# Reads only. Compares every file IV.R4 protected (logs/IVR4/after.csv, 2026-12-28) with its state now, after Stage V (Astra and Claude).
# Owner originals, earlier releases, the installed mods, the Unity art of the owner, IV.R3 evidence and docs. New files are listed, never judged.
param([Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$before=Import-Csv "$root\logs\IVR4\after.csv"
$rows=$before | ForEach-Object -ThrottleLimit 6 -Parallel {
 $now=if(Test-Path -LiteralPath $_.Path){(Get-FileHash -LiteralPath $_.Path).Hash}else{'MISSING'}
 [pscustomobject]@{Set=$_.Set;Path=$_.Path;Before=$_.Hash;Now=$now}
}
$changed=@($rows | Where-Object { $_.Now -ne $_.Before })
$rows | Export-Csv "$root\logs\V\$Out.csv" -NoTypeInformation
# dev.5, released after the IV.R4 snapshot: against its own SHA256SUMS.txt
$dev5="$root\releases\testing\v0.4.0-dev.5"
$bad=0; foreach($line in Get-Content "$dev5\SHA256SUMS.txt"){ $sum,$name=$line -split '  '; if((Get-FileHash "$dev5\$name").Hash -ne $sum){$bad++; "dev.5 CHANGED $name"} }
$sets=$rows | Group-Object Set | ForEach-Object { "$($_.Name) $($_.Count)" }
$text=@("IV.R4 protected files: $($rows.Count), unchanged $($rows.Count-$changed.Count), changed or missing $($changed.Count)") + ($changed | ForEach-Object { "CHANGED $($_.Path)" }) +
 @("releases/testing/v0.4.0-dev.5 against its SHA256SUMS.txt: $(if($bad){"$bad differ"}else{'all 3 equal'})", "sets: $($sets -join ', ')")
$text | Set-Content "$root\logs\V\$Out.txt" -Encoding utf8
$text
