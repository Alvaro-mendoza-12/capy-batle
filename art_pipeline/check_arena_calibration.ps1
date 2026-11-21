Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = "Stop"

$brain = "C:\Users\gamer\.gemini\antigravity\brain\913c9a82-4610-4fbe-94c4-cf3756748ee9"
$proj  = "E:\CapyMergeDefense_Project"
$outDir = "$proj\art_delivery_v175"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$items = @(
    @{ Name = "REF_Arena";    Mode = "Loop";   Path = "$proj\unity_project\Assets\_Project\Resources\CapyStory\Arena.png" },
    @{ Name = "ArenaFrost";   Mode = "Loop";   Path = "$brain\vallenevado_arena_1795272073013.jpg" },
    @{ Name = "ArenaJungle";  Mode = "Loop";   Path = "$brain\selvadelmanantial_arena_1795272082465.jpg" },
    @{ Name = "ArenaDesert";  Mode = "Loop";   Path = "$brain\arena_desert_canonsolar_1795272082267.jpg" },
    @{ Name = "REF_Towers";   Mode = "Towers"; Path = "$proj\unity_project\Assets\_Project\Resources\CapyStory\Towers.png" },
    @{ Name = "TowersFrost";  Mode = "Towers"; Path = "$brain\vallenevado_towers_1795272076571.jpg" },
    @{ Name = "TowersJungle"; Mode = "Towers"; Path = "$brain\selvadelmanantial_towers_battleground_v3_1795272121250.jpg" }
)

# Composite 7 panels side-by-side (each 360x640 = 1/3 scale of 1080x1920) with exact Unity StoryTrail/TowerTrails + 12 rune slots + % ticks
$pw = 360; $ph = 640; $gap = 12
$totalW = $items.Count * ($pw + $gap) + $gap
$totalH = $ph + 64
$sheet = New-Object System.Drawing.Bitmap($totalW, $totalH, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.Clear([System.Drawing.Color]::FromArgb(255, 18, 20, 28))

$font = New-Object System.Drawing.Font("Segoe UI", 12, [System.Drawing.FontStyle]::Bold)
$tiny = New-Object System.Drawing.Font("Consolas", 8, [System.Drawing.FontStyle]::Bold)
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$pathPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 255, 50, 90), 2.5)
$slotPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(210, 37, 241, 216), 1.6)
$tickPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(95, 255, 255, 0), 1.0)
$portalBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(240, 0, 255, 220))
$goalBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(240, 255, 210, 40))

for ($idx = 0; $idx -lt $items.Count; $idx++) {
    $it = $items[$idx]
    $ox = $gap + $idx * ($pw + $gap)
    $oy = 46

    $img = [System.Drawing.Image]::FromFile($it.Path)
    $g.DrawImage($img, (New-Object System.Drawing.Rectangle($ox, $oy, $pw, $ph)))
    $g.DrawString("$($it.Name) ($($img.Width)x$($img.Height))", $font, $white, $ox, 12)
    $img.Dispose()

    # Light 10% ruler ticks
    for ($p = 10; $p -lt 100; $p += 10) {
        $tx = $ox + $pw * ($p / 100.0)
        $ty = $oy + $ph * ($p / 100.0)
        $g.DrawLine($tickPen, $tx, $oy, $tx, $oy + $ph)
        $g.DrawLine($tickPen, $ox, $ty, $ox + $pw, $ty)
        $g.DrawString("$p", $tiny, $white, $ox + 2, $ty + 1)
    }

    # Exact Unity 3x4 rune grid: cols px = 354, 540, 726; rows py = 682, 828, 974, 1120; box 160x132
    foreach ($cx in @(354, 540, 726)) {
        foreach ($cy in @(682, 828, 974, 1120)) {
            $rx = $ox + ($cx - 80) / 3.0
            $ry = $oy + ($cy - 66) / 3.0
            $g.DrawRectangle($slotPen, [float]$rx, [float]$ry, [float](160.0 / 3.0), [float](132.0 / 3.0))
        }
    }

    if ($it.Mode -eq "Loop") {
        # Exact Unity StoryTrail in 1080x1920 pixels: (137,450) -> (938,450) -> (938,1268) -> (137,1268) -> (137,771)
        [System.Drawing.PointF[]]$pts = @(
            (New-Object System.Drawing.PointF(($ox + 137/3.0), ($oy + 450/3.0))),
            (New-Object System.Drawing.PointF(($ox + 938/3.0), ($oy + 450/3.0))),
            (New-Object System.Drawing.PointF(($ox + 938/3.0), ($oy + 1268/3.0))),
            (New-Object System.Drawing.PointF(($ox + 137/3.0), ($oy + 1268/3.0))),
            (New-Object System.Drawing.PointF(($ox + 137/3.0), ($oy + 771/3.0)))
        )
        $g.DrawLines($pathPen, $pts)
        $g.FillEllipse($portalBrush, [float]($ox + 137/3.0 - 5), [float]($oy + 450/3.0 - 5), 10, 10)
        $g.FillEllipse($goalBrush,   [float]($ox + 137/3.0 - 5), [float]($oy + 771/3.0 - 5), 10, 10)
    } else {
        # Exact Unity TowerTrails in 1080x1920 pixels: x=164 & x=916, y=430 -> 1308
        foreach ($lx in @(164, 916)) {
            $g.DrawLine($pathPen, [float]($ox + $lx/3.0), [float]($oy + 430/3.0), [float]($ox + $lx/3.0), [float]($oy + 1308/3.0))
            $g.FillEllipse($portalBrush, [float]($ox + $lx/3.0 - 5), [float]($oy + 430/3.0 - 5), 10, 10)
            $g.FillEllipse($goalBrush,   [float]($ox + $lx/3.0 - 5), [float]($oy + 1308/3.0 - 5), 10, 10)
        }
    }
}

$sheet.Save("$outDir\raw_calibration_check.png", [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $sheet.Dispose()
Write-Host "Saved raw_calibration_check.png"
