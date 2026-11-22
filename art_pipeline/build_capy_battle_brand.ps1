Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = "Stop"

$proj      = "E:\CapyMergeDefense_Project"
$novvinDir = "D:\red social - live-gifts"
$resDir    = "$proj\unity_project\Assets\_Project\Resources"
$brandDir  = "$resDir\CapyStory\Brand"
$adaptDir  = "$brandDir\Adaptive"
$lodgeDir  = "$resDir\CapyStory\Lodge"
$uiDir     = "$resDir\CapyV2\UI"
$fontPath  = "$resDir\CapyStory\LilitaOne.ttf"

New-Item -ItemType Directory -Force -Path $brandDir, $adaptDir, $lodgeDir | Out-Null

# 1. Official NOVVIN Logo & Undistorted W-Mark Icon (1:1 from D:\red social - live-gifts)
$officialNovvin = "$novvinDir\app\src\main\res\drawable-nodpi\ic_novvin.png"
if (-not (Test-Path $officialNovvin)) { throw "Official NOVVIN icon not found at $officialNovvin" }
Copy-Item $officialNovvin "$brandDir\Novvin.png" -Force
Write-Host "Copied official NOVVIN full logo -> CapyStory/Brand/Novvin.png"

# Extract crisp undistorted top W-ribbon mark from official ic_novvin.png (scan non-transparent rows in top 62%)
$novImg = [System.Drawing.Bitmap]::FromFile($officialNovvin)
$minX = $novImg.Width; $minY = $novImg.Height; $maxX = 0; $maxY = 0
$cutoffY = [int]($novImg.Height * 0.615)
for ($y = 0; $y -lt $cutoffY; $y++) {
    for ($x = 0; $x -lt $novImg.Width; $x++) {
        if ($novImg.GetPixel($x, $y).A -gt 12) {
            if ($x -lt $minX) { $minX = $x }
            if ($x -gt $maxX) { $maxX = $x }
            if ($y -lt $minY) { $minY = $y }
            if ($y -gt $maxY) { $maxY = $y }
        }
    }
}
$cw = $maxX - $minX + 1
$ch = $maxY - $minY + 1
$markBmp = New-Object System.Drawing.Bitmap(256, 256, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gMark = [System.Drawing.Graphics]::FromImage($markBmp)
$gMark.Clear([System.Drawing.Color]::Transparent)
$gMark.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$gMark.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$scale = [Math]::Min(224.0 / $cw, 224.0 / $ch)
$dw = [int][Math]::Round($cw * $scale)
$dh = [int][Math]::Round($ch * $scale)
$dx = [int][Math]::Round((256 - $dw) * 0.5)
$dy = [int][Math]::Round((256 - $dh) * 0.5)
$gMark.DrawImage($novImg, (New-Object System.Drawing.Rectangle($dx, $dy, $dw, $dh)), (New-Object System.Drawing.Rectangle($minX, $minY, $cw, $ch)), [System.Drawing.GraphicsUnit]::Pixel)
$markBmp.Save("$brandDir\NovvinMark.png", [System.Drawing.Imaging.ImageFormat]::Png)
$gMark.Dispose(); $markBmp.Dispose(); $novImg.Dispose()
Write-Host "Extracted undistorted official NOVVIN W-mark -> CapyStory/Brand/NovvinMark.png (256x256)"

# 2. App Icon & Android 13+ Adaptive Icon Layers
Copy-Item "$proj\play_store_kit\01_Icon_512x512.png" "$brandDir\CapyIcon.png" -Force
Copy-Item "$proj\art_delivery_v175\adaptive_icon\ic_launcher_foreground.png" "$adaptDir\ic_launcher_foreground.png" -Force
Copy-Item "$proj\art_delivery_v175\adaptive_icon\ic_launcher_background.png" "$adaptDir\ic_launcher_background.png" -Force
Write-Host "Installed CapyIcon.png (512x512) + Adaptive Icon layers (432x432)"

# 3. Install 5 Pixel-Aligned Biome Arenas (1080x1920)
foreach ($arena in @("ArenaFrost.png", "ArenaJungle.png", "ArenaDesert.png", "TowersFrost.png", "TowersJungle.png")) {
    Copy-Item "$proj\art_delivery_v175\biomes\$arena" "$lodgeDir\$arena" -Force
}
Write-Host "Installed 5 aligned 1080x1920 biome arenas -> CapyStory/Lodge/"

# 4. Build Commercial CAPY-BATTLE Logo (1200x720 RGBA) preserving iconic peeking capybara + shield + aqua crystals + yuzus
$legacyBackup = "$proj\art_pipeline\legacy_capy_merge_logo.png"
if (-not (Test-Path $legacyBackup)) {
    Copy-Item "$uiDir\GameLogo.png" $legacyBackup -Force
}
$oldLogo = [System.Drawing.Bitmap]::FromFile($legacyBackup)

$pfc = New-Object System.Drawing.Text.PrivateFontCollection
$pfc.AddFontFile($fontPath)
$lilita = $pfc.Families[0]

$w = 1200; $h = 720
$logoBmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($logoBmp)
$g.Clear([System.Drawing.Color]::Transparent)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

function New-ShieldPath([float]$cx, [float]$topY, [float]$halfW, [float]$botY) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $midY = $topY + ($botY - $topY) * 0.62
    $p.AddBezier($cx - $halfW, $topY + 26, $cx - $halfW * 0.55, $topY - 12, $cx + $halfW * 0.55, $topY - 12, $cx + $halfW, $topY + 26)
    $p.AddBezier($cx + $halfW, $topY + 26, $cx + $halfW * 1.02, $midY, $cx + $halfW * 0.62, $botY - 46, $cx, $botY)
    $p.AddBezier($cx, $botY, $cx - $halfW * 0.62, $botY - 46, $cx - $halfW * 1.02, $midY, $cx - $halfW, $topY + 26)
    $p.CloseFigure()
    return $p
}

