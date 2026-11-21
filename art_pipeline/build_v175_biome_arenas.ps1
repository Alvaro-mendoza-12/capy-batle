Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = "Stop"

$sdRefs = ([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object {
    -not $_.IsDynamic -and $_.Location -and ($_.GetName().Name -match '^System\.(Drawing|Private\.Windows)')
} | ForEach-Object { $_.Location }) | Select-Object -Unique

Add-Type -ReferencedAssemblies $sdRefs -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class ArenaWarp
{
    private static double CubicWeight(double x)
    {
        x = Math.Abs(x);
        if (x < 1.0) return 1.5 * x * x * x - 2.5 * x * x + 1.0;
        if (x < 2.0) return -0.5 * x * x * x + 2.5 * x * x - 4.0 * x + 2.0;
        return 0.0;
    }

    private static double MapPiecewise(double t, double[] dstKnots, double[] srcKnots)
    {
        if (t <= dstKnots[0]) return srcKnots[0];
        int last = dstKnots.Length - 1;
        if (t >= dstKnots[last]) return srcKnots[last];
        for (int i = 0; i < last; i++)
        {
            if (t >= dstKnots[i] && t <= dstKnots[i + 1])
            {
                double u = (t - dstKnots[i]) / (dstKnots[i + 1] - dstKnots[i]);
                return srcKnots[i] + u * (srcKnots[i + 1] - srcKnots[i]);
            }
        }
        return t;
    }

    public static void WarpTo1080x1920(
        string srcPath, string dstPath,
        double[] dstX, double[] srcX,
        double[] dstY, double[] srcY)
    {
        const int outW = 1080;
        const int outH = 1920;

        byte[] srcBuf;
        int sw, sh;
        using (var raw = Image.FromFile(srcPath))
        using (var srcBmp = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb))
        {
            sw = raw.Width;
            sh = raw.Height;
            using (var g = Graphics.FromImage(srcBmp))
            {
                g.DrawImage(raw, 0, 0, sw, sh);
            }
            var bd = srcBmp.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            srcBuf = new byte[sw * sh * 4];
            Marshal.Copy(bd.Scan0, srcBuf, 0, srcBuf.Length);
            srcBmp.UnlockBits(bd);
        }

        // Precompute separable X and Y source coordinates and Catmull-Rom weights for speed
        double[] mapX = new double[outW];
        double[] mapY = new double[outH];
        for (int x = 0; x < outW; x++) mapX[x] = MapPiecewise((x + 0.5) / outW, dstX, srcX) * sw - 0.5;
        for (int y = 0; y < outH; y++) mapY[y] = MapPiecewise((y + 0.5) / outH, dstY, srcY) * sh - 0.5;

        int[] ix0 = new int[outW];
        double[,] wx = new double[outW, 4];
        for (int x = 0; x < outW; x++)
        {
            int c = (int)Math.Floor(mapX[x]);
            double f = mapX[x] - c;
            ix0[x] = c;
            for (int k = 0; k < 4; k++) wx[x, k] = CubicWeight((k - 1) - f);
        }

        byte[] outBuf = new byte[outW * outH * 4];
        for (int y = 0; y < outH; y++)
        {
            int cy = (int)Math.Floor(mapY[y]);
            double fy = mapY[y] - cy;
            double wy0 = CubicWeight(-1 - fy), wy1 = CubicWeight(-fy), wy2 = CubicWeight(1 - fy), wy3 = CubicWeight(2 - fy);
            int y0 = Math.Max(0, Math.Min(sh - 1, cy - 1));
            int y1 = Math.Max(0, Math.Min(sh - 1, cy));
            int y2 = Math.Max(0, Math.Min(sh - 1, cy + 1));
            int y3 = Math.Max(0, Math.Min(sh - 1, cy + 2));
            int[] ys = { y0, y1, y2, y3 };
            double[] wys = { wy0, wy1, wy2, wy3 };

            int rowOff = y * outW * 4;
            for (int x = 0; x < outW; x++)
            {
                int cx = ix0[x];
                int x0 = Math.Max(0, Math.Min(sw - 1, cx - 1));
                int x1 = Math.Max(0, Math.Min(sw - 1, cx));
                int x2 = Math.Max(0, Math.Min(sw - 1, cx + 1));
                int x3 = Math.Max(0, Math.Min(sw - 1, cx + 2));
                int[] xs = { x0, x1, x2, x3 };

                double b = 0, g = 0, r = 0;
                for (int ky = 0; ky < 4; ky++)
                {
                    int sRow = ys[ky] * sw * 4;
                    double wKy = wys[ky];
                    double rb = 0, rg = 0, rr = 0;
                    for (int kx = 0; kx < 4; kx++)
                    {
                        int p = sRow + xs[kx] * 4;
                        double wKx = wx[x, kx];
                        rb += srcBuf[p]     * wKx;
                        rg += srcBuf[p + 1] * wKx;
                        rr += srcBuf[p + 2] * wKx;
                    }
                    b += rb * wKy;
                    g += rg * wKy;
                    r += rr * wKy;
                }

                int o = rowOff + x * 4;
                outBuf[o]     = (byte)Math.Max(0, Math.Min(255, Math.Round(b)));
                outBuf[o + 1] = (byte)Math.Max(0, Math.Min(255, Math.Round(g)));
                outBuf[o + 2] = (byte)Math.Max(0, Math.Min(255, Math.Round(r)));
                outBuf[o + 3] = 255;
            }
        }

        using (var dstBmp = new Bitmap(outW, outH, PixelFormat.Format32bppArgb))
        {
            var bd = dstBmp.LockBits(new Rectangle(0, 0, outW, outH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(outBuf, 0, bd.Scan0, outBuf.Length);
            dstBmp.UnlockBits(bd);
            dstBmp.Save(dstPath, ImageFormat.Png);
        }
    }
}
"@

$brain    = "C:\Users\gamer\.gemini\antigravity\brain\913c9a82-4610-4fbe-94c4-cf3756748ee9"
$proj     = "E:\CapyMergeDefense_Project"
$delivDir = "$proj\art_delivery_v175"
$bioDir   = "$delivDir\biomes"
New-Item -ItemType Directory -Force -Path $delivDir, $bioDir | Out-Null

# 1. Warp all 5 biome arenas to exact 1080x1920 aligned pixel-for-pixel to Unity StoryTrail & TowerTrails
$jobs = @(
    @{
        Name = "ArenaFrost.png"; Mode = "Loop"
        Src  = "$brain\vallenevado_arena_1795272073013.jpg"
        DstX = [double[]]@(0.0, 0.127, 0.869, 1.0)
        SrcX = [double[]]@(0.0, 0.151, 0.850, 1.0)
        DstY = [double[]]@(0.0, 0.234, 0.402, 0.660, 1.0)
        SrcY = [double[]]@(0.0, 0.249, 0.405, 0.651, 1.0)
    },
    @{
        Name = "ArenaJungle.png"; Mode = "Loop"
        Src  = "$brain\selvadelmanantial_arena_1795272082465.jpg"
        DstX = [double[]]@(0.0, 0.127, 0.869, 1.0)
        SrcX = [double[]]@(0.0, 0.166, 0.834, 1.0)
        DstY = [double[]]@(0.0, 0.234, 0.402, 0.660, 1.0)
        SrcY = [double[]]@(0.0, 0.281, 0.468, 0.719, 1.0)
    },
    @{
        Name = "ArenaDesert.png"; Mode = "Loop"
        Src  = "$brain\arena_desert_canonsolar_1795272082267.jpg"
        DstX = [double[]]@(0.0, 0.127, 0.869, 1.0)
        SrcX = [double[]]@(0.0, 0.153, 0.848, 1.0)
        DstY = [double[]]@(0.0, 0.234, 0.402, 0.660, 1.0)
        SrcY = [double[]]@(0.0, 0.245, 0.406, 0.674, 1.0)
    },
    @{
        Name = "TowersFrost.png"; Mode = "Towers"
        Src  = "$brain\vallenevado_towers_1795272076571.jpg"
        DstX = [double[]]@(0.0, 0.152, 0.848, 1.0)
        SrcX = [double[]]@(0.0, 0.154, 0.848, 1.0)
        DstY = [double[]]@(0.0, 0.224, 0.681, 1.0)
        SrcY = [double[]]@(0.0, 0.244, 0.676, 1.0)
    },
    @{
        Name = "TowersJungle.png"; Mode = "Towers"
        Src  = "$brain\selvadelmanantial_towers_battleground_v3_1795272121250.jpg"
        DstX = [double[]]@(0.0, 0.152, 0.848, 1.0)
        SrcX = [double[]]@(0.0, 0.153, 0.845, 1.0)
        DstY = [double[]]@(0.0, 0.224, 0.681, 1.0)
        SrcY = [double[]]@(0.0, 0.232, 0.668, 1.0)
    }
)

foreach ($j in $jobs) {
    $outPath = "$bioDir\$($j.Name)"
    [ArenaWarp]::WarpTo1080x1920($j.Src, $outPath, $j.DstX, $j.SrcX, $j.DstY, $j.SrcY)
    Write-Host "Aligned & exported 1080x1920 PNG: biomes\$($j.Name)"
}

# 2. Build visual verification sheet with exact Unity StoryTrail / TowerTrails + 12 rune slots overlay
$verifyItems = @(
    @{ Name = "REF_Arena (Meadow)";  Mode = "Loop";   Path = "$proj\unity_project\Assets\_Project\Resources\CapyStory\Arena.png" },
    @{ Name = "ArenaFrost (NEW)";    Mode = "Loop";   Path = "$bioDir\ArenaFrost.png" },
    @{ Name = "ArenaJungle (NEW)";   Mode = "Loop";   Path = "$bioDir\ArenaJungle.png" },
    @{ Name = "ArenaDesert (NEW)";   Mode = "Loop";   Path = "$bioDir\ArenaDesert.png" },
    @{ Name = "REF_Towers (Meadow)"; Mode = "Towers"; Path = "$proj\unity_project\Assets\_Project\Resources\CapyStory\Towers.png" },
    @{ Name = "TowersFrost (NEW)";   Mode = "Towers"; Path = "$bioDir\TowersFrost.png" },
    @{ Name = "TowersJungle (NEW)";  Mode = "Towers"; Path = "$bioDir\TowersJungle.png" },
    @{ Name = "REF_Desert (Towers)"; Mode = "Towers"; Path = "$proj\unity_project\Assets\_Project\Resources\CapyStory\Lodge\Desert.png" }
)

$pw = 360; $ph = 640; $gap = 12
$totalW = $verifyItems.Count * ($pw + $gap) + $gap
$totalH = $ph + 66
$sheet = New-Object System.Drawing.Bitmap($totalW, $totalH, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.Clear([System.Drawing.Color]::FromArgb(255, 16, 18, 26))

$font = New-Object System.Drawing.Font("Segoe UI", 12, [System.Drawing.FontStyle]::Bold)
$gold = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 206, 76))
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$pathPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, 255, 50, 90), 2.5)
$slotPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(205, 37, 241, 216), 1.6)
$portalBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 0, 255, 220))
$goalBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 255, 210, 40))

