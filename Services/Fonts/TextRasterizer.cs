// ============================================================================
// TextRasterizer.cs
// ============================================================================
// Рендер текста в SKBitmap для редактора и экспорта.
// .fon рисуется маской, TTF/OTF — через SkiaSharp с той же компенсацией
// веса, что и в предпросмотре.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.IO;
using Avalonia.Media;
using SkiaSharp;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Fonts
{
    /// <summary>
    /// Растеризует текст с учётом типа шрифта и цвета.
    /// </summary>
    public static class TextRasterizer
    {
        /// <summary>
        /// Возвращает растровое изображение текста или null, если шрифт
        /// недоступен. Вызывающий код владеет результатом.
        /// </summary>
        public static SKBitmap? Render(
            FontAsset font,
            string text,
            double fontSize,
            ColorAsset? color)
        {
            if (font.IsFon)
                return RenderFon(font, text, color);

            return RenderTrueType(font, text, fontSize, color);
        }

        private static SKBitmap? RenderFon(
            FontAsset font,
            string text,
            ColorAsset? color)
        {
            var fonFont = font.FonFont;
            if (fonFont is null)
                return null;

            var mask = fonFont.RenderMask(text);
            return CreateFromMask(mask.Width, mask.Height, mask.Alpha, color);
        }

        private static SKBitmap? RenderTrueType(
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

            var bitmap = new SKBitmap(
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

            return bitmap;
        }

        private static SKBitmap CreateFromMask(
            int width,
            int height,
            byte[] alpha,
            ColorAsset? color)
        {
            var textColor = ParseColor(color?.Hex);

            var bitmap = new SKBitmap(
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

            return bitmap;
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
