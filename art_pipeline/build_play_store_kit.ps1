Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = "Stop"

# Fast pixel-accurate C# helper for Android 13+ Adaptive Icon layers & anti-aliased OEM mask previews
$sdRefs = ([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object {
    -not $_.IsDynamic -and $_.Location -and ($_.GetName().Name -match '^System\.(Drawing|Private\.Windows)')
} | ForEach-Object { $_.Location }) | Select-Object -Unique
Add-Type -ReferencedAssemblies $sdRefs -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class AdaptiveIconBuilder
{
    private static double Clamp01(double v) => v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v);
    private static double SmoothStep(double edge0, double edge1, double x)
    {
        double t = Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3.0 - 2.0 * t);
    }

    // Samples bilinear pixel from RGBA byte buffer
    private static void SampleBilinear(byte[] src, int sw, int sh, double fx, double fy, out double r, out double g, out double b)
    {
        fx = Math.Max(0, Math.Min(sw - 1.001, fx));
        fy = Math.Max(0, Math.Min(sh - 1.001, fy));
        int x0 = (int)fx, y0 = (int)fy;
        int x1 = Math.Min(sw - 1, x0 + 1), y1 = Math.Min(sh - 1, y0 + 1);
        double tx = fx - x0, ty = fy - y0;

        int i00 = (y0 * sw + x0) * 4;
        int i10 = (y0 * sw + x1) * 4;
        int i01 = (y1 * sw + x0) * 4;
        int i11 = (y1 * sw + x1) * 4;

        double w00 = (1 - tx) * (1 - ty);
        double w10 = tx * (1 - ty);
        double w01 = (1 - tx) * ty;
        double w11 = tx * ty;

        b = src[i00] * w00 + src[i10] * w10 + src[i01] * w01 + src[i11] * w11;
        g = src[i00 + 1] * w00 + src[i10 + 1] * w10 + src[i01 + 1] * w01 + src[i11 + 1] * w11;
        r = src[i00 + 2] * w00 + src[i10 + 2] * w10 + src[i01 + 2] * w01 + src[i11 + 2] * w11;
    }

    public static void BuildAdaptiveLayers(string srcIconPath, string bgOutPath, string fgOutPath, string composedOutPath)
    {
        const int size = 432;
        const double cx = size * 0.5;
        const double cy = size * 0.5;

        // 1. Load source icon resized to 512x512 for clean sampling
        byte[] srcBytes;
        const int sw = 512, sh = 512;
        using (var raw = Image.FromFile(srcIconPath))
        using (var srcBmp = new Bitmap(sw, sh, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(srcBmp))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                g.DrawImage(raw, 0, 0, sw, sh);
            }
            var bd = srcBmp.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            srcBytes = new byte[sw * sh * 4];
            Marshal.Copy(bd.Scan0, srcBytes, 0, srcBytes.Length);
            srcBmp.UnlockBits(bd);
        }

        // 2. Build spotless 360-degree radial-sunburst Background (432x432 opaque) matching the exact icon palette
        //    (zero dark bow/fur artifacts at any angle, silky parallax safety across all Android 13+ launchers)
        byte[] bgBytes = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double dx = x - cx;
                double dy = y - cy;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double angle = Math.Atan2(dy, dx);

                // Smooth 12-beam golden-aqua sunburst matching the exact hero icon rays
                double beamA = 0.5 + 0.5 * Math.Cos(angle * 10.0 + 0.35);
                double beamB = 0.5 + 0.5 * Math.Cos(angle * 5.0 - 0.85);
                double ray = Math.Pow(beamA, 1.55) * 0.72 + Math.Pow(beamB, 1.8) * 0.28;

                // Interpolate between luminous turquoise-teal sky (#168298) and warm golden sunburst (#ECC764)
                double rr = 22.0 + ray * (236.0 - 22.0);
                double gg = 132.0 + ray * (199.0 - 132.0);
                double bb = 152.0 + ray * (100.0 - 152.0);

                // Soft warm aqua-cream radiance near center + deep twilight forest-teal vignette near 108dp edges
                double centerGlow = 1.0 - SmoothStep(20.0, 185.0, dist);
                double cornerVig = SmoothStep(155.0, 305.0, dist);

                rr = rr * (1.0 - centerGlow * 0.42) + 235.0 * (centerGlow * 0.42);
                gg = gg * (1.0 - centerGlow * 0.42) + 244.0 * (centerGlow * 0.42);
                bb = bb * (1.0 - centerGlow * 0.42) + 206.0 * (centerGlow * 0.42);

                rr = rr * (1.0 - cornerVig * 0.58) + 14.0 * (cornerVig * 0.58);
                gg = gg * (1.0 - cornerVig * 0.58) + 42.0 * (cornerVig * 0.58);
                bb = bb * (1.0 - cornerVig * 0.58) + 68.0 * (cornerVig * 0.58);

                int idx = (y * size + x) * 4;
                bgBytes[idx]     = (byte)Math.Max(0, Math.Min(255, bb));
                bgBytes[idx + 1] = (byte)Math.Max(0, Math.Min(255, gg));
                bgBytes[idx + 2] = (byte)Math.Max(0, Math.Min(255, rr));
                bgBytes[idx + 3] = 255;
            }
        }

        // 3. Build Safe-Zone Foreground (432x432 RGBA): icon scaled to 286x286 centered so sprout, ears, bow & golden arrow tip
        //    fit 100% inside the Android 66dp (264px) safe circle & 72dp (288px) launcher viewport,
        //    with smooth radial feathering out to transparent edges.
        const int heroSize = 286;
        const int heroOffset = (size - heroSize) / 2; // 73
        byte[] fgBytes = new byte[size * size * 4];
        using (var fgCanvas = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (var raw = Image.FromFile(srcIconPath))
            using (var g = Graphics.FromImage(fgCanvas))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                g.DrawImage(raw, heroOffset, heroOffset + 2, heroSize, heroSize);
            }
            var bd = fgCanvas.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(bd.Scan0, fgBytes, 0, fgBytes.Length);
            fgCanvas.UnlockBits(bd);
        }

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double dx = (x - cx) / 138.0;
                double dy = (y - (cy + 2.0)) / 140.0;
                double rNorm = Math.Pow(Math.Pow(Math.Abs(dx), 2.8) + Math.Pow(Math.Abs(dy), 2.8), 1.0 / 2.8);
                double alpha = 1.0 - SmoothStep(0.80, 0.99, rNorm);

                double bx = Math.Abs(x - cx) / (heroSize * 0.5);
                double by = Math.Abs(y - (cy + 2.0)) / (heroSize * 0.5);
                double edgeFade = (1.0 - SmoothStep(0.87, 0.99, bx)) * (1.0 - SmoothStep(0.87, 0.99, by));
                alpha *= edgeFade;

                int idx = (y * size + x) * 4;
                fgBytes[idx + 3] = (byte)Math.Round(fgBytes[idx + 3] * alpha);
            }
        }

        // 4. Composite final 432x432 preview (Background + Foreground)
        byte[] compBytes = new byte[size * size * 4];
        for (int i = 0; i < compBytes.Length; i += 4)
        {
            double fa = fgBytes[i + 3] / 255.0;
            double ia = 1.0 - fa;
            compBytes[i]     = (byte)Math.Round(fgBytes[i] * fa + bgBytes[i] * ia);
            compBytes[i + 1] = (byte)Math.Round(fgBytes[i + 1] * fa + bgBytes[i + 1] * ia);
            compBytes[i + 2] = (byte)Math.Round(fgBytes[i + 2] * fa + bgBytes[i + 2] * ia);
            compBytes[i + 3] = 255;
        }

        SaveBytesAsPng(bgBytes, size, size, bgOutPath);
        SaveBytesAsPng(fgBytes, size, size, fgOutPath);
        SaveBytesAsPng(compBytes, size, size, composedOutPath);
    }

    // Crops the inner 72dp (288x288) viewport of a 432x432 adaptive icon and applies an anti-aliased OEM mask
    public static Bitmap RenderMaskedIcon(Bitmap composed432, string maskType, int outSize)
    {
        // First extract exact Android launcher viewport: center 288x288 (72/108 of 432)
        Bitmap vp = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(vp))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            g.DrawImage(composed432, new Rectangle(0, 0, outSize, outSize), new Rectangle(72, 72, 288, 288), GraphicsUnit.Pixel);
        }

        var bd = vp.LockBits(new Rectangle(0, 0, outSize, outSize), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[outSize * outSize * 4];
        Marshal.Copy(bd.Scan0, buf, 0, buf.Length);

        double half = outSize * 0.5;
        double aa = 1.6 / half;

        for (int y = 0; y < outSize; y++)
        {
            for (int x = 0; x < outSize; x++)
            {
                double nx = (x + 0.5 - half) / half; // -1..1
                double ny = (y + 0.5 - half) / half; // -1..1
                double sdf = 1.0;

                if (maskType == "circle")
                {
                    sdf = Math.Sqrt(nx * nx + ny * ny) - 0.985;
                }
                else if (maskType == "squircle")
                {
                    // Samsung / Android squircle (superellipse n=4.2)
                    double p = Math.Pow(Math.Pow(Math.Abs(nx), 4.2) + Math.Pow(Math.Abs(ny), 4.2), 1.0 / 4.2);
                    sdf = p - 0.985;
                }
                else if (maskType == "roundedsquare")
                {
                    // Rounded square r=0.40
                    double qx = Math.Abs(nx) - 0.585;
                    double qy = Math.Abs(ny) - 0.585;
                    double outD = Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) + Math.Max(qy, 0) * Math.Max(qy, 0));
                    double inD = Math.Min(Math.Max(qx, qy), 0.0);
                    sdf = (outD + inD) - 0.40;
                }
                else if (maskType == "teardrop")
                {
                    // Circle everywhere except bottom-right corner which stays a tight rounded corner
                    if (nx > 0 && ny > 0)
                    {
                        double qx = nx - 0.785;
                        double qy = ny - 0.785;
                        double outD = Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) + Math.Max(qy, 0) * Math.Max(qy, 0));
                        double inD = Math.Min(Math.Max(qx, qy), 0.0);
                        sdf = (outD + inD) - 0.20;
                    }
                    else
                    {
                        sdf = Math.Sqrt(nx * nx + ny * ny) - 0.985;
                    }
                }

                double cov = 1.0 - SmoothStep(-aa, aa, sdf);
                int idx = (y * outSize + x) * 4;
                buf[idx + 3] = (byte)Math.Round(buf[idx + 3] * cov);
            }
        }

        Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
        vp.UnlockBits(bd);
        return vp;
    }

    private static void SaveBytesAsPng(byte[] bytes, int w, int h, string path)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(bytes, 0, bd.Scan0, bytes.Length);
            bmp.UnlockBits(bd);
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
"@

