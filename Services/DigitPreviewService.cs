// ============================================================================
// DigitPreviewService.cs
// ============================================================================
// Формирует тестовую строку для предпросмотра DIGT в редакторе.
// Для INPUT:DATA и INPUT:TIME_* значение берётся из системных часов.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using System.Globalization;
using System.Text;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Форматирование тестового значения DIGT.
    /// </summary>
    public static class DigitPreviewService
    {
        /// <summary>
        /// Возвращает строку для показа в редакторе.
        /// Входной сигнал задаёт данные, а FORMAT — только расположение
        /// разделителей. Поэтому, например, время можно показать
        /// в формате даты, а дату — без разделителей.
        /// </summary>
        public static string Format(
            DigitElement element,
            DateTime? systemTime = null)
        {
            DateTime now = systemTime ?? DateTime.Now;

            if (TryGetSystemDigits(element.Input, now, out string digits))
                return FormatSystemDigits(digits, element.Format);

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

        /// <summary>
        /// Использует ли элемент системный сигнал даты или времени.
        /// </summary>
        public static bool UsesSystemSignal(string? input) =>
            SystemSignalCatalog.IsSystemSignal(input);

        /// <summary>
        /// Неформатированные цифры системного сигнала.
        /// </summary>
        private static bool TryGetSystemDigits(
            string? input,
            DateTime now,
            out string digits)
        {
            switch (SystemSignalCatalog.Normalize(input))
            {
                case SystemSignalCatalog.Data:
                    digits = now.ToString("ddMMyy", CultureInfo.InvariantCulture);
                    return true;

                case SystemSignalCatalog.TimeHHMM:
                    digits = now.ToString("HHmm", CultureInfo.InvariantCulture);
                    return true;

                case SystemSignalCatalog.TimeHHMMSS:
                    digits = now.ToString("HHmmss", CultureInfo.InvariantCulture);
                    return true;

                default:
                    digits = "";
                    return false;
            }
        }

        /// <summary>
        /// Раскладывает цифры системного сигнала по маске FORMAT.
        /// </summary>
        private static string FormatSystemDigits(
            string digits,
            DigitFormat format)
        {
            if (format == DigitFormat.Numeric)
                return digits;

            string? mask = GetFormatMask(format);
            return mask is null ? digits : ApplyMask(mask, digits);
        }

        private static string? GetFormatMask(DigitFormat format) => format switch
        {
            DigitFormat.TimeMinutes => "XX:XX",
            DigitFormat.TimeSeconds => "XX:XX:XX",
            DigitFormat.TimeDetailed => "X:XX.XXX",
            DigitFormat.Data => "XX/XX/XX",
            DigitFormat.MinSecMs => "XX:XX:XX",
            _ => null
        };

        /// <summary>
        /// Подставляет цифры в позиции X, сохраняя разделители маски.
        /// Если цифры закончились, остаток маски и висячий разделитель
        /// отбрасываются.
        /// </summary>
        private static string ApplyMask(string mask, string digits)
        {
            var builder = new StringBuilder();
            int index = 0;

            foreach (char symbol in mask)
            {
                if (symbol == 'X')
                {
                    if (index >= digits.Length)
                        break;

                    builder.Append(digits[index++]);
                }
                else if (index < digits.Length)
                {
                    builder.Append(symbol);
                }
            }

            return builder.ToString();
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
