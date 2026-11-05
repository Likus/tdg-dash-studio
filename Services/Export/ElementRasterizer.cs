// ============================================================================
// ElementRasterizer.cs
// ============================================================================
// Растеризация статических элементов в память для последующего запекания.
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

using System;
using System.Globalization;
using System.IO;
using SkiaSharp;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Export
{
    /// <summary>
    /// Рисует прямоугольники и текст в SKBitmap без участия UI.
    /// </summary>
    internal static class ElementRasterizer
    {
        /// <summary>
        /// Рисует прямоугольник с заливкой или градиентом.
        /// </summary>
        public static SKBitmap RenderRectangle(
            RectangleElement element,
            ColorAsset primaryColor,
            ColorAsset? secondaryColor)
        {
            int width = Math.Max(1, (int)Math.Round(element.Width));
            int height = Math.Max(1, (int)Math.Round(element.Height));

            var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);

            using var paint = new SKPaint { IsAntialias = false };
            var rect = new SKRect(0, 0, width, height);
            var color1 = ParseColor(primaryColor.Hex);

            if (element.FillMode == RectangleFillMode.Solid)
            {
                paint.Color = color1;
                canvas.DrawRect(rect, paint);
                return bitmap;
            }

            if (secondaryColor is null)
            {
                throw new InvalidOperationException(
                    "Для градиентной заливки не выбран второй цвет.");
            }

            var color2 = ParseColor(secondaryColor.Hex);
            var start = new SKPoint(0, 0);
            var end = element.FillMode == RectangleFillMode.VerticalGradient
                ? new SKPoint(0, height)
                : new SKPoint(width, 0);

            using var shader = SKShader.CreateLinearGradient(
                start,
                end,
                new[] { color1, color2 },
                new[] { 0f, 1f },
                SKShaderTileMode.Clamp);

            paint.Shader = shader;
            canvas.DrawRect(rect, paint);
            return bitmap;
        }

        /// <summary>
        /// Рисует текст выбранным шрифтом и цветом.
        /// </summary>
        public static SKBitmap RenderText(
            TextElement element,
            FontAsset font,
            ColorAsset color)
        {
            int width = Math.Max(1, (int)Math.Round(element.Width));
            int height = Math.Max(1, (int)Math.Round(element.Height));

            var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);

            if (string.IsNullOrWhiteSpace(font.FullPath) || !System.IO.File.Exists(font.FullPath))
            {
                throw new FileNotFoundException(
                    $"Файл шрифта не найден: {font.FileName}",
                    font.FullPath);
            }

            using var typeface = SKTypeface.FromFile(font.FullPath)
                ?? throw new InvalidOperationException(
                    $"Не удалось загрузить шрифт: {font.FileName}");

            using var skFont = new SKFont(typeface, (float)Math.Max(1, element.FontSize));
            using var paint = new SKPaint
            {
                Color = ParseColor(color.Hex),
                IsAntialias = true
            };

            var metrics = skFont.Metrics;
            float baseline = Math.Abs(metrics.Ascent);

            canvas.DrawText(
                element.Text ?? "",
                0,
                baseline,
                SKTextAlign.Left,
                skFont,
                paint);

            return bitmap;
        }

        /// <summary>
        /// Преобразует HEX из библиотеки (#RRGGBB или #AARRGGBB) в SKColor.
        /// </summary>
        public static SKColor ParseColor(string? hex)
        {
            var value = (hex ?? "").Trim();
            if (value.StartsWith("#", StringComparison.Ordinal))
                value = value[1..];

            if (value.Length == 6)
                value = "FF" + value;

            if (value.Length != 8 ||
                !uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var argb))
            {
                throw new InvalidOperationException($"Неверный HEX-код цвета: \"{hex}\".");
            }

            byte a = (byte)((argb >> 24) & 0xFF);
            byte r = (byte)((argb >> 16) & 0xFF);
            byte g = (byte)((argb >> 8) & 0xFF);
            byte b = (byte)(argb & 0xFF);

            return new SKColor(r, g, b, a);
        }
    }
}
