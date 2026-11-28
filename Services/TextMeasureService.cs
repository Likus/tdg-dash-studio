// ============================================================================
// TextMeasureService.cs
// ============================================================================
// Измерение текста для TEXT-элементов.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using SkiaSharp;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services.Fonts;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Считает размеры текста по выбранному шрифту.
    /// </summary>
    public static class TextMeasureService
    {
        /// <summary>
        /// Возвращает размер текста в пикселях.
        /// </summary>
        public static Size Measure(string? text, FontAsset? font, double fontSize)
        {
            if (font is { IsFon: true } && font.FonFont is { } fonFont)
            {
                var (width, height) = fonFont.MeasureText(text);
                return new Size(width, height);
            }

            if (font is not null && !font.IsFon)
            {
                var skiaSize = MeasureTrueType(text, font, fontSize);
                if (skiaSize is { } measured)
                    return measured;
            }

            var family = font?.FontFamily ?? FontFamily.Default;

            try
            {
                var formatted = new FormattedText(
                    text ?? "",
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface(family),
                    Math.Max(1, fontSize),
                    Brushes.Black);

                return new Size(
                    Math.Max(1, formatted.WidthIncludingTrailingWhitespace),
                    Math.Max(1, formatted.Height));
            }
            catch
            {
                // В автотестах и при отсутствии платформы шрифтов
                // Avalonia недоступна: оцениваем размер по эм-квадрату.
                return new Size(
                    Math.Max(1, (text?.Length ?? 0) * Math.Max(1, fontSize) * 0.6),
                    Math.Max(1, fontSize * 1.2));
            }
        }

        private static Size? MeasureTrueType(string? text, FontAsset font, double fontSize)
        {
            if (string.IsNullOrWhiteSpace(font.FullPath) ||
                !System.IO.File.Exists(font.FullPath))
            {
                return null;
            }

            try
            {
                using var typeface = SKTypeface.FromFile(font.FullPath);
                if (typeface is null)
                    return null;

                using var skFont = new SKFont(
                    typeface,
                    FontSizeResolver.ResolveEmSize(typeface, fontSize));
                float width = skFont.MeasureText(text ?? "", null);
                var metrics = skFont.Metrics;
                float height = metrics.Descent - metrics.Ascent;

                return new Size(
                    Math.Max(1, Math.Ceiling(width)),
                    Math.Max(1, Math.Ceiling(height)));
            }
            catch
            {
                return null;
            }
        }
    }
}
