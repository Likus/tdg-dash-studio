// ============================================================================
// FonFontGenerator.cs
// ============================================================================
// Генерация .fon из TTF/OTF: растеризация ASCII и кириллицы А–я.
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using SkiaSharp;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Fonts
{
    /// <summary>
    /// Генерирует растровый .fon из TTF/OTF.
    /// </summary>
    public static class FonFontGenerator
    {
        private static readonly FonBlock[] DefaultBlocks =
        {
            new(0x20, 0x7E),
            new(0x410, 0x44F)
        };

        /// <summary>
        /// Генерирует .fon выбранного размера.
        /// </summary>
        public static FonFont Generate(string typefacePath, int size)
        {
            if (string.IsNullOrWhiteSpace(typefacePath))
                throw new ArgumentException("Не указан путь к шрифту.", nameof(typefacePath));

            if (!File.Exists(typefacePath))
                throw new FileNotFoundException($"Файл шрифта не найден: {typefacePath}", typefacePath);

            if (size <= 0 || size > 300)
                throw new ArgumentOutOfRangeException(nameof(size), "Размер шрифта должен быть от 1 до 300.");

            using var typeface = SKTypeface.FromFile(typefacePath)
                ?? throw new InvalidOperationException($"Не удалось загрузить шрифт: {typefacePath}");

            using var skFont = new SKFont(typeface, size);
            using var paint = new SKPaint
            {
                IsAntialias = true,
                Color = SKColors.White
            };

            var metrics = skFont.Metrics;
            float ascent = metrics.Ascent < 0 ? -metrics.Ascent : metrics.Ascent;

            var glyphs = new List<FonGlyph>();
            var missing = new HashSet<int>();
            int spaceAdvance = Math.Max(1, size / 2);

            foreach (var block in DefaultBlocks)
            {
                for (int codePoint = block.FirstChar; codePoint <= block.LastChar; codePoint++)
                {
                    var glyph = CreateGlyph(
                        typeface,
                        skFont,
                        paint,
                        ascent,
                        codePoint,
                        spaceAdvance,
                        out bool isMissing);

                    if (isMissing)
                        missing.Add(codePoint);

                    if (codePoint == 0x20)
                        spaceAdvance = Math.Max(1, glyph.Advance);

                    glyphs.Add(glyph);
                }
            }

            return new FonFont(4, size, DefaultBlocks, glyphs, missing);
        }

        private static FonGlyph CreateGlyph(
            SKTypeface typeface,
            SKFont skFont,
            SKPaint paint,
            float ascent,
            int codePoint,
            int fallbackAdvance,
            out bool isMissing)
        {
            var glyphId = typeface.GetGlyph(codePoint);
            isMissing = glyphId == 0;

            if (isMissing)
                return FonGlyph.CreateBlank(codePoint, 0, fallbackAdvance);

            string text = char.ConvertFromUtf32(codePoint);
            float[] advances = skFont.GetGlyphWidths(text, out SKRect[] bounds, paint);

            int advance = advances.Length > 0
                ? Math.Max(0, (int)Math.Round(advances[0]))
                : fallbackAdvance;

            if (bounds.Length == 0)
                return FonGlyph.CreateBlank(codePoint, 0, advance);

            var ink = bounds[0];
            if (ink.Width <= 0 || ink.Height <= 0)
                return FonGlyph.CreateBlank(codePoint, 0, advance);

            int xOffset = (int)Math.Floor(ink.Left);
            int inkTop = (int)Math.Floor(ink.Top);
            int width = Math.Max(1, (int)Math.Ceiling(ink.Right) - xOffset);
            int height = Math.Max(1, (int)Math.Ceiling(ink.Bottom) - inkTop);
            int yOffset = (int)Math.Round(ascent + inkTop);

            if (yOffset < 0)
                yOffset = 0;

            using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.DrawText(
                    text,
                    -ink.Left,
                    -ink.Top,
                    SKTextAlign.Left,
                    skFont,
                    paint);
            }

            byte[] data = Pack4bpp(bitmap);
            return new FonGlyph(codePoint, width, height, xOffset, yOffset, advance, 0, data);
        }

        private static byte[] Pack4bpp(SKBitmap bitmap)
        {
            int width = bitmap.Width;
            int height = bitmap.Height;
            int stride = (width + 1) / 2;
            var data = new byte[stride * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    byte alpha = bitmap.GetPixel(x, y).Alpha;
                    byte value = (byte)((alpha * 15 + 127) / 255);

                    if (value == 0)
                        continue;

                    int index = y * stride + x / 2;

                    if ((x & 1) == 0)
                        data[index] |= (byte)(value << 4);
                    else
                        data[index] |= value;
                }
            }

            int length = data.Length;
            while (length > 1 && data[length - 1] == 0)
                length--;

            if (length == data.Length)
                return data;

            var trimmed = new byte[length];
            Array.Copy(data, trimmed, length);
            return trimmed;
        }
    }
}