$plumInk = [System.Drawing.Color]::FromArgb(255, 44, 24, 58)
$aquaGem = [System.Drawing.Color]::FromArgb(255, 37, 241, 216)

# 4a. Heraldic wood + emerald shield behind title
$shOuter = New-ShieldPath 600 228 242 686
$shShadow = New-ShieldPath 600 238 246 696
$shShadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(110, 20, 10, 34))
$g.FillPath($shShadowBrush, $shShadow)

$emeraldBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(600, 220)), (New-Object System.Drawing.Point(600, 690)),
    [System.Drawing.Color]::FromArgb(255, 42, 168, 138), [System.Drawing.Color]::FromArgb(255, 22, 114, 98)
)
$g.FillPath($emeraldBrush, $shOuter)

$shInner = New-ShieldPath 600 250 212 658
$woodBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(600, 250)), (New-Object System.Drawing.Point(600, 660)),
    [System.Drawing.Color]::FromArgb(255, 218, 128, 66), [System.Drawing.Color]::FromArgb(255, 164, 82, 42)
)
$g.FillPath($woodBrush, $shInner)

# Subtle wooden vertical plank grooves
$plankPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(75, 86, 36, 18), 4.0)
$st = $g.Save()
$g.SetClip($shInner)
foreach ($px in @(475, 555, 645, 725)) {
    $g.DrawLine($plankPen, $px, 240, $px, 670)
}
$g.Restore($st)

$inkPen = New-Object System.Drawing.Pen($plumInk, 11.0)
$inkPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$g.DrawPath($inkPen, $shOuter)
$innerInkPen = New-Object System.Drawing.Pen($plumInk, 6.0)
$g.DrawPath($innerInkPen, $shInner)

# 4b. Clean hand-painted mascot capybara peeking warmly over the shield (zero cropped-letter artifacts!)
$mascotPath = "$resDir\CapyStory\Heroes\mascot.png"
$mascotImg = [System.Drawing.Bitmap]::FromFile($mascotPath)
# Draw upper bust of the adorable mascot peeking right above the CAPY-BATTLE letters
$mSrc = New-Object System.Drawing.Rectangle(0, 0, $mascotImg.Width, [int]($mascotImg.Height * 0.72))
$g.DrawImage($mascotImg, (New-Object System.Drawing.Rectangle(452, 8, 296, 232)), $mSrc, [System.Drawing.GraphicsUnit]::Pixel)
$mascotImg.Dispose()