$brain    = "C:\Users\gamer\.gemini\antigravity\brain\913c9a82-4610-4fbe-94c4-cf3756748ee9"
$proj     = "E:\CapyMergeDefense_Project"
$vis173   = "$proj\playtest\visual-1.7.3"
$uiDir    = "$proj\unity_project\Assets\_Project\Resources\CapyV2\UI"
$kitDir   = "$proj\play_store_kit"
$esDir    = "$kitDir\screenshots_es"
$enDir    = "$kitDir\screenshots_en"
$tabEsDir = "$kitDir\screenshots_tablet_es"
$tabEnDir = "$kitDir\screenshots_tablet_en"
$adaptDir = "$kitDir\adaptive_icon"

New-Item -ItemType Directory -Force -Path $kitDir, $esDir, $enDir, $tabEsDir, $tabEnDir, $adaptDir | Out-Null
Get-ChildItem $esDir, $enDir, $tabEsDir, $tabEnDir -Filter "*.png" -ErrorAction SilentlyContinue | Remove-Item -Force

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $d = $r * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Draw-OutlinedText(
    [System.Drawing.Graphics]$g,
    [string]$text,
    [string]$fontName,
    [float]$fontSize,
    [System.Drawing.FontStyle]$style,
    [float]$x,
    [float]$y,
    [System.Drawing.StringAlignment]$align,
    [System.Drawing.Color]$fillColor,
    [System.Drawing.Color]$strokeColor,
    [float]$strokeWidth,
    [float]$maxWidth = 0
) {
    $ff = New-Object System.Drawing.FontFamily($fontName)
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = $align
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Near

    $gp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $emSize = $fontSize * 96.0 / 72.0
    if ($maxWidth -gt 0) {
        $gp.AddString($text, $ff, [int]$style, $emSize, (New-Object System.Drawing.RectangleF($x, $y, $maxWidth, 220)), $sf)
    } else {
        $gp.AddString($text, $ff, [int]$style, $emSize, (New-Object System.Drawing.PointF($x, $y)), $sf)
    }

    # Soft drop shadow
    $mat = New-Object System.Drawing.Drawing2D.Matrix
    $mat.Translate(0, 5)
    $shadowPath = $gp.Clone()
    $shadowPath.Transform($mat)
    $shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(145, 18, 10, 32))
    $g.FillPath($shadowBrush, $shadowPath)

    # Thick dark plum outline
    $pen = New-Object System.Drawing.Pen($strokeColor, $strokeWidth)
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($pen, $gp)

    # Crisp fill
    $brush = New-Object System.Drawing.SolidBrush($fillColor)
    $g.FillPath($brush, $gp)

    $brush.Dispose(); $pen.Dispose(); $shadowBrush.Dispose(); $shadowPath.Dispose()
    $mat.Dispose(); $gp.Dispose(); $sf.Dispose(); $ff.Dispose()
}

