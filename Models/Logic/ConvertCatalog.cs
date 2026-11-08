// ============================================================================
// ConvertCatalog.cs
// ============================================================================
// Нода CONVERT: имя, номер и разбор текущих привязок INPUT/AXIS_X/AXIS_Y.
// 
// Автор: Likus
// 08.11.2026
// ============================================================================

using System;
using System.Globalization;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Текущие привязки ноды CONVERT.
    /// </summary>
    public sealed class ConvertBinding
    {
        /// <summary>Выражение входного сигнала.</summary>
        public string? InputExpression { get; init; }

        /// <summary>Номер оси AXIS_X.</summary>
        public int? AxisXNumber { get; init; }

        /// <summary>Номер оси AXIS_Y.</summary>
        public int? AxisYNumber { get; init; }

        /// <summary>Количество точек оси AXIS_X.</summary>
        public int AxisXPoints { get; init; }

        /// <summary>Количество точек оси AXIS_Y.</summary>
        public int AxisYPoints { get; init; }

        /// <summary>Причина, по которой нода не готова к экспорту.</summary>
        public string? Error { get; init; }

        /// <summary>
        /// Все входы подключены и оси согласованы.
        /// </summary>
        public bool IsComplete =>
            InputExpression is not null &&
            AxisXNumber.HasValue &&
            AxisYNumber.HasValue &&
            Error is null;
    }

    /// <summary>
    /// Справочник ноды CONVERT.
    /// </summary>
    public static class ConvertCatalog
    {
        /// <summary>Ключ поля номера CONVERT.</summary>
        public const string NumberKey = "number";

        /// <summary>Максимальный номер CONVERT.</summary>
        public const int MaxNumber = 999;

        /// <summary>
        /// Имя ноды в нативном формате.
        /// </summary>
        public static string FormatNodeName(int number) => $"CONVERT.{number}";

        /// <summary>
        /// Разбирает номер CONVERT.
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
        /// Разбирает имя вида CONVERT.N.
        /// </summary>
        public static bool TryParseNodeName(string? title, out int number)
        {
            number = 0;

            string text = (title ?? "").Trim();
            const string prefix = "CONVERT.";

            if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            return TryParseNumber(text[prefix.Length..], out number);
        }

        /// <summary>
        /// Совпадают ли привязки двух экземпляров CONVERT.
        /// </summary>
        public static bool HaveSameBindings(ConvertBinding left, ConvertBinding right) =>
            string.Equals(
                left.InputExpression,
                right.InputExpression,
                StringComparison.Ordinal) &&
            left.AxisXNumber == right.AxisXNumber &&
            left.AxisYNumber == right.AxisYNumber &&
            left.AxisXPoints == right.AxisXPoints &&
            left.AxisYPoints == right.AxisYPoints;
    }
}