# Accent sparkles flanking the peeking capybara
foreach ($spTop in @(@(418, 128, 18), @(782, 114, 20))) {
    $sx = [float]$spTop[0]; $sy = [float]$spTop[1]; $sr = [float]$spTop[2]
    [System.Drawing.PointF[]]$tstar = @(
        (New-Object System.Drawing.PointF(($sx), ($sy - $sr))),
        (New-Object System.Drawing.PointF(($sx + $sr*0.28), ($sy - $sr*0.28))),
        (New-Object System.Drawing.PointF(($sx + $sr), ($sy))),
        (New-Object System.Drawing.PointF(($sx + $sr*0.28), ($sy + $sr*0.28))),
        (New-Object System.Drawing.PointF(($sx), ($sy + $sr))),
        (New-Object System.Drawing.PointF(($sx - $sr*0.28), ($sy + $sr*0.28))),
        (New-Object System.Drawing.PointF(($sx - $sr), ($sy))),
        (New-Object System.Drawing.PointF(($sx - $sr*0.28), ($sy - $sr*0.28)))
    )
    $tsb = New-Object System.Drawing.SolidBrush($plumInk)
    $g.FillPolygon($tsb, $tstar)
    $tsb.Dispose()
}

# 4c. Emerald-teal arched ribbon with wood endcaps, glowing Novvin Aqua crystals & cute yuzu oranges
function Draw-RibbonTail([float]$dir) {
    $tail = New-Object System.Drawing.Drawing2D.GraphicsPath
    $x0 = 600 + $dir * 336
    $x1 = 600 + $dir * 452
    $xNotch = 600 + $dir * 424
    [System.Drawing.PointF[]]$tailPts = @(
        (New-Object System.Drawing.PointF($x0, 488)),
        (New-Object System.Drawing.PointF($x1, 496)),
        (New-Object System.Drawing.PointF($xNotch, 548)),
        (New-Object System.Drawing.PointF($x1, 602)),
        (New-Object System.Drawing.PointF($x0, 594))
    )
    $tail.AddPolygon($tailPts)
    $tBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 28, 126, 104))
    $g.FillPath($tBrush, $tail)
    $g.DrawPath($inkPen, $tail)
    $tBrush.Dispose(); $tail.Dispose()
}
Draw-RibbonTail -1
Draw-RibbonTail 1

# Main ribbon banner
$ribPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$ribPath.AddArc(226, 466, 44, 44, 180, 90)
$ribPath.AddArc(930, 466, 44, 44, 270, 90)
$ribPath.AddArc(930, 558, 44, 44, 0, 90)
$ribPath.AddArc(226, 558, 44, 44, 90, 90)
$ribPath.CloseFigure()

$ribBg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(600, 466)), (New-Object System.Drawing.Point(600, 604)),
    [System.Drawing.Color]::FromArgb(255, 42, 166, 134), [System.Drawing.Color]::FromArgb(255, 22, 118, 96)
)
$g.FillPath($ribBg, $ribPath)

# Gold-wood border trim around ribbon
$ribGoldPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 232, 152, 74), 14.0)
$ribGoldPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$g.DrawPath($ribGoldPen, $ribPath)
$g.DrawPath($inkPen, $ribPath)