function Draw-FramedPhone(
    [System.Drawing.Graphics]$g,
    [string]$shotPath,
    [float]$px, [float]$py, [float]$pw, [float]$ph, [float]$rad, [float]$goldPenW
) {
    # Outer drop shadow
    $shPath = New-RoundedRectPath ($px - 6) ($py + 14) ($pw + 12) ($ph + 14) ($rad + 5)
    $shBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(165, 8, 5, 20))
    $g.FillPath($shBrush, $shPath)
    $shBrush.Dispose(); $shPath.Dispose()

    # Dark plum outer phone bezel + burnished gold rim
    $pad = [Math]::Max(9, [int]($goldPenW * 1.8))
    $bezelPath = New-RoundedRectPath ($px - $pad) ($py - $pad) ($pw + $pad * 2) ($ph + $pad * 2) ($rad + $pad * 0.7)
    $bezelBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 34, 24, 54))
    $goldPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 242, 174, 46), $goldPenW)
    $g.FillPath($bezelBrush, $bezelPath)
    $g.DrawPath($goldPen, $bezelPath)
    $bezelBrush.Dispose(); $goldPen.Dispose(); $bezelPath.Dispose()

    # Clipped live GPU gameplay screenshot
    $clipPath = New-RoundedRectPath $px $py $pw $ph $rad
    $state = $g.Save()
    $g.SetClip($clipPath)
    $shot = [System.Drawing.Image]::FromFile($shotPath)
    $g.DrawImage($shot, (New-Object System.Drawing.RectangleF($px, $py, $pw, $ph)))
    $shot.Dispose()
    $g.Restore($state)

    # Crisp inner glass border
    $innerPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 255, 232, 168), 2.5)
    $g.DrawPath($innerPen, $clipPath)
    $innerPen.Dispose(); $clipPath.Dispose()
}

