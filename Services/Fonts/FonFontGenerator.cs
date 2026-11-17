// ============================================================================
// FonFontGenerator.cs
// ============================================================================
// Генерация .fon из TTF/OTF: растеризация ASCII и кириллицы А–я.
// 
// Автор: Likus
// 17.11.2026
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
        /// <param name="typefacePath">Путь к TTF/OTF.</param>
        /// <param name="size">Высота строки (ячейки) в пикселях, как в Dash7.</param>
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

            // В Dash7 Size — это высота строки (ячейки), а не размер em.
            // Например, Size=50 для beer money даёт em ≈ 40, и заглавная A
            // получается 21×31, как в test.fon оригинальной программы.
            // Если рисовать сразу в em=50, глифы выходят на ~25% крупнее:
            // 26×39, и крупа шрифта на панели выглядит вдвое заметнее.
            float emSize = FontSizeResolver.ResolveEmSize(typeface, size);

            using var skFont = new SKFont(typeface, emSize);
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
            float embolden = ResolveEmbolden(size);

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
                        embolden,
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
            float embolden,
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

            // Floor, а не Round: верх глифа не должен оказаться выше битмапа.
            // Иначе при дробном ascent верхний ряд сглаживания обрезается,
            // и на панели у букв появляется рваный верхний край.
            int yOffset = (int)Math.Floor(ascent + inkTop);

            if (yOffset < 0)
                yOffset = 0;

            using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Transparent);

                // Битмап ставится на холст в точку (перо + XOffset, верх строки +
                // YOffset). Поэтому контур надо рисовать со сдвигом на ту же
                // целую точку, сохраняя дробную фазу. Если рисовать от -ink.Left
                // и -ink.Top, чернила прилипают к краю битмапа, сглаживание
                // съезжает на нецелый пиксель и на панели буквы выглядят
                // размытыми или обрезанными (особенно на мелких кеглях).
                canvas.DrawText(
                    text,
                    -xOffset,
                    ascent - yOffset,
                    SKTextAlign.Left,
                    skFont,
                    paint);

                // Оригинальный FontGen рисует TTF чуть жирнее Skia:
                // при размере 50 его .fon содержит ~13,6 тыс. полностью
                // закрашенных пикселей против ~7 тыс. у Skia. Без этой
                // компенсации буквы на панели выглядят тоньше и «грязнее»:
                // штрихи состоят из полутонов вместо плотных пикселей.
                if (embolden > 0)
                {
                    using var stroke = new SKPaint
                    {
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = embolden,
                        StrokeJoin = SKStrokeJoin.Round,
                        StrokeCap = SKStrokeCap.Round,
                        IsAntialias = true,
                        Color = SKColors.White
                    };

                    canvas.DrawText(
                        text,
                        -xOffset,
                        ascent - yOffset,
                        SKTextAlign.Left,
                        skFont,
                        stroke);
                }
            }

            byte[] data = Pack4bpp(bitmap);
            return new FonGlyph(codePoint, width, height, xOffset, yOffset, advance, 0, data);
        }

        /// <summary>
        /// Толщина компенсирующего штриха. Подобрана по test.fon:
        /// при размере ячейки 50 оригинал даёт 0,85 px.
        /// </summary>
        public static float ResolveEmbolden(int cellSize) =>
            FontSizeResolver.ResolveEmbolden(cellSize);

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

                    // Skia отдаёт маску глифа уже с гамма-коррекцией: 16 уровней
                    // вида 255*(i/15)^(1/2.2), поэтому самый бледный пиксель
                    // получается ~71 (28% непрозрачности). В .fon, как и в
                    // нативных Magistral*.fon, хранится линейная 4bpp-покрытие,
                    // где есть уровни 1–3 (7–20%). Без обратной гаммы у букв
                    // пропадает мягкий край, а на панели появляется жёсткий
                    // серый ореол — те самые пиксельные артефакты.
                    double coverage = Math.Pow(alpha / 255.0, 2.2);
                    byte value = (byte)Math.Clamp((int)Math.Round(coverage * 15.0), 0, 15);

                    if (value == 0)
                        continue;

                    int index = y * stride + x / 2;

                    if ((x & 1) == 0)
                        data[index] |= (byte)(value << 4);
                    else
                        data[index] |= value;
                }
            }

            return data;
        }
    }
}
