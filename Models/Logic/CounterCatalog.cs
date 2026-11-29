// ============================================================================
// CounterCatalog.cs
// ============================================================================
// Поля, значения и формат ноды COUNTER.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Настройки ноды COUNTER.
    /// </summary>
    public static class CounterCatalog
    {
        /// <summary>Заголовок команды.</summary>
        public const string Title = "COUNTER";

        /// <summary>Ключ номера ноды.</summary>
        public const string NumberKey = "number";

        /// <summary>Ключ начального значения.</summary>
        public const string DefaultKey = "def";

        /// <summary>Ключ минимума.</summary>
        public const string MinKey = "min";

        /// <summary>Ключ максимума.</summary>
        public const string MaxKey = "max";

        /// <summary>Ключ режима счёта.</summary>
        public const string TypeKey = "type";

        /// <summary>Ключ сохранения значения.</summary>
        public const string RememberKey = "remember";

        /// <summary>Начальное значение по умолчанию.</summary>
        public const int DefaultValue = 0;

        /// <summary>Минимум по умолчанию.</summary>
        public const int DefaultMin = 0;

        /// <summary>Максимум по умолчанию.</summary>
        public const int DefaultMax = 9999;

        /// <summary>Режим переполнения.</summary>
        public const string TypeOverflow = "OVER";

        /// <summary>Режим ограничения.</summary>
        public const string TypeLimit = "LIMIT";

        /// <summary>Режим по умолчанию.</summary>
        public const string DefaultType = TypeOverflow;

        /// <summary>Минимальный номер ноды.</summary>
        public const int MinNumber = 1;

        /// <summary>Максимальный номер ноды.</summary>
        public const int MaxNumber = 999;

        /// <summary>Доступные режимы счёта.</summary>
        public static IReadOnlyList<string> Types { get; } =
            new[] { TypeOverflow, TypeLimit };

        /// <summary>
        /// Является ли тип нодой счётчика.
        /// </summary>
        public static bool IsCounterKind(LogicNodeKind kind) =>
            kind == LogicNodeKind.Counter;

        /// <summary>
        /// Формирует имя ноды: COUNTER.N.
        /// </summary>
        public static string FormatNodeName(int number) =>
            $"{Title}.{number.ToString(CultureInfo.InvariantCulture)}";

        /// <summary>
        /// Разбирает имя ноды COUNTER.N.
        /// </summary>
        public static bool TryParseNodeName(string? command, out int number)
        {
            number = 0;
            string value = (command ?? "").Trim();

            if (!value.StartsWith(Title + ".", StringComparison.OrdinalIgnoreCase))
                return false;

            string tail = value[(Title.Length + 1)..];

            return TryParseNumber(tail, out number);
        }

        /// <summary>
        /// Проверяет номер ноды.
        /// </summary>
        public static bool TryParseNumber(string? value, out int number) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out number) &&
            number >= MinNumber &&
            number <= MaxNumber;

        /// <summary>
        /// Значение поля по ключу или значение по умолчанию.
        /// </summary>
        public static string GetValue(LogicNode node, string key, string fallback)
        {
            var field = node.Fields.Find(item => item.Key == key);
            return string.IsNullOrWhiteSpace(field?.Value) ? fallback : field.Value.Trim();
        }

        /// <summary>
        /// Целое значение поля.
        /// </summary>
        public static int GetInt(LogicNode node, string key, int fallback) =>
            TryParseInt(GetValue(node, key, ""), out int value) ? value : fallback;

        /// <summary>
        /// Проверяет целое значение счётчика.
        /// </summary>
        public static bool TryParseInt(string? value, out int number) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out number);

        /// <summary>
        /// Приводит режим к OVER/LIMIT.
        /// </summary>
        public static bool TryNormalizeType(string? value, out string normalized)
        {
            normalized = TypeOverflow;
            string text = (value ?? "").Trim().ToUpperInvariant();

            if (text == TypeOverflow)
                return true;

            if (text == TypeLimit)
            {
                normalized = TypeLimit;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Режим счёта ноды.
        /// </summary>
        public static string GetType(LogicNode node) =>
            TryNormalizeType(
                GetValue(node, TypeKey, DefaultType),
                out string normalized)
                ? normalized
                : DefaultType;

        /// <summary>
        /// Флаг сохранения значения.
        /// </summary>
        public static bool GetRemember(LogicNode node) =>
            GetValue(node, RememberKey, "0") is "1" or "true" or "True";

        /// <summary>
        /// Проверяет, что MIN не больше MAX.
        /// </summary>
        public static bool HasValidRange(LogicNode node) =>
            GetInt(node, MinKey, DefaultMin) <= GetInt(node, MaxKey, DefaultMax);

        /// <summary>
        /// Все режимы одной строкой для подсказок.
        /// </summary>
        public static string DescribeType(LogicNode node) =>
            GetType(node) == TypeLimit
                ? "LIMIT — остановка на границах"
                : "OVER — переполнение по кругу";

        /// <summary>
        /// Поля, которые должны быть целыми числами.
        /// </summary>
        public static IReadOnlyList<string> NumericKeys { get; } =
            new[] { DefaultKey, MinKey, MaxKey };

        /// <summary>
        /// Является ли поле числовым.
        /// </summary>
        public static bool IsNumericKey(string key) =>
            NumericKeys.Contains(key, StringComparer.Ordinal);
    }
}