# ==============================================================================
# 1. Google Play App Icon (Exact 512x512 PNG, 32-bit opaque)
# ==============================================================================
$iconSrcPath = "$brain\capy_merge_defense_app_icon_final_1795266011368.jpg"
$iconSrc = [System.Drawing.Image]::FromFile($iconSrcPath)
$iconBmp = New-Object System.Drawing.Bitmap(512, 512, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gIcon = [System.Drawing.Graphics]::FromImage($iconBmp)
$gIcon.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$gIcon.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$gIcon.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$gIcon.DrawImage($iconSrc, (New-Object System.Drawing.Rectangle(0, 0, 512, 512)))
$iconBmp.Save("$kitDir\01_Icon_512x512.png", [System.Drawing.Imaging.ImageFormat]::Png)
$gIcon.Dispose(); $iconBmp.Dispose(); $iconSrc.Dispose()
Write-Host "Created 01_Icon_512x512.png (512x512)"

# ==============================================================================
# 2. Android 13+ Adaptive Icon Layers (432x432) + OEM Mask Preview
# ==============================================================================
$bgLayerPath   = "$adaptDir\ic_launcher_background.png"
$fgLayerPath   = "$adaptDir\ic_launcher_foreground.png"
$compLayerPath = "$adaptDir\ic_launcher_composed_432.png"
[AdaptiveIconBuilder]::BuildAdaptiveLayers($iconSrcPath, $bgLayerPath, $fgLayerPath, $compLayerPath)
Write-Host "Created Android Adaptive Icon layers (432x432) in adaptive_icon/"

# Build visual verification sheet showing Blueprint (108dp/72dp/66dp) + Circle + Squircle + Rounded Square + Teardrop
$compBmp = [System.Drawing.Bitmap]::FromFile($compLayerPath)
$prevBmp = New-Object System.Drawing.Bitmap(1380, 420, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gPrev = [System.Drawing.Graphics]::FromImage($prevBmp)
$gPrev.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$gPrev.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$gPrev.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$gPrev.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

# Clean dark slate card background
$gPrev.Clear([System.Drawing.Color]::FromArgb(255, 20, 23, 34))

Draw-OutlinedText $gPrev "ANDROID 13+ ADAPTIVE ICON — ZONA SEGURA (66dp) Y MÁSCARAS OEM" "Segoe UI" 20 ([System.Drawing.FontStyle]::Bold) 690 22 ([System.Drawing.StringAlignment]::Center) `
    ([System.Drawing.Color]::FromArgb(255, 255, 206, 76)) ([System.Drawing.Color]::FromArgb(255, 24, 14, 38)) 4.5

# Slot 1: Blueprint 432x432 scaled to 220x220 with 72dp viewport box & 66dp safe circle overlay
$bx = 52; $by = 92; $bs = 220
$gPrev.DrawImage($compBmp, (New-Object System.Drawing.Rectangle($bx, $by, $bs, $bs)))
$outerPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(170, 255, 255, 255), 2.0)
$gPrev.DrawRectangle($outerPen, $bx, $by, $bs, $bs)
# 72/108 viewport square
$vpMargin = $bs * (18.0 / 108.0)
$vpPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(220, 242, 174, 46), 2.2)
$vpPen.DashStyle = [System.Drawing.Drawing2D.DashStyle]::Dash
$gPrev.DrawRectangle($vpPen, [float]($bx + $vpMargin), [float]($by + $vpMargin), [float]($bs - 2 * $vpMargin), [float]($bs - 2 * $vpMargin))
# 66/108 safe circle
$scMargin = $bs * (21.0 / 108.0)
$scPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(245, 37, 241, 216), 2.5)
$gPrev.DrawEllipse($scPen, [float]($bx + $scMargin), [float]($by + $scMargin), [float]($bs - 2 * $scMargin), [float]($bs - 2 * $scMargin))
$outerPen.Dispose(); $vpPen.Dispose(); $scPen.Dispose()

Draw-OutlinedText $gPrev "Canvas 108dp" "Segoe UI" 14 ([System.Drawing.FontStyle]::Bold) ($bx + $bs / 2) 328 ([System.Drawing.StringAlignment]::Center) `
    ([System.Drawing.Color]::FromArgb(255, 245, 240, 226)) ([System.Drawing.Color]::FromArgb(255, 16, 12, 28)) 3.0
Draw-OutlinedText $gPrev "Zona segura 66dp (cian)" "Segoe UI" 11 ([System.Drawing.FontStyle]::Regular) ($bx + $bs / 2) 356 ([System.Drawing.StringAlignment]::Center) `
    ([System.Drawing.Color]::FromArgb(255, 37, 241, 216)) ([System.Drawing.Color]::FromArgb(255, 16, 12, 28)) 2.5

# Slots 2..5: Circle, Squircle, Rounded Square, Teardrop
$masks = @(
    @{ Type = "circle";        Title = "Círculo";         Sub = "Pixel / Android puro" },
    @{ Type = "squircle";      Title = "Squircle";        Sub = "Samsung One UI" },
    @{ Type = "roundedsquare"; Title = "Cuadrado suave";  Sub = "Google Play / Xiaomi" },
    @{ Type = "teardrop";      Title = "Gota";            Sub = "OEM alternativo" }
)
$slotIdx = 0
foreach ($m in $masks) {
    $mx = 328 + $slotIdx * 254
    $my = 102
    $ms = 200
    $maskedBmp = [AdaptiveIconBuilder]::RenderMaskedIcon($compBmp, $m.Type, $ms)
    $gPrev.DrawImage($maskedBmp, (New-Object System.Drawing.Rectangle($mx, $my, $ms, $ms)))
    $maskedBmp.Dispose()

    Draw-OutlinedText $gPrev $m.Title "Segoe UI" 14 ([System.Drawing.FontStyle]::Bold) ($mx + $ms / 2) 328 ([System.Drawing.StringAlignment]::Center) `
        ([System.Drawing.Color]::FromArgb(255, 245, 240, 226)) ([System.Drawing.Color]::FromArgb(255, 16, 12, 28)) 3.0
    Draw-OutlinedText $gPrev $m.Sub "Segoe UI" 11 ([System.Drawing.FontStyle]::Regular) ($mx + $ms / 2) 356 ([System.Drawing.StringAlignment]::Center) `
        ([System.Drawing.Color]::FromArgb(255, 175, 188, 210)) ([System.Drawing.Color]::FromArgb(255, 16, 12, 28)) 2.5
    $slotIdx++
}

$prevBmp.Save("$adaptDir\adaptive_icon_mask_preview.png", [System.Drawing.Imaging.ImageFormat]::Png)
$gPrev.Dispose(); $prevBmp.Dispose(); $compBmp.Dispose()
Write-Host "Created adaptive_icon_mask_preview.png (1380x420)"

# ==============================================================================
# 3. Google Play Feature Graphic (Exact 1024x500 PNG with authentic GameLogo)
# ==============================================================================
$fgSrcPath = "$brain\capy_merge_defense_feature_graphic_1795265808673.jpg"
$logoPath  = "$uiDir\GameLogo.png"
$fgSrc  = [System.Drawing.Image]::FromFile($fgSrcPath)
$logoImg = [System.Drawing.Image]::FromFile($logoPath)

$fgBmp = New-Object System.Drawing.Bitmap(1024, 500, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gFg = [System.Drawing.Graphics]::FromImage($fgBmp)
$gFg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$gFg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$gFg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

$targetAspect = 1024.0 / 500.0
$srcW = [float]$fgSrc.Width
$srcH = [float]$fgSrc.Height
$cropH = $srcW / $targetAspect
$cropY = ($srcH - $cropH) * 0.32
$gFg.DrawImage($fgSrc, (New-Object System.Drawing.RectangleF(0, 0, 1024, 500)), (New-Object System.Drawing.RectangleF(0, $cropY, $srcW, $cropH)), [System.Drawing.GraphicsUnit]::Pixel)

$gradBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(0, 0)), (New-Object System.Drawing.Point(540, 0)),
    [System.Drawing.Color]::FromArgb(148, 16, 14, 40), [System.Drawing.Color]::FromArgb(0, 16, 14, 40)
)
$gFg.FillRectangle($gradBrush, (New-Object System.Drawing.Rectangle(0, 0, 540, 500)))
$gradBrush.Dispose()

$logoScale = 456.0 / $logoImg.Width
$lw = [int][Math]::Round($logoImg.Width * $logoScale)
$lh = [int][Math]::Round($logoImg.Height * $logoScale)
$gFg.DrawImage($logoImg, (New-Object System.Drawing.Rectangle(34, [int][Math]::Round((500 - $lh) * 0.40), $lw, $lh)))

$pillPath = New-RoundedRectPath 142 394 238 38 19
$pillBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(205, 22, 18, 48))
$pillRim = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 37, 241, 216), 2.2)
$gFg.FillPath($pillBg, $pillPath)
$gFg.DrawPath($pillRim, $pillPath)
$pillBg.Dispose(); $pillRim.Dispose(); $pillPath.Dispose()

Draw-OutlinedText $gFg "NOVVIN GAMES" "Segoe UI" 15 ([System.Drawing.FontStyle]::Bold) 261 402 ([System.Drawing.StringAlignment]::Center) `
    ([System.Drawing.Color]::FromArgb(255, 253, 241, 214)) ([System.Drawing.Color]::FromArgb(255, 28, 16, 44)) 3.0

$fgBmp.Save("$kitDir\02_FeatureGraphic_1024x500.png", [System.Drawing.Imaging.ImageFormat]::Png)
$gFg.Dispose(); $fgBmp.Dispose(); $fgSrc.Dispose(); $logoImg.Dispose()
Write-Host "Created 02_FeatureGraphic_1024x500.png (1024x500)"

# ==============================================================================
# 4. Eight Commercial Mobile Phone Screenshots (1080x1920 PNG) from v1.7.3 GPU
# ==============================================================================
$backdropImg = [System.Drawing.Image]::FromFile("$uiDir\HubBackdrop.png")

$phoneCards = @(
    @{
        File = "01_fusiona_y_defiende.png"; Shot = "62_guia_fusionar.png"
        EsTitle = "FUSIONA Y DEFIENDE"; EsSub = "Guía jugable · Invoca, fusiona y desata el Pulso Termal"
        EnTitle = "MERGE & DEFEND";     EnSub = "Playable guide · Summon, merge & unleash Thermal Pulse"
    },
    @{
        File = "02_oleada_cartas_ia.png"; Shot = "05_modo_oleada_cartas_ia.png"
        EsTitle = "3 CARRILES · CARTAS E IA"; EsSub = "Elige tu mano táctica o activa el Comandante IA"
        EnTitle = "3 LANES · CARDS & AI";     EnSub = "Play from your 4-card hand or toggle Tactical AI"
    },
    @{
        File = "03_evoluciona_4_etapas.png"; Shot = "55_alquimista_4.png"
        EsTitle = "EVOLUCIONA EN 4 ETAPAS"; EsSub = "25 guardianes con animaciones cuadro a cuadro"
        EnTitle = "4-STAGE EVOLUTIONS";     EnSub = "25 cozy guardians with frame-by-frame animations"
    },
    @{
        File = "04_40_regiones_dos_torres.png"; Shot = "64_ruta_dos_torres.png"
        EsTitle = "40 REGIONES · DOS TORRES"; EsSub = "320+ niveles, 4 climas y etapas de doble ruta"
        EnTitle = "40 REGIONS · TWO TOWERS";  EnSub = "320+ stages, 4 biomes & alternating twin-lane maps"
    },
    @{
        File = "05_biomas_y_barricadas.png"; Shot = "12_valle_nevado.png"
        EsTitle = "BIOMAS Y ASALTO TÁCTICO"; EsSub = "Aguas de Junco, Valle Nevado, Selva y Cañón Solar"
        EnTitle = "4 ROTATING BIOMES";       EnSub = "Thermal Grove, Snowy Valley, Jungle & Solar Canyon"
    },
    @{
        File = "06_maestria_y_reliquias.png"; Shot = "30_maestria_reliquias.png"
        EsTitle = "MAESTRÍA Y RELIQUIAS"; EsSub = "150 niveles de talento y 4 reliquias del santuario"
        EnTitle = "MASTERY & RELICS";     EnSub = "150 mastery levels and 4 star-unlocked relics"
    },
    @{
        File = "07_refugio_vivo.png"; Shot = "02_lobby_living_t0.png"
        EsTitle = "UN REFUGIO SIEMPRE VIVO"; EsSub = "Paisajes animados, cabaña termal y mascotas activas"
        EnTitle = "A LIVING SANCTUARY";      EnSub = "Animated landscapes, cozy cabin & playful companions"
    },
    @{
        File = "08_huerto_y_tombola.png"; Shot = "40_tombola.png"
        EsTitle = "HUERTO Y TÓMBOLA DIARIA"; EsSub = "Giro gratis diario, Taller Frutal y Paseo de Huellas"
        EnTitle = "ORCHARD & DAILY WHEEL";   EnSub = "Daily free spin, Fruit Workshop & Footprint Trail"
    }
)

function Build-PhoneScreenshot([string]$outPath, [string]$shotPath, [string]$title, [string]$subtitle) {
    $bmp = New-Object System.Drawing.Bitmap(1080, 1920, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    $g.DrawImage($backdropImg, (New-Object System.Drawing.Rectangle(0, 0, 1080, 1920)))

    $topGrad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)), (New-Object System.Drawing.Point(0, 390)),
        [System.Drawing.Color]::FromArgb(195, 14, 12, 34), [System.Drawing.Color]::FromArgb(0, 14, 12, 34)
    )
    $g.FillRectangle($topGrad, (New-Object System.Drawing.Rectangle(0, 0, 1080, 390)))
    $topGrad.Dispose()

    Draw-OutlinedText $g $title "Segoe UI" 45 ([System.Drawing.FontStyle]::Bold) 540 80 ([System.Drawing.StringAlignment]::Center) `
        ([System.Drawing.Color]::FromArgb(255, 255, 206, 76)) ([System.Drawing.Color]::FromArgb(255, 44, 28, 58)) 11.0
    Draw-OutlinedText $g $subtitle "Segoe UI" 24 ([System.Drawing.FontStyle]::Bold) 540 174 ([System.Drawing.StringAlignment]::Center) `
        ([System.Drawing.Color]::FromArgb(255, 253, 241, 214)) ([System.Drawing.Color]::FromArgb(255, 32, 20, 48)) 6.5

    $divBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 37, 241, 216))
    $g.FillRectangle($divBrush, 390, 244, 300, 5)
    $divBrush.Dispose()

    Draw-FramedPhone $g $shotPath 108 294 864 1536 44 7.0

    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

