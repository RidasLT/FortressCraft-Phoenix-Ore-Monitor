$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$base=(Get-Location).Path
function Write-ReviewSheet([string]$name,$paths,[int]$cols,[int]$w) {
    $h=[int]($w*0.75)
    $sheet=[Drawing.Bitmap]::new(($w*$cols),($h*[int][math]::Ceiling($paths.Count/$cols)))
    $gfx=[Drawing.Graphics]::FromImage($sheet)
    $gfx.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    for($i=0;$i -lt $paths.Count;$i++){
        $pic=[Drawing.Image]::FromFile($paths[$i].FullName)
        $sc=[Math]::Min($w/$pic.Width,$h/$pic.Height)
        $pw=[int]($pic.Width*$sc)
        $ph=[int]($pic.Height*$sc)
        $gfx.DrawImage($pic,[int](($i%$cols)*$w+($w-$pw)/2),[int]([math]::Floor($i/$cols)*$h+($h-$ph)/2),$pw,$ph)
        $pic.Dispose()
    }
    $gfx.Dispose()
    $sheet.Save("$base\logs\R1\$name.png",[Drawing.Imaging.ImageFormat]::Png)
    $sheet.Dispose()
}
Write-ReviewSheet 'Unity' (Get-ChildItem assets/renders/unity/dev.4/*.png | Sort-Object Name) 2 408
Write-ReviewSheet 'Blender' (Get-ChildItem assets/renders/*.png | Where-Object Name -Match '^(01|02|03|04|05|07|11|12|13|14)_' | Sort-Object Name) 2 414