# Two glowing Novvin Aqua hexagon crystals flanking the ribbon
function Draw-AquaGem([float]$gx, [float]$gy) {
    [System.Drawing.PointF[]]$pts = @(
        (New-Object System.Drawing.PointF(($gx), ($gy - 30))),
        (New-Object System.Drawing.PointF(($gx + 21), ($gy - 12))),
        (New-Object System.Drawing.PointF(($gx + 21), ($gy + 12))),
        (New-Object System.Drawing.PointF(($gx), ($gy + 30))),
        (New-Object System.Drawing.PointF(($gx - 21), ($gy + 12))),
        (New-Object System.Drawing.PointF(($gx - 21), ($gy - 12)))
    )
    $gemBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(($gx), ($gy - 30))), (New-Object System.Drawing.PointF(($gx), ($gy + 30))),
        [System.Drawing.Color]::FromArgb(255, 168, 255, 246), [System.Drawing.Color]::FromArgb(255, 18, 204, 188)
    )
    $g.FillPolygon($gemBrush, $pts)
    $gemPen = New-Object System.Drawing.Pen($plumInk, 5.5)
    $g.DrawPolygon($gemPen, $pts)
    $hi = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(190, 255, 255, 255))
    $g.FillEllipse($hi, ($gx - 10), ($gy - 18), 9, 14)
    $hi.Dispose(); $gemPen.Dispose(); $gemBrush.Dispose()
}
Draw-AquaGem 274 534
Draw-AquaGem 926 534

# Draw two clean hand-painted Yuzu oranges (using IconCoin/citrus or crisp vector yuzus with zero cropped ribbon edge!)
function Draw-YuzuFruit([float]$cx, [float]$cy, [float]$flipDir) {
    # Crisp orange fruit body with plum cartoon outline & dimple highlights
    $yuzuBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(($cx), ($cy - 44))), (New-Object System.Drawing.PointF(($cx), ($cy + 46))),
        [System.Drawing.Color]::FromArgb(255, 255, 224, 68), [System.Drawing.Color]::FromArgb(255, 244, 152, 20)
    )
    $g.FillEllipse($yuzuBrush, ($cx - 42), ($cy - 40), 84, 82)
    $yPen = New-Object System.Drawing.Pen($plumInk, 7.5)
    $g.DrawEllipse($yPen, ($cx - 42), ($cy - 40), 84, 82)
    # Glossy highlight
    $yHi = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(165, 255, 255, 225))
    $g.FillEllipse($yHi, ($cx - 24), ($cy - 28), 22, 14)
    # Leaf on top
    $leaf = New-Object System.Drawing.Drawing2D.GraphicsPath
    $leaf.AddBezier($cx, $cy - 38, $cx + $flipDir * 14, $cy - 74, $cx + $flipDir * 52, $cy - 72, $cx + $flipDir * 56, $cy - 46)
    $leaf.AddBezier($cx + $flipDir * 56, $cy - 46, $cx + $flipDir * 30, $cy - 30, $cx + $flipDir * 10, $cy - 32, $cx, $cy - 38)
    $leaf.CloseFigure()
    $lBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 118, 198, 62))
    $g.FillPath($lBrush, $leaf)
    $lPen = New-Object System.Drawing.Pen($plumInk, 6.5)
    $g.DrawPath($lPen, $leaf)
    $yuzuBrush.Dispose(); $yPen.Dispose(); $yHi.Dispose(); $leaf.Dispose(); $lBrush.Dispose(); $lPen.Dispose()
}
Draw-YuzuFruit 138 552 -1
Draw-YuzuFruit 1062 552 1

