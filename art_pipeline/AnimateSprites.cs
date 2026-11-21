using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

// Bakes the deformation poses into regular texture atlases. Run via Export-Motion.ps1.
internal static class AnimateSprites
{
    private static int Size;
    private const int Columns = 10;
    private const int Frames = 60;
    private const double Tau = Math.PI * 2;

    private static void Main(string[] args)
    {
        string root = args[0];
        foreach (string group in new[] { "Heroes", "Enemies" })
        {
            foreach (string path in Directory.GetFiles(Path.Combine(root, group), "*.png"))
            {
                string id = Path.GetFileNameWithoutExtension(path);
                string output = Path.Combine(root, "Motion", group);
                Directory.CreateDirectory(output);
                if (args.Length == 3 && args[2] == "shot" && id != "capi_archer") continue;
                if (args.Length == 3 && args[2] == "mascot" && id != "mascot") continue;
                if (args.Length == 2 || args[2] == "mascot")
                    Bake(path, Path.Combine(output, id + ".png"), group == "Enemies", id, false, false);
                if (args.Length == 2 && (id == "capi_alchemist" || id == "capi_frost"))
                    Bake(path, Path.Combine(output, id + "Walk.png"), false, id, false, true);
                if (id == "capi_archer")
                {
                    string rig = Path.Combine(args[1], "ArcherRig.png");
                    Bake(File.Exists(rig) ? rig : path, Path.Combine(output, "ArcherShot.png"), false, id, true, false);
                }
            }
        }
    }

