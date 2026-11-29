// ============================================================================
// BakingTests
// ============================================================================
// Проверка запекания: сглаженный и обычный варианты дают одинаковые
// размеры и координаты. Отдельно проверяется поворот ARROW вокруг
// точки вращения, смещённой от центра.
//
// Автор: Likus
// 29.11.2026
// ============================================================================

using System.IO;
using SkiaSharp;
using tdg_dash_studio.Services.Baking;

internal static partial class Program
{
    private static void TestBaking()
    {
        using var source = new SKBitmap(
            12,
            8,
            SKColorType.Rgba8888,
            SKAlphaType.Premul);

        using (var canvas = new SKCanvas(source))
            canvas.Clear(SKColors.White);

        var baking = new ImageBakingService();

        BakedImage normal = baking.BakeBitmap(
            source, 100, 100, 12, 8, 30, "bake-normal",
            cropToCanvas: false, supersample: 1);

        BakedImage smooth = baking.BakeBitmap(
            source, 100, 100, 12, 8, 30, "bake-smooth",
            cropToCanvas: false, supersample: 3);

        Check("запекание: обычный PNG создан",
            normal.Data.Length > 0 &&
            normal.Width > 0 &&
            normal.Height > 0);
        Check("запекание: сглаженный размер совпадает",
            smooth.Width == normal.Width &&
            smooth.Height == normal.Height);
        Check("запекание: сглаженные координаты совпадают",
            smooth.X == normal.X &&
            smooth.Y == normal.Y);
        Check("запекание: сглаженный PNG создан",
            smooth.Data.Length > 0);
    }

    private static void TestArrowBaking()
    {
        string root = CreateTempDirectory();

        try
        {
            string sourcePath = Path.Combine(root, "arrow.png");

            using (var source = new SKBitmap(
                       60,
                       43,
                       SKColorType.Rgba8888,
                       SKAlphaType.Premul))
            {
                using (var canvas = new SKCanvas(source))
                {
                    canvas.Clear(SKColors.Transparent);
                    using var paint = new SKPaint
                    {
                        Color = SKColors.White,
                        IsAntialias = false
                    };
                    canvas.DrawRect(new SKRect(0, 0, 60, 43), paint);
                }

                using var image = SKImage.FromBitmap(source);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                File.WriteAllBytes(sourcePath, data.ToArray());
            }

            var baking = new ImageBakingService();
            BakedPivotImage baked = baking.BakeAroundPivot(
                sourcePath,
                60,
                43,
                59,
                23,
                90,
                "arrow-off-center");

            Check("стрелка: размер после поворота",
                baked.Width == 43 && baked.Height == 60);

            using var decoded = SKBitmap.Decode(baked.Data);
            Check("стрелка: PNG не пустой",
                decoded is not null && CountOpaquePixels(decoded) > 100);
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static int CountOpaquePixels(SKBitmap bitmap)
    {
        int count = 0;

        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).Alpha > 0)
                    count++;
            }
        }

        return count;
    }
}
