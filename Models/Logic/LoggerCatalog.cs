// ============================================================================
// LoggerCatalog.cs
// ============================================================================
// Справочник служебных нод логгера:
// LOGGER_SETUP (включение) и LOGGER_ITEM (записываемый параметр).
// 
// Автор: Likus
// 14.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Поля и проверки нод логгера.
    /// </summary>
    public static class LoggerCatalog
    {
        /// <summary>Ключ имени параметра.</summary>
        public const string NameKey = "name";

        /// <summary>Ключ единицы измерения.</summary>
        public const string UnitKey = "unit";

        /// <summary>Ключ частоты записи.</summary>
        public const string RateKey = "rate";

        /// <summary>Ключ типа данных.</summary>
        public const string DataTypeKey = "data_type";

        /// <summary>Ключ количества знаков после запятой.</summary>
        public const string DecimalKey = "decimal";

        /// <summary>Ключ минимального значения.</summary>
        public const string MinKey = "min";

        /// <summary>Ключ максимального значения.</summary>
        public const string MaxKey = "max";

        /// <summary>Имя ноды включения логгера.</summary>
        public const string SetupTitle = "LOGGER_SETUP";

        /// <summary>Имя ноды параметра логгера.</summary>
        public const string ItemTitle = "LOGGER_ITEM";

        /// <summary>Имя параметра по умолчанию.</summary>
        public const string DefaultName = "Signal";

        /// <summary>Единица измерения по умолчанию.</summary>
        public const string DefaultUnit = "";

        /// <summary>Частота записи по умолчанию.</summary>
        public const int DefaultRate = 20;

        /// <summary>Тип данных по умолчанию.</summary>
        public const string DefaultDataType = "U16";

        /// <summary>Количество знаков по умолчанию.</summary>
        public const int DefaultDecimal = 0;

        /// <summary>Минимум по умолчанию.</summary>
        public const double DefaultMin = -32767;

        /// <summary>Максимум по умолчанию.</summary>
        public const double DefaultMax = 32767;

        /// <summary>Максимальное количество знаков после запятой.</summary>
        public const int MaxDecimal = 6;

        /// <summary>Допустимые частоты записи в герцах.</summary>
        public static IReadOnlyList<int> Rates { get; } =
            new[] { 1, 2, 5, 10, 20, 25, 50, 100 };

        /// <summary>Допустимые типы данных.</summary>
        public static IReadOnlyList<string> DataTypes { get; } =
            new[] { "U8", "S8", "U16", "S16", "U32", "S32" };

        /// <summary>
        /// Является ли тип ноды частью логгера.
        /// </summary>
        public static bool IsLoggerKind(LogicNodeKind kind) =>
            kind is LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem;

        /// <summary>
        /// Разбирает частоту записи.
        /// </summary>
        public static bool TryParseRate(string? value, out int rate) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out rate) &&
            Rates.Contains(rate);

        /// <summary>
        /// Разбирает количество знаков после запятой.
        /// </summary>
        public static bool TryParseDecimal(string? value, out int decimals) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out decimals) &&
            decimals >= 0 &&
            decimals <= MaxDecimal;

        /// <summary>
        /// Разбирает число MIN/MAX.
        /// </summary>
        public static bool TryParseValue(string? value, out double number)
        {
            bool parsed = double.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out number);

            return parsed && double.IsFinite(number);
        }

        /// <summary>
        /// Приводит тип данных к одному из допустимых значений.
        /// </summary>
        public static string NormalizeDataType(string? value)
        {
            string normalized = (value ?? "").Trim().ToUpperInvariant();

            return DataTypes.Contains(normalized)
                ? normalized
                : DefaultDataType;
        }

        /// <summary>
        /// Форматирует число без лишних нулей.
        /// </summary>
        public static string FormatNumber(double value) =>
            (value == 0 ? 0d : value)
                .ToString("0.################", CultureInfo.InvariantCulture);
    }
}