    private static void Bake(string source, string output, bool enemy, string id, bool shot, bool walk)
    {
        Size = id == "mascot" ? 252 : 152;
        int width = Size * Columns, height = Size * (Frames / Columns);
        int[] atlas = new int[width * height];
        int[] sprite = ReadSprite(source);
        for (int frame = 0; frame < Frames; frame++)
        {
            double time = frame / (double)Frames;
            double phase = time * Tau;
            double draw = shot ? Smooth(time / .49) * (1 - Smooth((time - .54) / .45)) : 0;
            double release = shot ? Smooth((time - .52) / .045) * (1 - Smooth((time - .62) / .34)) : 0;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    double u = (x - 6.0) / (Size - 12), v = (y - 6.0) / (Size - 12);
                    double sway = Math.Sin(phase + v * 8);
                    double cloth = (1 - Smooth(u / .51)) * Window(v, .40, .69, .16);
                    double head = Window(v, .20, .43, .11) * Window(u, .22, .72, .22);
                    double foot = Smooth((v - .65) / .17);
                    double side = Math.Cos((u - .28) * Math.PI * 3);
                    double sx = u - sway * cloth * (shot ? .043 : .029) - Math.Sin(phase) * .007 * head;
                    double sy = v - cloth * Math.Cos(phase * 2 + u * 8) * .018;
                    if (walk || enemy && id != "Queen")
                    {
                        double wing = id == "Moth" ? Smooth(Math.Abs(u - .5) / .5) : 0;
                        sx += Math.Sin(phase) * (side * .025 * foot + wing * .064);
                        sy += Math.Max(0, Math.Sin(phase) * side) * .049 * foot;
                        sy += Math.Cos(phase + u * 6) * wing * .085;
                    }
                    else
                    {
                        sy += Math.Sin(phase) * .012 * head;
                        sx += Math.Sin(phase) * .012 * foot * side;
                    }
                    if (shot)
                    {
                        // Front limb and bow remain forward as the other paw pulls the nock past the cheek.
                        double pullingPaw = Window(u, .41, .55, .16) * Window(v, .48, .60, .15);
                        double bow = Smooth((u - .67) / .25) * Window(v, .28, .72, .14);
                        sx += draw * (.125 * pullingPaw - .021 * bow);
                        sy += draw * .037 * pullingPaw - release * .021 * bow;
                        sy += Math.Sin((time - .52) * Tau * 7) * release * bow * .017;
                    }
                    int pixel = Sample(sprite, sx * Size - .5, sy * Size - .5);
                    int row = frame / Columns * Size + y;
                    int column = frame % Columns * Size + x;
                    atlas[row * width + column] = pixel;
                }
            }
        }
        using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
            Marshal.Copy(atlas, 0, data.Scan0, atlas.Length);
            bitmap.UnlockBits(data);
            if (shot && Path.GetFileNameWithoutExtension(source) == "ArcherRig")
                DrawBowDetails(bitmap);
            bitmap.Save(output, ImageFormat.Png);
        }
        Console.WriteLine(Path.GetFileName(output) + " · 60 poses");
    }

    private static void DrawBowDetails(Bitmap bitmap)
    {
        using (Graphics graphics = Graphics.FromImage(bitmap))
        using (var stringShade = new Pen(Color.FromArgb(255, 62, 34, 39), 1.8f))
        using (var stringLight = new Pen(Color.FromArgb(255, 233, 176, 104), .65f))
        using (var shaftShade = new Pen(Color.FromArgb(255, 68, 38, 37), 2.6f))
        using (var shaft = new Pen(Color.FromArgb(255, 255, 205, 125), 1.35f))
        using (var steel = new SolidBrush(Color.FromArgb(255, 249, 222, 193)))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            for (int frame = 0; frame < Frames; frame++)
            {
                float time = frame / (float)Frames;
                float draw = (float)(Smooth(time / .49) * (1 - Smooth((time - .54) / .45)));
                float spring = time < .533f ? draw : (float)(Math.Cos((time - .535f) * 52) * Math.Exp(-(time - .535f) * 17)) * .27f;
                int left = frame % Columns * Size;
                int top = frame / Columns * Size;
                PointF upper = PosePoint(left, top, .833f, .229f);
                PointF lower = PosePoint(left, top, .744f, .793f);
                PointF nock = PosePoint(left, top, .704f - spring * .238f, .557f - draw * .024f);
                // The upper strand and exposed part of the lower strand leave the front paw visible.
                graphics.DrawLine(stringShade, upper, nock);
                graphics.DrawLine(stringLight, upper, nock);
                PointF belowPaw = new PointF(nock.X * .52f + lower.X * .48f, nock.Y * .52f + lower.Y * .48f);
                graphics.DrawLine(stringShade, belowPaw, lower);
                graphics.DrawLine(stringLight, belowPaw, lower);
                if (time >= .535f) continue;
                PointF tip = PosePoint(left, top, .985f - draw * .102f, .53f - draw * .022f);
                graphics.DrawLine(shaftShade, nock, tip);
                graphics.DrawLine(shaft, nock, tip);
                graphics.FillPolygon(steel, new[] { tip, new PointF(tip.X - 6, tip.Y - 2.5f), new PointF(tip.X - 6, tip.Y + 2.5f) });
            }
        }
    }

    private static PointF PosePoint(int left, int top, float u, float v)
    {
        return new PointF(left + 6 + (Size - 12) * u, top + 6 + (Size - 12) * v);
    }

    private static int[] ReadSprite(string file)
    {
        using (var original = new Bitmap(file))
        using (var sprite = new Bitmap(Size, Size, PixelFormat.Format32bppArgb))
        {
            using (Graphics graphics = Graphics.FromImage(sprite))
            {
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(original, new Rectangle(0, 0, Size, Size));
            }
            BitmapData data = sprite.LockBits(new Rectangle(0, 0, Size, Size), ImageLockMode.ReadOnly, sprite.PixelFormat);
            var result = new int[Size * Size];
            Marshal.Copy(data.Scan0, result, 0, result.Length);
            sprite.UnlockBits(data);
            return result;
        }
    }

    private static int Sample(int[] pixels, double x, double y)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        if (ix < 0 || iy < 0 || ix >= Size - 1 || iy >= Size - 1) return 0;
        int i = iy * Size + ix;
        double a = x - ix, b = y - iy;
        int top = Mix(pixels[i], pixels[i + 1], a);
        int bottom = Mix(pixels[i + Size], pixels[i + Size + 1], a);
        return Mix(top, bottom, b);
    }

    private static int Mix(int from, int to, double t)
    {
        double a = (uint)from >> 24, b = (uint)to >> 24;
        double total = a * (1 - t) + b * t;
        if (total < 1) return 0;
        double weight = b * t / total;
        int result = (int)total << 24;
        for (int shift = 0; shift < 24; shift += 8)
        {
            int x = (from >> shift) & 255, y = (to >> shift) & 255;
            result |= (int)(x + (y - x) * weight) << shift;
        }
        return result;
    }

    private static double Smooth(double t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return t * t * (3 - 2 * t);
    }

    private static double Window(double u, double start, double end, double edge)
    {
        return Smooth((u - start + edge) / edge) * (1 - Smooth((u - end) / edge));
    }
}
