// ============================================================================
// AxisCatalog.cs
// ============================================================================
// Справочник ноды AXIS: имя, значения таблицы и проверки.
// 
// Автор: Likus
// 08.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Таблица значений AXIS для CONVERT.
    /// </summary>
    public static class AxisCatalog
    {
        /// <summary>Ключ поля номера оси.</summary>
        public const string NumberKey = "axis";

        /// <summary>Ключ поля значений оси.</summary>
        public const string ValuesKey = "values";

        /// <summary>Минимум точек в оси.</summary>
        public const int MinPoints = 2;

        /// <summary>Максимум точек в оси.</summary>
        public const int MaxPoints = 32;

        /// <summary>Максимальный номер оси.</summary>
        public const int MaxNumber = 999;

        /// <summary>Значения новой оси по умолчанию.</summary>
        public const string DefaultValues = "0|1";

        /// <summary>
        /// Имя ноды в нативном формате.
        /// </summary>
        public static string FormatNodeName(int number) => $"AXIS.{number}";

        /// <summary>
        /// Разбирает номер оси.
        /// </summary>
        public static bool TryParseNumber(string? value, out int number) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out number) &&
            number >= 1 &&
            number <= MaxNumber;

        /// <summary>
        /// Разбирает имя вида AXIS.N.
        /// </summary>
        public static bool TryParseNodeName(string? title, out int number)
        {
            number = 0;

            string text = (title ?? "").Trim();
            const string prefix = "AXIS.";

            if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            return TryParseNumber(text[prefix.Length..], out number);
        }

        /// <summary>
        /// Разбирает значения оси из текста, строки или нативного формата.
        /// Разделители: перевод строки, пробел, | и ;.
        /// </summary>
        public static bool TryParseValues(
            string? text,
            out List<double> values,
            out string error)
        {
            values = new List<double>();
            error = "";

            string[] tokens = (text ?? "").Split(
                new[] { '|', ';', ' ', '\t', '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries);

            foreach (string token in tokens)
            {
                if (!double.TryParse(
                        token,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double value) ||
                    !double.IsFinite(value))
                {
                    error = $"Не число: «{token}». " +
                            "Дробная часть записывается через точку.";
                    return false;
                }

                values.Add(value);
            }

            if (values.Count < MinPoints || values.Count > MaxPoints)
            {
                error = $"Нужно от {MinPoints} до {MaxPoints} значений, " +
                        $"сейчас {values.Count}.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Собирает значения в нативную строку через |.
        /// </summary>
        public static string FormatValues(IEnumerable<double> values) =>
            string.Join("|", values.Select(FormatNumber));

        /// <summary>
        /// Показывает значения по одному в строке для редактора.
        /// </summary>
        public static string FormatForEditor(string? canonical) =>
            TryParseValues(canonical, out List<double> values, out _)
                ? string.Join(Environment.NewLine, values.Select(FormatNumber))
                : (canonical ?? "").Replace("|", Environment.NewLine);

        /// <summary>
        /// Количество точек в оси.
        /// </summary>
        public static int CountPoints(string? canonical) =>
            TryParseValues(canonical, out List<double> values, out _)
                ? values.Count
                : 0;

        /// <summary>
        /// Краткое описание оси для подписи ноды.
        /// </summary>
        public static string Describe(string? canonical) =>
            TryParseValues(canonical, out List<double> values, out _)
                ? $"Точек: {values.Count} · {FormatNumber(values[0])} … " +
                  $"{FormatNumber(values[^1])}"
                : "Таблица значений";

        /// <summary>
        /// Форматирует число без лишних нулей.
        /// </summary>
        public static string FormatNumber(double value) =>
            (value == 0 ? 0d : value)
                .ToString("0.################", CultureInfo.InvariantCulture);
    }
}
