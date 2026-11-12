// ============================================================================
// GateCatalog.cs
// ============================================================================
// Общие поля и разбор нод COMPARE / AND / OR / NOT / CHECK_BIT.
// 
// Автор: Likus
// 12.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Текущие привязки логической ноды.
    /// </summary>
    public sealed class GateBinding
    {
        /// <summary>Выражения входов AND/OR/NOT по порядку портов.</summary>
        public List<string> Inputs { get; } = new();

        /// <summary>Левое выражение COMPARE.</summary>
        public string? LeftExpression { get; init; }

        /// <summary>Правое выражение COMPARE.</summary>
        public string? RightExpression { get; init; }

        /// <summary>Оператор COMPARE.</summary>
        public string Operator { get; init; } = ">";

        /// <summary>Количество знаков после запятой у COMPARE.</summary>
        public int Decimals { get; init; }

        /// <summary>Номер проверяемого бита у CHECK_BIT.</summary>
        public int Bit { get; init; }

        /// <summary>Причина, по которой нода не готова к экспорту.</summary>
        public string? Error { get; init; }

        /// <summary>
        /// Все входы заданы и привязки корректны.
        /// </summary>
        public bool IsComplete => Error is null;
    }

    /// <summary>
    /// Справочник логических нод.
    /// </summary>
    public static class GateCatalog
    {
        /// <summary>Ключ поля номера ноды.</summary>
        public const string NumberKey = "number";

        /// <summary>Ключ поля количества входов AND/OR.</summary>
        public const string InputCountKey = "inputs";

        /// <summary>Ключ поля оператора COMPARE.</summary>
        public const string OperatorKey = "operator";

        /// <summary>Ключ левого значения COMPARE.</summary>
        public const string LeftValueKey = "left";

        /// <summary>Ключ правого значения COMPARE.</summary>
        public const string RightValueKey = "right";

        /// <summary>Ключ количества знаков после запятой.</summary>
        public const string DecimalsKey = "decimals";

        /// <summary>Ключ номера проверяемого бита CHECK_BIT.</summary>
        public const string BitKey = "bit";

        /// <summary>Максимальный номер ноды.</summary>
        public const int MaxNumber = 999;

        /// <summary>Минимум входов AND/OR.</summary>
        public const int MinInputs = 2;

        /// <summary>Максимум входов AND/OR.</summary>
        public const int MaxInputs = 10;

        /// <summary>Максимум знаков после запятой у COMPARE.</summary>
        public const int MaxDecimals = 6;

        /// <summary>Оператор по умолчанию.</summary>
        public const string DefaultOperator = ">";

        /// <summary>Левое значение по умолчанию.</summary>
        public const string DefaultLeftValue = "0";

        /// <summary>Правое значение по умолчанию.</summary>
        public const string DefaultRightValue = "0";

        /// <summary>Количество входов по умолчанию.</summary>
        public const int DefaultInputCount = 2;

        /// <summary>Количество знаков по умолчанию.</summary>
        public const int DefaultDecimals = 0;

        /// <summary>Минимальный номер бита CHECK_BIT.</summary>
        public const int MinBit = 0;

        /// <summary>Максимальный номер бита CHECK_BIT.</summary>
        public const int MaxBit = 31;

        /// <summary>Номер бита по умолчанию.</summary>
        public const int DefaultBit = 0;

        /// <summary>Допустимые операторы COMPARE.</summary>
        public static IReadOnlyList<string> Operators { get; } = new[] { ">", "<", "=" };

        /// <summary>
        /// Является ли тип ноды логической нодой.
        /// </summary>
        public static bool IsGateKind(LogicNodeKind kind) =>
            kind is LogicNodeKind.Compare
                or LogicNodeKind.And
                or LogicNodeKind.Or
                or LogicNodeKind.Not
                or LogicNodeKind.CheckBit;

        /// <summary>
        /// Есть ли у ноды настраиваемое количество входов.
        /// </summary>
        public static bool UsesInputCount(LogicNodeKind kind) =>
            kind is LogicNodeKind.And or LogicNodeKind.Or;

        /// <summary>
        /// Имя ноды в нативном формате.
        /// </summary>
        public static string FormatNodeName(LogicNodeKind kind, int number) => kind switch
        {
            LogicNodeKind.Compare => $"COMPARE.{number}",
            LogicNodeKind.And => $"AND.{number}",
            LogicNodeKind.Or => $"OR.{number}",
            LogicNodeKind.Not => $"NOT.{number}",
            LogicNodeKind.CheckBit => $"CHECK_BIT.{number}",
            _ => number.ToString(CultureInfo.InvariantCulture)
        };

        /// <summary>
        /// Разбирает номер ноды.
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
        /// Разбирает имя вида COMPARE.N / AND.N / OR.N / NOT.N.
        /// </summary>
        public static bool TryParseNodeName(
            LogicNodeKind kind,
            string? title,
            out int number)
        {
            number = 0;

            string text = (title ?? "").Trim();
            string prefix = kind switch
            {
                LogicNodeKind.Compare => "COMPARE.",
                LogicNodeKind.And => "AND.",
                LogicNodeKind.Or => "OR.",
                LogicNodeKind.Not => "NOT.",
                LogicNodeKind.CheckBit => "CHECK_BIT.",
                _ => ""
            };

            if (prefix.Length == 0 ||
                !text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return TryParseNumber(text[prefix.Length..], out number);
        }

        /// <summary>
        /// Приводит оператор COMPARE к одному из >, <, =.
        /// </summary>
        public static bool TryNormalizeOperator(string? value, out string normalized)
        {
            normalized = (value ?? "").Trim();

            if (Operators.Contains(normalized))
                return true;

            normalized = DefaultOperator;
            return false;
        }

        /// <summary>
        /// Разбирает количество входов AND/OR.
        /// </summary>
        public static bool TryParseInputCount(string? value, out int count) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out count) &&
            count >= MinInputs &&
            count <= MaxInputs;

        /// <summary>
        /// Разбирает количество знаков после запятой.
        /// </summary>
        public static bool TryParseDecimals(string? value, out int decimals) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out decimals) &&
            decimals >= 0 &&
            decimals <= MaxDecimals;

        /// <summary>
        /// Разбирает номер бита CHECK_BIT.
        /// </summary>
        public static bool TryParseBit(string? value, out int bit) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out bit) &&
            bit >= MinBit &&
            bit <= MaxBit;

        /// <summary>
        /// Разбирает число для операнда COMPARE.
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
        /// Форматирует число без лишних нулей.
        /// </summary>
        public static string FormatNumber(double value) =>
            (value == 0 ? 0d : value)
                .ToString("0.################", CultureInfo.InvariantCulture);

        /// <summary>
        /// Совпадают ли текущие привязки двух экземпляров.
        /// </summary>
        public static bool HaveSameBindings(GateBinding left, GateBinding right) =>
            string.Equals(
                left.LeftExpression,
                right.LeftExpression,
                StringComparison.Ordinal) &&
            string.Equals(
                left.RightExpression,
                right.RightExpression,
                StringComparison.Ordinal) &&
            left.Operator == right.Operator &&
            left.Decimals == right.Decimals &&
            left.Bit == right.Bit &&
            left.Inputs.SequenceEqual(right.Inputs);

        /// <summary>
        /// Совпадают ли настройки двух экземпляров одной логической ноды.
        /// </summary>
        public static bool HaveSameSettings(LogicNode left, LogicNode right)
        {
            foreach (var key in new[]
                     {
                         OperatorKey,
                         LeftValueKey,
                         RightValueKey,
                         DecimalsKey,
                         InputCountKey,
                         BitKey
                     })
            {
                string leftValue = left.Fields
                    .FirstOrDefault(field => field.Key == key)?.Value ?? "";
                string rightValue = right.Fields
                    .FirstOrDefault(field => field.Key == key)?.Value ?? "";

                if (!string.Equals(leftValue, rightValue, StringComparison.Ordinal))
                    return false;
            }

            return true;
        }
    }
}
