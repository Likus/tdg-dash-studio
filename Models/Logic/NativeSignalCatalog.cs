// ============================================================================
// NativeSignalCatalog.cs
// ============================================================================
// Сигналы панели, которые не являются DASH-переменными, но встречаются
// в ENABLE/INPUT элементов: ALARM_* и LAPTIME_*.
// 
// Автор: Likus
// 14.11.2026
// ============================================================================

using System;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Распознавание нативных сигналов панели.
    /// </summary>
    public static class NativeSignalCatalog
    {
        private const string AlarmPrefix = "ALARM_";
        private const string LaptimePrefix = "LAPTIME_";
        private const string LaptimeDotPrefix = "LAPTIME.";

        /// <summary>
        /// Сигнал аварии вида ALARM_OILP.
        /// </summary>
        public static bool IsAlarm(string? expression) =>
            HasValidSuffix(expression, AlarmPrefix);

        /// <summary>
        /// Сигнал времени круга вида LAPTIME_LAP или LAPTIME.1.
        /// </summary>
        public static bool IsLaptime(string? expression) =>
            HasValidSuffix(expression, LaptimePrefix) ||
            HasValidSuffix(expression, LaptimeDotPrefix);

        /// <summary>
        /// Приводит имя сигнала к верхнему регистру без лишних пробелов.
        /// </summary>
        public static string Normalize(string? expression) =>
            (expression ?? "").Trim().ToUpperInvariant();

        private static bool HasValidSuffix(string? expression, string prefix)
        {
            string value = (expression ?? "").Trim();

            if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                value.Length == prefix.Length)
            {
                return false;
            }

            for (int index = prefix.Length; index < value.Length; index++)
            {
                char symbol = value[index];

                if (!char.IsLetterOrDigit(symbol) && symbol != '_')
                    return false;
            }

            return true;
        }
    }
}
