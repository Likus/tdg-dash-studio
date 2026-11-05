// ============================================================================
// DigitPreviewService.cs
// ============================================================================
// Формирует тестовую строку для предпросмотра DIGT в редакторе.
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

using System;
using System.Globalization;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Форматирование тестового значения DIGT.
    /// </summary>
    public static class DigitPreviewService
    {
        /// <summary>
        /// Возвращает строку для показа в редакторе.
        /// </summary>
        public static string Format(DigitElement element)
        {
            return element.Format switch
            {
                DigitFormat.Numeric => FormatNumeric(element.PreviewValue, element.Dps),
                DigitFormat.TimeMinutes => FormatTimeMinutes(element.PreviewValue),
                DigitFormat.TimeSeconds => FormatTimeSeconds(element.PreviewValue),
                DigitFormat.TimeDetailed => FormatTimeDetailed(element.PreviewValue),
                DigitFormat.Data => "01/02/03",
                DigitFormat.MinSecMs => FormatTimeDetailed(element.PreviewValue),
                _ => FormatNumeric(element.PreviewValue, element.Dps)
            };
        }

        private static string FormatNumeric(double value, int dps)
        {
            int decimals = Math.Clamp(dps, 0, 10);
            return value.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        private static string FormatTimeMinutes(double value)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, value));
            int totalMinutes = (int)time.TotalMinutes;
            return $"{totalMinutes:00}:{time.Seconds:00}";
        }

        private static string FormatTimeSeconds(double value)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, value));
            int totalHours = Math.Min(99, (int)time.TotalHours);
            return $"{totalHours:00}:{time.Minutes:00}:{time.Seconds:00}";
        }

        private static string FormatTimeDetailed(double value)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, value));
            int totalMinutes = (int)time.TotalMinutes;
            return $"{totalMinutes}:{time.Seconds:00}.{time.Milliseconds:000}";
        }
    }
}
