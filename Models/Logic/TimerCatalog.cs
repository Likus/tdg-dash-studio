// ============================================================================
// TimerCatalog.cs
// ============================================================================
// Поля, значения и формат ноды TIM.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Globalization;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Настройки ноды TIM: номер, HI и LO.
    /// </summary>
    public static class TimerCatalog
    {
        /// <summary>Заголовок команды.</summary>
        public const string Title = "TIM";

        /// <summary>Ключ номера ноды.</summary>
        public const string NumberKey = "number";

        /// <summary>Ключ верхней длительности.</summary>
        public const string HighKey = "hi";

        /// <summary>Ключ нижней длительности.</summary>
        public const string LowKey = "lo";

        /// <summary>Длительность по умолчанию для HI.</summary>
        public const string DefaultHigh = "1000";

        /// <summary>Длительность по умолчанию для LO.</summary>
        public const string DefaultLow = "500";

        /// <summary>Минимальный номер ноды.</summary>
        public const int MinNumber = 1;

        /// <summary>Максимальный номер ноды.</summary>
        public const int MaxNumber = 999;

        /// <summary>Максимальная длительность в миллисекундах.</summary>
        public const int MaxDuration = 3600000;

        /// <summary>
        /// Является ли тип нодой таймера.
        /// </summary>
        public static bool IsTimerKind(LogicNodeKind kind) =>
            kind == LogicNodeKind.Timer;

        /// <summary>
        /// Формирует имя ноды: TIM.N.
        /// </summary>
        public static string FormatNodeName(int number) =>
            $"{Title}.{number.ToString(CultureInfo.InvariantCulture)}";

        /// <summary>
        /// Разбирает имя ноды TIM.N.
        /// </summary>
        public static bool TryParseNodeName(string? command, out int number)
        {
            number = 0;
            string value = (command ?? "").Trim();

            if (!value.StartsWith(Title + ".", StringComparison.OrdinalIgnoreCase))
                return false;

            string tail = value[(Title.Length + 1)..];

            return int.TryParse(
                       tail,
                       NumberStyles.Integer,
                       CultureInfo.InvariantCulture,
                       out number) &&
                   number >= MinNumber &&
                   number <= MaxNumber;
        }

        /// <summary>
        /// Значение поля по ключу или значение по умолчанию.
        /// </summary>
        public static string GetValue(LogicNode node, string key, string fallback)
        {
            var field = node.Fields.Find(item => item.Key == key);
            return string.IsNullOrWhiteSpace(field?.Value) ? fallback : field.Value.Trim();
        }

        /// <summary>
        /// Приводит HI/LO к виду, который понимает панель:
        /// R или целое число миллисекунд.
        /// </summary>
        public static bool TryNormalizeDuration(
            string? value,
            out string normalized)
        {
            normalized = "";
            string text = (value ?? "").Trim();

            if (text.Length == 0)
                return false;

            if (string.Equals(text, "R", StringComparison.OrdinalIgnoreCase))
            {
                normalized = "R";
                return true;
            }

            if (!int.TryParse(
                    text,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int duration) ||
                duration < 0 ||
                duration > MaxDuration)
            {
                return false;
            }

            normalized = duration.ToString(CultureInfo.InvariantCulture);
            return true;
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
    }
}
