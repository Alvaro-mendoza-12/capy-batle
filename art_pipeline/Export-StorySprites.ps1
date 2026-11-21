$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$source = Join-Path $PSScriptRoot 'source'
$destination = Join-Path (Split-Path $PSScriptRoot) 'unity_project/Assets/_Project/Resources/CapyStory'
New-Item -ItemType Directory -Path "$destination/Heroes", "$destination/Enemies" -Force | Out-Null

function Export-Sprite {
    param(
        [Drawing.Bitmap] $Atlas,
        [Drawing.Rectangle] $Region,
        [string] $File,
        [Drawing.Point[]] $Mask
    )
    $fragment = [Drawing.Bitmap]::new($Region.Width, $Region.Height, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $renderer = [Drawing.Graphics]::FromImage($fragment)
    try {
        $renderer.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
        $renderer.TranslateTransform(-$Region.X, -$Region.Y)
        if ($Mask) {
            $polygon = [Drawing.Drawing2D.GraphicsPath]::new()
            $polygon.AddPolygon($Mask)
            $renderer.SetClip($polygon)
            $polygon.Dispose()
        }
        $renderer.DrawImageUnscaled($Atlas, 0, 0)
    } finally { $renderer.Dispose() }

    $output = [Drawing.Bitmap]::new(480, 480, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $renderer = [Drawing.Graphics]::FromImage($output)
    try {
        $factor = 464 / [Math]::Max($fragment.Width, $fragment.Height)
        $width = [int]($fragment.Width * $factor)
        $height = [int]($fragment.Height * $factor)
        $renderer.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $renderer.DrawImage($fragment, [Drawing.Rectangle]::new((480-$width)/2, (480-$height)/2, $width, $height))
        $output.Save($File, [Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $renderer.Dispose()
        $output.Dispose()
        $fragment.Dispose()
    }
}

$heroes = [Drawing.Bitmap]::FromFile("$source/Heroes.png")
try {
    $cells = [ordered]@{
        capi_archer = @(0, 8, 425, 412)
        capi_pyro = @(430, 57, 383, 363)
        capi_frost = @(839, 35, 412, 382)
        capi_wind_totem = @(9, 425, 396, 385)
        capi_alchemist = @(423, 428, 394, 381)
        capi_lightning = @(823, 425, 422, 383)
        capi_seismic_golem = @(14, 825, 393, 407)
        capi_solar_valkyrie = @(410, 819, 409, 415)
        mascot = @(822, 833, 416, 395)
    }
    foreach ($item in $cells.GetEnumerator()) {
        $area = [Drawing.Rectangle]::new($item.Value[0],$item.Value[1],$item.Value[2],$item.Value[3])
        Export-Sprite -Atlas $heroes -Region $area -File "$destination/Heroes/$($item.Key).png"
    }
} finally { $heroes.Dispose() }

function Export-Standalone([string] $Name, [string] $Destination) {
    $file = Join-Path $source "$Name.png"
    if (!(Test-Path -LiteralPath $file)) { return }
    $portrait = [Drawing.Bitmap]::FromFile($file)
    try {
        $minX=$portrait.Width
        $minY=$portrait.Height
        $maxX=0
        $maxY=0
        for ($y=0; $y -lt $portrait.Height; $y+=2) {
            for ($x=0; $x -lt $portrait.Width; $x+=2) {
                if ($portrait.GetPixel($x,$y).A -gt 72) {
                    $minX=[Math]::Min($minX,$x)
                    $minY=[Math]::Min($minY,$y)
                    $maxX=[Math]::Max($maxX,$x)
                    $maxY=[Math]::Max($maxY,$y)
                }
            }
        }
        $bounds=[Drawing.Rectangle]::FromLTRB(
            [Math]::Max(0,$minX-10), [Math]::Max(0,$minY-10),
            [Math]::Min($portrait.Width,$maxX+11), [Math]::Min($portrait.Height,$maxY+11))
        Export-Sprite -Atlas $portrait -Region $bounds -File $Destination
    } finally { $portrait.Dispose() }
}
Export-Standalone -Name 'Archer' -Destination "$destination/Heroes/capi_archer.png"
Export-Standalone -Name 'Guard' -Destination "$destination/Enemies/Guard.png"

$enemies = [Drawing.Bitmap]::FromFile("$source/Enemies.png")
try {
    # Points measured in the 1000 by 667 preview, then mapped into the source atlas.
    $masks = [ordered]@{
        Bandit = @(0,0, 320,0, 320,301, 0,301)
        Scout = @(325,32, 652,32, 652,296, 325,296)
        Tank = @(654,22, 1000,22, 1000,283, 654,283)
        Moth = @(0,321, 308,321, 304,439, 291,475, 245,531, 227,628, 0,628)
        Slinger = @(312,322, 620,322, 598,406, 593,482, 577,632, 229,632, 250,532, 291,479, 309,439)
        Queen = @(625,296, 1000,296, 1000,652, 575,652, 592,504, 604,412)
    }
    foreach ($item in $masks.GetEnumerator()) {
        $points = [Collections.Generic.List[Drawing.Point]]::new()
        for ($i=0;$i -lt $item.Value.Length;$i+=2) {
            $points.Add([Drawing.Point]::new(
                [int]($item.Value[$i]*($enemies.Width/1000)),
                [int]($item.Value[$i+1]*($enemies.Height/667))))
        }
        $x = ($points.X | Measure-Object -Minimum -Maximum)
        $y = ($points.Y | Measure-Object -Minimum -Maximum)
        $area = [Drawing.Rectangle]::FromLTRB($x.Minimum,$y.Minimum,$x.Maximum,$y.Maximum)
        Export-Sprite -Atlas $enemies -Region $area -Mask $points.ToArray() -File "$destination/Enemies/$($item.Key).png"
    }
} finally { $enemies.Dispose() }