# 4d. Huge 3D-extruded golden-cream "CAPY-BATTLE" hero title using Lilita One!
function Draw-HeroEmblemText([string]$txt, [float]$emSize, [float]$y, [float]$strokeW, [int]$extrudeSteps, [System.Drawing.Color]$topCol, [System.Drawing.Color]$botCol) {
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Near

    $gp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $gp.AddString($txt, $lilita, 0, $emSize, (New-Object System.Drawing.PointF(600, $y)), $sf)

    # 3D deep plum extrusion layers
    for ($step = $extrudeSteps; $step -ge 1; $step--) {
        $mat = New-Object System.Drawing.Drawing2D.Matrix
        $mat.Translate(0, $step * 2.2)
        $extPath = $gp.Clone()
        $extPath.Transform($mat)
        $extPen = New-Object System.Drawing.Pen($plumInk, $strokeW)
        $extPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $g.DrawPath($extPen, $extPath)
        $extBrush = New-Object System.Drawing.SolidBrush($plumInk)
        $g.FillPath($extBrush, $extPath)
        $extBrush.Dispose(); $extPen.Dispose(); $extPath.Dispose(); $mat.Dispose()
    }

    # Main crisp outer plum outline
    $mainPen = New-Object System.Drawing.Pen($plumInk, $strokeW)
    $mainPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($mainPen, $gp)

    # Rich vertical golden-cream fill
    $bounds = $gp.GetBounds()
    $fillBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, ($bounds.Top - 2))),
        (New-Object System.Drawing.PointF(0, ($bounds.Bottom + 2))),
        $topCol, $botCol
    )
    $g.FillPath($fillBrush, $gp)

    # Glossy warm inner bevel shine along top half
    $st2 = $g.Save()
    $g.SetClip($gp)
    $shineRect = New-Object System.Drawing.RectangleF($bounds.Left, $bounds.Top, $bounds.Width, ($bounds.Height * 0.42))
    $shineBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, $bounds.Top)),
        (New-Object System.Drawing.PointF(0, ($bounds.Top + $bounds.Height * 0.42))),
        [System.Drawing.Color]::FromArgb(145, 255, 255, 240),
        [System.Drawing.Color]::FromArgb(0, 255, 255, 240)
    )
    $g.FillRectangle($shineBrush, $shineRect)
    $g.Restore($st2)

    $shineBrush.Dispose(); $fillBrush.Dispose(); $mainPen.Dispose(); $gp.Dispose(); $sf.Dispose()
}

Draw-HeroEmblemText "CAPY-BATTLE" 168 254 22.0 6 `
    ([System.Drawing.Color]::FromArgb(255, 255, 248, 212)) ([System.Drawing.Color]::FromArgb(255, 246, 170, 38))

Draw-HeroEmblemText "BY NOVVIN" 74 494 12.0 2 `
    ([System.Drawing.Color]::FromArgb(255, 255, 244, 214)) ([System.Drawing.Color]::FromArgb(255, 252, 206, 86))

# Accent sparkles at bottom flanking shield tip
foreach ($sp in @(@(445, 650, 14), @(755, 650, 14))) {
    $sx = [float]$sp[0]; $sy = [float]$sp[1]; $sr = [float]$sp[2]
    [System.Drawing.PointF[]]$star = @(
        (New-Object System.Drawing.PointF(($sx), ($sy - $sr))),
        (New-Object System.Drawing.PointF(($sx + $sr*0.28), ($sy - $sr*0.28))),
        (New-Object System.Drawing.PointF(($sx + $sr), ($sy))),
        (New-Object System.Drawing.PointF(($sx + $sr*0.28), ($sy + $sr*0.28))),
        (New-Object System.Drawing.PointF(($sx), ($sy + $sr))),
        (New-Object System.Drawing.PointF(($sx - $sr*0.28), ($sy + $sr*0.28))),
        (New-Object System.Drawing.PointF(($sx - $sr), ($sy))),
        (New-Object System.Drawing.PointF(($sx - $sr*0.28), ($sy - $sr*0.28)))
    )
    $sb = New-Object System.Drawing.SolidBrush($plumInk)
    $g.FillPolygon($sb, $star)
    $sb.Dispose()
}

$logoBmp.Save("$uiDir\GameLogo.png", [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $logoBmp.Dispose(); $oldLogo.Dispose(); $pfc.Dispose()
$shOuter.Dispose(); $shInner.Dispose(); $shShadow.Dispose(); $shShadowBrush.Dispose()
$emeraldBrush.Dispose(); $woodBrush.Dispose(); $plankPen.Dispose(); $inkPen.Dispose(); $innerInkPen.Dispose()
$ribPath.Dispose(); $ribBg.Dispose(); $ribGoldPen.Dispose()
Write-Host "Generated commercial CAPY-BATTLE logo -> CapyV2/UI/GameLogo.png (1200x720 RGBA)"
