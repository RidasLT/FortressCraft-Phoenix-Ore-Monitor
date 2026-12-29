# Rebuild in a fresh workspace below archive. The reviewed files and releases are never overwritten.
[CmdletBinding()]
param(
    [string]$Blender = (Join-Path $PSScriptRoot '..\tools\Blender\blender.exe'),
    [string]$Python = 'python',
    [switch]$SkipRenders,
    [switch]$Cpu
)
$ErrorActionPreference = 'Stop'
$Project = Split-Path -Parent $PSScriptRoot
$Blender = (Resolve-Path -LiteralPath $Blender).Path
$Output = Join-Path $Project ('archive\rebuild-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
if (Test-Path -LiteralPath $Output) { throw 'Output directory already exists.' }
$Previous = $env:PYTHONPATH
try {
    $env:PYTHONPATH = (Join-Path $Project 'tools\python') + ';' + $Previous
    & $Python -c "import numpy, PIL; print('NumPy', numpy.__version__, 'Pillow', PIL.__version__)"
    if ($LASTEXITCODE) { throw 'NumPy and Pillow are required.' }
    foreach ($Path in 'scripts','assets\reference','docs') {
        New-Item -ItemType Directory -Path (Join-Path $Output $Path) | Out-Null
    }
    Copy-Item -Path (Join-Path $PSScriptRoot '*.py') -Destination (Join-Path $Output 'scripts')
    Copy-Item -LiteralPath (Join-Path $Project 'assets\reference\OreMonitor_Reference.png') -Destination (Join-Path $Output 'assets\reference')
    Push-Location -LiteralPath $Output
    try {
        & $Python scripts/finishes.py
        if ($LASTEXITCODE) { throw 'Finish generation failed.' }
        foreach ($Script in 'generate_model','validate') {
            & $Blender -b --factory-startup -t 10 --python-exit-code 1 -P "scripts/$Script.py"
            if ($LASTEXITCODE) { throw "Blender failed in $Script." }
        }
        & $Python scripts/check_maps.py
        if ($LASTEXITCODE) { throw 'Channel verification failed.' }
        if (-not $SkipRenders) {
            $Options = @()
            if ($Cpu) { $Options = @('cpu') }
            & $Blender -b --factory-startup -t 10 assets/models/OreMonitor.blend --python-exit-code 1 -P scripts/render_review.py -- @Options
            if ($LASTEXITCODE) { throw 'Rendering failed.' }
            & $Python scripts/review.py
            if ($LASTEXITCODE) { throw 'Indexing failed.' }
        }
    } finally { Pop-Location }
    Write-Output "Rebuild complete in $Output"
} finally { $env:PYTHONPATH = $Previous }

