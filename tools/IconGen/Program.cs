using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace IconGen;

/// <summary>
/// 產生 likej.hub 的圖示：深色圓角底、青色十字，十字上下有極淡的暈光。
/// 由 256 單位設計稿等比縮放，輸出多尺寸 ICO（PNG 內嵌）與幾個 PNG。
/// </summary>
public static class Program
{
    private static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };

    [STAThread]
    public static int Main(string[] args)
    {
        var outDir = args.Length > 0
            ? Path.GetFullPath(args[0])
            : Path.Combine(AppContext.BaseDirectory, "out");
        Directory.CreateDirectory(outDir);

        var frames = new List<(int Size, byte[] Png)>();
        foreach (var size in Sizes)
        {
            var png = Encode(Render(size));
            frames.Add((size, png));
            if (size is 32 or 64 or 256)
                File.WriteAllBytes(Path.Combine(outDir, "hub-" + size + ".png"), png);
        }

        File.WriteAllBytes(Path.Combine(outDir, "hub.ico"), BuildIco(frames));
        Console.WriteLine("wrote " + frames.Count + " frames to " + outDir);
        return 0;
    }

    private static BitmapSource Render(int size)
    {
        const double Design = 256.0;
        var scale = size / Design;

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(scale, scale));

            // 底板：深色圓角方形，邊緣一圈極淡的青色。
            var board = new RectangleGeometry(new Rect(6, 6, 244, 244), 58, 58);
            var fill = new LinearGradientBrush(
                Color.FromRgb(0x12, 0x1C, 0x24),
                Color.FromRgb(0x06, 0x0A, 0x0E),
                new Point(0.15, 0), new Point(0.85, 1));
            dc.DrawGeometry(fill, new Pen(new SolidColorBrush(Color.FromArgb(0x30, 0x22, 0xD3, 0xEE)), 2), board);

            var glow = new SolidColorBrush(Color.FromArgb(0x1E, 0x22, 0xD3, 0xEE));
            dc.PushTransform(new ScaleTransform(1.12, 1.12, 128, 128));
            dc.DrawGeometry(glow, null, Cross());
            dc.Pop();

            var light = new LinearGradientBrush(
                Color.FromRgb(0xB6, 0xFA, 0xFF),
                Color.FromRgb(0x22, 0xD3, 0xEE),
                new Point(0.3, 0), new Point(0.7, 1));
            dc.DrawGeometry(light, null, Cross());

            dc.Pop();
        }

        var bitmap = new RenderTargetBitmap(size * 4, size * 4, 96 * 4, 96 * 4, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        // 縮到目標尺寸，順便讓邊緣更平順（高解析渲染後縮小）。
        var scaled = new TransformedBitmap(bitmap,
            new ScaleTransform(1.0 / 4, 1.0 / 4));
        var frame = BitmapFrame.Create(scaled);
        var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        converted.Freeze();
        return converted;
    }

    /// <summary>十字：直桿較長，橫桿在上三分之一處，端點圓角。</summary>
    private static GeometryGroup Cross()
    {
        const double cx = 128;
        const double barWidth = 46;
        const double barTop = 40;
        const double barBottom = 216;
        const double armHalf = 62;
        const double armCenter = 106;
        const double armHeight = 46;

        var group = new GeometryGroup { FillRule = FillRule.Nonzero };
        group.Children.Add(new RectangleGeometry(
            new Rect(cx - barWidth / 2, barTop, barWidth, barBottom - barTop),
            barWidth / 2, barWidth / 2));
        group.Children.Add(new RectangleGeometry(
            new Rect(cx - armHalf, armCenter - armHeight / 2, armHalf * 2, armHeight),
            armHeight / 2, armHeight / 2));
        return group;
    }

    private static byte[] Encode(BitmapSource source)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>ICO 容器：每一張都用 PNG 內嵌（Vista 以後的格式）。</summary>
    private static byte[] BuildIco(List<(int Size, byte[] Png)> frames)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)frames.Count);

        var offset = 6 + frames.Count * 16;
        foreach (var (size, png) in frames)
        {
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(png.Length);
            writer.Write(offset);
            offset += png.Length;
        }

        foreach (var (_, png) in frames) writer.Write(png);
        writer.Flush();
        return stream.ToArray();
    }
}
