// ============================================================================
// FontSizeResolver.cs
// ============================================================================
// Пересчёт размера шрифта Dash7 (высота строки) в размер em для Skia.
//
// В .fon поле Size и FontSize элемента в Dash7 задают высоту ячейки
// (ascent + descent), а не размер em. Например, Size=50 для beer money
// соответствует em ≈ 40: заглавная A получается 21×31, как в test.fon
// оригинальной программы. Если рисовать сразу в em=50, глифы выходят
// примерно на 25% крупнее.
//
// Автор: Likus
// 17.11.2026
// ============================================================================

using System;
using SkiaSharp;

namespace tdg_dash_studio.Services.Fonts
{
    /// <summary>
    /// Преобразует размер строки в пунктах Dash7 в размер em для Skia.
    /// </summary>
    public static class FontSizeResolver
    {
        /// <summary>
        /// Подбирает em так, чтобы ascent + descent совпали с размером ячейки.
        /// </summary>
        public static float ResolveEmSize(SKTypeface typeface, double cellSize)
        {
            if (typeface is null)
                throw new ArgumentNullException(nameof(typeface));

            float cell = (float)Math.Max(1.0, cellSize);
            float em = cell;

            for (int i = 0; i < 4; i++)
            {
                using var probe = new SKFont(typeface, em);
                var metrics = probe.Metrics;
                float actual = -metrics.Ascent + metrics.Descent;

                if (actual <= 0)
                    break;

                float next = em * cell / actual;

                if (Math.Abs(next - em) < 0.05f)
                {
                    em = next;
                    break;
                }

                em = next;
            }

            return em;
        }

        /// <summary>
        /// Толщина компенсирующего штриха для TTF: оригинальный FontGen
        /// рисует чуть жирнее Skia. Подобрана по test.fon (0,85 px при 50).
        /// </summary>
        public static float ResolveEmbolden(double cellSize) =>
            (float)Math.Max(0.0, cellSize * 0.017);

        /// <summary>
        /// Подбирает em по файлу шрифта. Null, если шрифт не открылся.
        /// </summary>
        public static float? TryResolveEmSize(string? typefacePath, double cellSize)
        {
            if (string.IsNullOrWhiteSpace(typefacePath) ||
                !System.IO.File.Exists(typefacePath))
            {
                return null;
            }

            using var typeface = SKTypeface.FromFile(typefacePath);
            return typeface is null ? null : ResolveEmSize(typeface, cellSize);
        }
    }
}
