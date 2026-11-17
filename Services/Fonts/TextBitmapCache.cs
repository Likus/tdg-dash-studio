// ============================================================================
// TextBitmapCache.cs
// ============================================================================
// Рендер текста (TTF/OTF и .fon) в Bitmap для Avalonia.
// TTF/OTF рисуются через SkiaSharp, чтобы не зависеть от загрузки шрифта
// средствами Avalonia. Это тот же движок, которым пользуется экспорт.
// 
// Автор: Likus
// 17.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media;
using SkiaSharp;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Fonts
{
    /// <summary>
    /// Кэш готовых изображений текста для TTF/OTF и .fon.
    /// </summary>
    public static class TextBitmapCache
    {
        private const int MaxEntries = 256;

        private static readonly Dictionary<string, Avalonia.Media.Imaging.Bitmap> Cache =
            new(StringComparer.Ordinal);

        private static readonly object CacheLock = new();

        /// <summary>
        /// Возвращает изображение текста или null, если шрифт недоступен.
        /// Размер изображения рассчитывается по самому тексту, а не по
        /// текущим Width/Height элемента: так картинка не зависит от того,
        /// успел ли элемент обновить авторазмер.
        /// </summary>
        public static Avalonia.Media.Imaging.Bitmap? Get(
            FontAsset font,
            string text,
            double fontSize,
            ColorAsset? color)
        {
            string key = font.IsFon
                ? $"{font.Id}|fon|{color?.Hex ?? ""}|{text}"
                : $"{font.Id}|{fontSize:0.##}|{color?.Hex ?? ""}|{text}";

            lock (CacheLock)
            {
                if (Cache.TryGetValue(key, out var cached))
                    return cached;

                if (Cache.Count >= MaxEntries)
                    Cache.Clear();
            }

            var bitmap = font.IsFon
                ? RenderFon(font, text, color)
                : RenderTrueType(font, text, fontSize, color);

            if (bitmap is null)
                return null;

            lock (CacheLock)
            {
                Cache[key] = bitmap;
            }

            return bitmap;
        }

        /// <summary>
        /// Сбрасывает кэш.
        /// </summary>
        public static void Clear()
        {
            lock (CacheLock)
            {
                Cache.Clear();
            }
        }

        private static Avalonia.Media.Imaging.Bitmap? RenderFon(
            FontAsset font,
            string text,
            ColorAsset? color)
        {
            var fonFont = font.FonFont;
            if (fonFont is null)
                return null;

            var mask = fonFont.RenderMask(text);
            return CreateBitmap(mask.Width, mask.Height, mask.Alpha, color);
        }

        private static Avalonia.Media.Imaging.Bitmap? RenderTrueType(
            FontAsset font,
            string text,
            double fontSize,
            ColorAsset? color)
        {
            if (string.IsNullOrWhiteSpace(font.FullPath) || !File.Exists(font.FullPath))
                return null;

            using var typeface = SKTypeface.FromFile(font.FullPath);
            if (typeface is null)
                return null;

            using var skFont = new SKFont(
                typeface,
                FontSizeResolver.ResolveEmSize(typeface, fontSize));
            using var paint = new SKPaint
            {
                Color = ParseColor(color?.Hex),
                IsAntialias = true
            };

            var metrics = skFont.Metrics;
            float measureWidth = skFont.MeasureText(text ?? "", null);
            float measureHeight = metrics.Descent - metrics.Ascent;

            int width = Math.Max(1, (int)Math.Ceiling(measureWidth));
            int height = Math.Max(1, (int)Math.Ceiling(measureHeight));

            using var bitmap = new SKBitmap(
                width,
                height,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Transparent);

                float baseline = Math.Abs(metrics.Ascent);

                canvas.DrawText(
                    text ?? "",
                    0,
                    baseline,
                    SKTextAlign.Left,
                    skFont,
                    paint);

                float embolden = FontSizeResolver.ResolveEmbolden(fontSize);
                if (embolden > 0)
                {
                    using var stroke = new SKPaint
                    {
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = embolden,
                        StrokeJoin = SKStrokeJoin.Round,
                        StrokeCap = SKStrokeCap.Round,
                        IsAntialias = true,
                        Color = paint.Color
                    };

                    canvas.DrawText(
                        text ?? "",
                        0,
                        baseline,
                        SKTextAlign.Left,
                        skFont,
                        stroke);
                }
            }

            return Encode(bitmap);
        }

        private static Avalonia.Media.Imaging.Bitmap CreateBitmap(
            int width,
            int height,
            byte[] alpha,
            ColorAsset? color)
        {
            var textColor = ParseColor(color?.Hex);

            using var bitmap = new SKBitmap(
                width,
                height,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            bitmap.Erase(SKColors.Transparent);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    byte maskAlpha = alpha[y * width + x];
                    if (maskAlpha == 0)
                        continue;

                    byte a = (byte)(maskAlpha * textColor.Alpha / 255);
                    if (a == 0)
                        continue;

                    bitmap.SetPixel(x, y, new SKColor(
                        textColor.Red,
                        textColor.Green,
                        textColor.Blue,
                        a));
                }
            }

            return Encode(bitmap);
        }

        private static Avalonia.Media.Imaging.Bitmap Encode(SKBitmap bitmap)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100)
                ?? throw new InvalidOperationException("Не удалось закодировать текст в PNG.");
            using var stream = new MemoryStream(data.ToArray());

            return new Avalonia.Media.Imaging.Bitmap(stream);
        }

        private static SKColor ParseColor(string? hex)
        {
            try
            {
                var color = Color.Parse(hex ?? "#FFFFFFFF");
                return new SKColor(color.R, color.G, color.B, color.A);
            }
            catch
            {
                return SKColors.White;
            }
        }
    }
}
