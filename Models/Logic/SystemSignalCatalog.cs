// ============================================================================
// SystemSignalCatalog.cs
// ============================================================================
// Справочник системных сигналов даты и времени дисплея.
// Эти сигналы только читаются: значение берётся из системных часов панели.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Системные сигналы даты и времени.
    /// </summary>
    public static class SystemSignalCatalog
    {
        /// <summary>Дата в формате ДД/ММ/ГГ.</summary>
        public const string Data = "DATA";

        /// <summary>Время в формате ЧЧ:ММ.</summary>
        public const string TimeHHMM = "TIME_HHMM";

        /// <summary>Время в формате ЧЧ:ММ:СС.</summary>
        public const string TimeHHMMSS = "TIME_HHMMSS";

        /// <summary>
        /// Имя сигнала для типа ноды или null, если тип не системный.
        /// </summary>
        public static string? GetName(LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.Data => Data,
            LogicNodeKind.TimeHHMM => TimeHHMM,
            LogicNodeKind.TimeHHMMSS => TimeHHMMSS,
            _ => null
        };

        /// <summary>
        /// Проверяет, является ли выражение системным сигналом.
        /// </summary>
        public static bool IsSystemSignal(string? expression) =>
            Normalize(expression) is not null;

        /// <summary>
        /// Приводит выражение к каноническому имени или возвращает null.
        /// </summary>
        public static string? Normalize(string? expression)
        {
            string value = (expression ?? "").Trim();

            if (value.Equals(Data, StringComparison.OrdinalIgnoreCase))
                return Data;

            if (value.Equals(TimeHHMM, StringComparison.OrdinalIgnoreCase))
                return TimeHHMM;

            if (value.Equals(TimeHHMMSS, StringComparison.OrdinalIgnoreCase))
                return TimeHHMMSS;

            return null;
        }
    }
}