for ($idx = 0; $idx -lt $verifyItems.Count; $idx++) {
    $it = $verifyItems[$idx]
    $ox = $gap + $idx * ($pw + $gap)
    $oy = 46

    $img = [System.Drawing.Image]::FromFile($it.Path)
    $g.DrawImage($img, (New-Object System.Drawing.Rectangle($ox, $oy, $pw, $ph)))
    $lblBrush = if ($it.Name -match 'NEW') { $gold } else { $white }
    $g.DrawString($it.Name, $font, $lblBrush, $ox, 12)
    $img.Dispose()

    foreach ($cx in @(354, 540, 726)) {
        foreach ($cy in @(682, 828, 974, 1120)) {
            $g.DrawRectangle($slotPen, [float]($ox + ($cx - 80) / 3.0), [float]($oy + ($cy - 66) / 3.0), [float](160.0 / 3.0), [float](132.0 / 3.0))
        }
    }

    if ($it.Mode -eq "Loop") {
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
        foreach ($lx in @(164, 916)) {
            $g.DrawLine($pathPen, [float]($ox + $lx/3.0), [float]($oy + 430/3.0), [float]($ox + $lx/3.0), [float]($oy + 1308/3.0))
            $g.FillEllipse($portalBrush, [float]($ox + $lx/3.0 - 5), [float]($oy + 430/3.0 - 5), 10, 10)
            $g.FillEllipse($goalBrush,   [float]($ox + $lx/3.0 - 5), [float]($oy + 1308/3.0 - 5), 10, 10)
        }
    }
}

$sheet.Save("$delivDir\aligned_verification_sheet.png", [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $sheet.Dispose()
Remove-Item "$delivDir\raw_calibration_check.png" -ErrorAction SilentlyContinue
Write-Host "Saved aligned_verification_sheet.png (8-panel QA proof)"