foreach ($c in $phoneCards) {
    $srcShot = "$vis173\$($c.Shot)"
    Build-PhoneScreenshot "$esDir\$($c.File)" $srcShot $c.EsTitle $c.EsSub
    Build-PhoneScreenshot "$enDir\$($c.File)" $srcShot $c.EnTitle $c.EnSub
    Write-Host "Created ES & EN phone screenshots (v1.7.3): $($c.File)"
}

# ==============================================================================
# 5. Four Landscape Tablet / Large-Screen Showcase Cards (1920x1080 PNG) ES & EN
# ==============================================================================
$tabletCards = @(
    @{
        File = "tablet_01_combate_y_oleada.png"
        ShotLeft = "62_guia_fusionar.png"; ShotRight = "05_modo_oleada_cartas_ia.png"
        EsLine1 = "FUSIONA, DEFIENDE"; EsLine2 = "Y DOMINA 3 CARRILES"
        EsSub   = "Estrategia táctil con guía jugable desde el primer segundo."
        EsPills = @("Guía jugable integrada en Nivel 1-01", "Oleada en 3 carriles con mano de 4 cartas", "Comandante IA opcional y Pulso Termal")
        EnLine1 = "MERGE, DEFEND";     EnLine2 = "& MASTER 3 LANES"
        EnSub   = "Tactile strategy with a playable first-battle tutorial."
        EnPills = @("Playable Stage 1-01 merge tutorial", "3-lane Card Wave with 4-card hand", "Optional Tactical AI & Thermal Pulse")
    },
    @{
        File = "tablet_02_evoluciones_y_equipo.png"
        ShotLeft = "55_alquimista_4.png"; ShotRight = "28_asedio_solar.png"
        EsLine1 = "25 GUARDIANES Y";   EsLine2 = "EVOLUCIÓN EN 4 ETAPAS"
        EsSub   = "Sube tus cartas de aprendiz a forma ascendida."
        EsPills = @("Animaciones cuadro a cuadro en combate", "4 etapas visuales y de poder por carta", "Asedio Solar con 3 barricadas y orbes")
        EnLine1 = "25 GUARDIANS &";    EnLine2 = "4-STAGE EVOLUTIONS"
        EnSub   = "Ascend your heroes from rookie to legendary forms."
        EnPills = @("Hand-crafted frame-by-frame sprites", "4 visual & combat evolution tiers", "Solar Siege with 3 barricades & orbs")
    },
    @{
        File = "tablet_03_regiones_y_maestria.png"
        ShotLeft = "64_ruta_dos_torres.png"; ShotRight = "30_maestria_reliquias.png"
        EsLine1 = "40 REGIONES, JEFES"; EsLine2 = "Y RELIQUIAS"
        EsSub   = "Progresión duradera a través de 320+ niveles."
        EsPills = @("Etapas de Dos Torres desde Región 2-04", "4 biomas rotativos y jefes de región", "150 niveles de Maestría y 4 Reliquias")
        EnLine1 = "40 REGIONS, BOSSES"; EnLine2 = "& SANCTUARY RELICS"
        EnSub   = "Long-term progression across 320+ crafted stages."
        EnPills = @("Twin-lane Two-Tower maps from 2-04", "4 rotating biomes & region bosses", "150 Mastery levels & 4 star Relics")
    },
    @{
        File = "tablet_04_refugio_y_huerto.png"
        ShotLeft = "02_lobby_living_t0.png"; ShotRight = "40_tombola.png"
        EsLine1 = "REFUGIO VIVO Y";    EsLine2 = "HUERTO DE JUEGOS"
        EsSub   = "Un santuario acogedor entre batalla y batalla."
        EsPills = @("Paisajes vivos y Casa de las Termas", "Tómbola diaria con giro gratuito", "Taller Frutal, Luciérnagas y Huellas")
        EnLine1 = "LIVING SANCTUARY";  EnLine2 = "& ORCHARD MINIGAMES"
        EnSub   = "A cozy animated home between tactical waves."
        EnPills = @("Animated landscapes & Hot Spring Cabin", "Daily free-spin Orchard Prize Wheel", "Fruit Workshop, Fireflies & Trail")
    }
)

