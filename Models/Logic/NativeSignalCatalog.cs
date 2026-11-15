// ============================================================================
// NativeSignalCatalog.cs
// ============================================================================
// Сигналы панели, которые не являются DASH-переменными, но встречаются
// в ENABLE/INPUT элементов: ALARM_* и LAPTIME_*.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Описание сигнала аварии панели.
    /// </summary>
    public sealed class AlarmSignalInfo
    {
        /// <summary>
        /// Имя сигнала в нативном формате.
        /// </summary>
        public string Name { get; init; } = "";

        /// <summary>
        /// Пояснение для инспектора.
        /// </summary>
        public string Description { get; init; } = "";
    }

    /// <summary>
    /// Распознавание нативных сигналов панели.
    /// </summary>
    public static class NativeSignalCatalog
    {
        private const string AlarmPrefix = "ALARM_";
        private const string LaptimePrefix = "LAPTIME_";
        private const string LaptimeDotPrefix = "LAPTIME.";

        /// <summary>Сигнал аварии по умолчанию для новой ноды.</summary>
        public const string DefaultAlarm = "ALARM_OILP";

        private static readonly AlarmSignalInfo[] AlarmItems =
        {
            new() { Name = "ALARM_OILP", Description = "Давление масла" },
            new() { Name = "ALARM_OILT", Description = "Температура масла" },
            new() { Name = "ALARM_ENGT", Description = "Температура двигателя" },
            new() { Name = "ALARM_VBAT", Description = "Напряжение АКБ" }
        };

        /// <summary>
        /// Все известные сигналы аварии.
        /// </summary>
        public static IReadOnlyList<AlarmSignalInfo> Alarms => AlarmItems;

        /// <summary>
        /// Имена сигналов аварии для выпадающего списка.
        /// </summary>
        public static IReadOnlyList<string> AlarmNames { get; } =
            AlarmItems.Select(item => item.Name).ToList();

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
        /// Проверяет, входит ли имя в справочник сигналов аварии.
        /// </summary>
        public static bool IsKnownAlarm(string? name) =>
            AlarmItems.Any(item => string.Equals(
                item.Name,
                name?.Trim(),
                StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Приводит имя к каноническому виду или возвращает значение
        /// по умолчанию, если имя не похоже на сигнал аварии.
        /// </summary>
        public static string NormalizeAlarm(string? name)
        {
            string value = (name ?? "").Trim();

            var match = AlarmItems.FirstOrDefault(item => string.Equals(
                item.Name,
                value,
                StringComparison.OrdinalIgnoreCase));

            if (match is not null)
                return match.Name;

            return IsAlarm(value) ? Normalize(value) : DefaultAlarm;
        }

        /// <summary>
        /// Пояснение к сигналу аварии.
        /// </summary>
        public static string GetAlarmDescription(string? name)
        {
            string normalized = NormalizeAlarm(name);
            return AlarmItems
                       .FirstOrDefault(item => item.Name == normalized)
                       ?.Description
                   ?? "Сигнал аварии панели";
        }

        /// <summary>
        /// Варианты для выпадающего списка. Неизвестный сигнал, пришедший
        /// из импорта, добавляется в конец, чтобы не потерять его имя.
        /// </summary>
        public static List<string> GetAlarmOptions(string? current)
        {
            var options = AlarmNames.ToList();
            string normalized = Normalize(current);

            if (!options.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                options.Add(normalized);

            return options;
        }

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
