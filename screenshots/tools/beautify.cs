#:package SixLabors.ImageSharp@4.1.4
#:property ManagePackageVersionsCentrally=false

// Usage: dotnet run beautify.cs -- <rawDir> <outDir>
// Mirrors the ShareX "Beautify image" settings used for the Command Palette screenshots:
// margin 50, padding 0, rounded corner 14, gradient #FF512F -> #DD2476,
// shadow radius 30, opacity 80%, distance 10, angle 180 (straight down), black.
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

const int Margin = 50, Corner = 14, ShadowRadius = 30, ShadowDistance = 10;
const float ShadowOpacity = 0.8f;

Directory.CreateDirectory(args[1]);
foreach (string file in Directory.GetFiles(args[0], "*.png"))
{
    using Image<Rgba32> shot = Image.Load<Rgba32>(file);
    Rectangle content = NonBlackBounds(shot);
    shot.Mutate(x => x.Crop(content));
    RoundCorners(shot, Corner);

    int w = shot.Width + Margin * 2, h = shot.Height + Margin * 2;
    using Image<Rgba32> canvas = new(w, h);
    Rgba32 from = Color.ParseHex("#FF512F").ToPixel<Rgba32>(), to = Color.ParseHex("#DD2476").ToPixel<Rgba32>();
    canvas.ProcessPixelRows(rows =>
    {
        for (int y = 0; y < h; y++)
        {
            Span<Rgba32> row = rows.GetRowSpan(y);
            for (int x = 0; x < w; x++)
            {
                // Diagonal, top-left to bottom-right.
                float t = (x * (float)w + y * (float)h) / (w * (float)w + h * (float)h);
                row[x] = new Rgba32(
                    (byte)(from.R + (to.R - from.R) * t),
                    (byte)(from.G + (to.G - from.G) * t),
                    (byte)(from.B + (to.B - from.B) * t), 255);
            }
        }
    });

    using Image<Rgba32> shadow = new(w, h);
    byte alpha = (byte)(255 * ShadowOpacity);
    shadow.ProcessPixelRows(rows =>
    {
        for (int y = Margin + ShadowDistance; y < Margin + ShadowDistance + shot.Height; y++)
        {
            Span<Rgba32> row = rows.GetRowSpan(Math.Min(y, h - 1));
            for (int x = Margin; x < Margin + shot.Width; x++)
            {
                row[x] = new Rgba32(0, 0, 0, alpha);
            }
        }
    });
    shadow.Mutate(x => x.GaussianBlur(ShadowRadius / 2f));

    canvas.Mutate(x => x
        .DrawImage(shadow, 1f)
        .DrawImage(shot, new Point(Margin, Margin), 1f));
    string dest = System.IO.Path.Combine(args[1], System.IO.Path.GetFileName(file));
    canvas.SaveAsPng(dest);
    Console.WriteLine($"{System.IO.Path.GetFileName(file)}: {w}x{h}");
}

// Box around everything that isn't the black backdrop.
static Rectangle NonBlackBounds(Image<Rgba32> img)
{
    int minX = img.Width, minY = img.Height, maxX = -1, maxY = -1;
    img.ProcessPixelRows(rows =>
    {
        for (int y = 0; y < rows.Height; y++)
        {
            Span<Rgba32> row = rows.GetRowSpan(y);
            for (int x = 0; x < row.Length; x++)
            {
                Rgba32 p = row[x];
                if (p.R + p.G + p.B > 24)
                {
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                }
            }
        }
    });
    return maxX < 0 ? new Rectangle(0, 0, img.Width, img.Height) : new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
}

// Anti-aliased rounded-rectangle alpha mask.
static void RoundCorners(Image<Rgba32> img, int r)
{
    int w = img.Width, h = img.Height;
    img.ProcessPixelRows(rows =>
    {
        for (int y = 0; y < h; y++)
        {
            Span<Rgba32> row = rows.GetRowSpan(y);
            for (int x = 0; x < w; x++)
            {
                double cx = x + 0.5 < r ? r : x + 0.5 > w - r ? w - r : x + 0.5;
                double cy = y + 0.5 < r ? r : y + 0.5 > h - r ? h - r : y + 0.5;
                double d = Math.Sqrt(Math.Pow(x + 0.5 - cx, 2) + Math.Pow(y + 0.5 - cy, 2));
                double cover = Math.Clamp(r - d + 0.5, 0, 1);
                row[x].A = (byte)Math.Round(row[x].A * cover);
            }
        }
    });
}
