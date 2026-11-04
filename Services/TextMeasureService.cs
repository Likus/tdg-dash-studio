// ============================================================================
// TextMeasureService.cs
// ============================================================================
// Измерение текста для TEXT-элементов.
// 
// Автор: Likus
// 04.11.2026
// ============================================================================

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using tdg_dash_studio.Models;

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
            var family = font?.FontFamily ?? FontFamily.Default;
            var typeface = new Typeface(family);

            var formatted = new FormattedText(
                text ?? "",
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                Math.Max(1, fontSize),
                Brushes.Black);

            return new Size(
                Math.Max(1, formatted.WidthIncludingTrailingWhitespace),
                Math.Max(1, formatted.Height));
        }
    }
}