function Build-TabletScreenshot(
    [string]$outPath, [string]$shotL, [string]$shotR,
    [string]$line1, [string]$line2, [string]$sub, [string[]]$pills
) {
    $bmp = New-Object System.Drawing.Bitmap(1920, 1080, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    # Aspect-fill twilight HubBackdrop across 1920x1080
    $bgAspect = [float]$backdropImg.Width / [float]$backdropImg.Height
    $dstW = 1920.0; $dstH = 1080.0
    $cropW = [float]$backdropImg.Width
    $cropH = $cropW / ($dstW / $dstH)
    if ($cropH -gt $backdropImg.Height) {
        $cropH = [float]$backdropImg.Height
        $cropW = $cropH * ($dstW / $dstH)
    }
    $cx0 = ($backdropImg.Width - $cropW) * 0.5
    $cy0 = ($backdropImg.Height - $cropH) * 0.35
    $g.DrawImage($backdropImg, (New-Object System.Drawing.RectangleF(0, 0, 1920, 1080)), (New-Object System.Drawing.RectangleF($cx0, $cy0, $cropW, $cropH)), [System.Drawing.GraphicsUnit]::Pixel)

    # Smooth left editorial readability gradient
    $leftGrad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)), (New-Object System.Drawing.Point(1080, 0)),
        [System.Drawing.Color]::FromArgb(215, 14, 12, 34), [System.Drawing.Color]::FromArgb(15, 14, 12, 34)
    )
    $g.FillRectangle($leftGrad, (New-Object System.Drawing.Rectangle(0, 0, 1080, 1080)))
    $leftGrad.Dispose()

    # Brand pill top-left
    $brandPill = New-RoundedRectPath 76 116 420 46 23
    $bBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(215, 24, 20, 52))
    $bRim = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 37, 241, 216), 2.4)
    $g.FillPath($bBg, $brandPill)
    $g.DrawPath($bRim, $brandPill)
    $bBg.Dispose(); $bRim.Dispose(); $brandPill.Dispose()

    Draw-OutlinedText $g "CAPY MERGE DEFENSE · NOVVIN GAMES" "Segoe UI" 14 ([System.Drawing.FontStyle]::Bold) 286 127 ([System.Drawing.StringAlignment]::Center) `
        ([System.Drawing.Color]::FromArgb(255, 37, 241, 216)) ([System.Drawing.Color]::FromArgb(255, 22, 14, 38)) 3.0

    # 2-line bold golden commercial headline (42pt keeps generous safe margin before left phone bezel)
    Draw-OutlinedText $g $line1 "Segoe UI" 42 ([System.Drawing.FontStyle]::Bold) 76 206 ([System.Drawing.StringAlignment]::Near) `
        ([System.Drawing.Color]::FromArgb(255, 255, 206, 76)) ([System.Drawing.Color]::FromArgb(255, 44, 28, 58)) 10.0
    Draw-OutlinedText $g $line2 "Segoe UI" 42 ([System.Drawing.FontStyle]::Bold) 76 280 ([System.Drawing.StringAlignment]::Near) `
        ([System.Drawing.Color]::FromArgb(255, 255, 232, 148)) ([System.Drawing.Color]::FromArgb(255, 44, 28, 58)) 10.0

    # Aqua divider accent
    $divBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 37, 241, 216))
    $g.FillRectangle($divBrush, 78, 374, 240, 6)
    $divBrush.Dispose()

    # Warm cream subtitle bounded inside left 720px editorial column (wraps cleanly, zero bezel collision)
    Draw-OutlinedText $g $sub "Segoe UI" 22 ([System.Drawing.FontStyle]::Bold) 76 404 ([System.Drawing.StringAlignment]::Near) `
        ([System.Drawing.Color]::FromArgb(255, 253, 241, 214)) ([System.Drawing.Color]::FromArgb(255, 28, 18, 44)) 5.5 715

    # 3 feature callout pills
    $pyPill = 540
    foreach ($pillText in $pills) {
        $pPath = New-RoundedRectPath 76 $pyPill 680 76 20
        $pFill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(205, 28, 22, 56))
        $pRim  = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(215, 242, 174, 46), 2.6)
        $g.FillPath($pFill, $pPath)
        $g.DrawPath($pRim, $pPath)
        $pFill.Dispose(); $pRim.Dispose(); $pPath.Dispose()

        # Glowing aqua gem dot
        $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 37, 241, 216))
        $g.FillEllipse($dotBrush, 106, ($pyPill + 29), 18, 18)
        $dotBrush.Dispose()

        Draw-OutlinedText $g $pillText "Segoe UI" 20 ([System.Drawing.FontStyle]::Bold) 142 ($pyPill + 20) ([System.Drawing.StringAlignment]::Near) `
            ([System.Drawing.Color]::FromArgb(255, 248, 244, 232)) ([System.Drawing.Color]::FromArgb(255, 24, 14, 40)) 4.5
        $pyPill += 102
    }

    # Right showcase: Two crisp staggered 9:16 live v1.7.3 phones (459x816 each -> exact 9:16!)
    Draw-FramedPhone $g $shotL 864 88 459 816 30 5.5
    Draw-FramedPhone $g $shotR 1384 176 459 816 30 5.5

    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

foreach ($t in $tabletCards) {
    $srcL = "$vis173\$($t.ShotLeft)"
    $srcR = "$vis173\$($t.ShotRight)"
    Build-TabletScreenshot "$tabEsDir\$($t.File)" $srcL $srcR $t.EsLine1 $t.EsLine2 $t.EsSub $t.EsPills
    Build-TabletScreenshot "$tabEnDir\$($t.File)" $srcL $srcR $t.EnLine1 $t.EnLine2 $t.EnSub $t.EnPills
    Write-Host "Created ES & EN 16:9 tablet showcase (1920x1080): $($t.File)"
}

$backdropImg.Dispose()
Write-Host "ALL v1.7.3 PLAY STORE KIT ASSETS (ICON + ADAPTIVE + FEATURE + 8 PHONE + 4 TABLET) GENERATED CLEANLY!"
