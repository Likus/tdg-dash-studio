// ============================================================================
// DashSignalCatalog.cs
// ============================================================================
// Справочник системных переменных дисплея DASH_*.
// Переменные общие: все экземпляры одной ноды читают и пишут одно значение.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Описание системной переменной дисплея.
    /// </summary>
    public sealed class DashSignalInfo
    {
        /// <summary>
        /// Имя переменной в нативном формате.
        /// </summary>
        public string Name { get; init; } = "";

        /// <summary>
        /// Пояснение для инспектора.
        /// </summary>
        public string Description { get; init; } = "";
    }

    /// <summary>
    /// Список доступных нод DASH_*.
    /// </summary>
    public static class DashSignalCatalog
    {
        /// <summary>Переменная по умолчанию для новой ноды.</summary>
        public const string DefaultSignal = "DASH_RPM";

        private static readonly DashSignalInfo[] Items =
        {
            new() { Name = "DASH_RPM", Description = "Обороты двигателя" },
            new() { Name = "DASH_AIRT", Description = "Температура воздуха" },
            new() { Name = "DASH_SPEED", Description = "Скорость" },
            new() { Name = "DASH_AFR", Description = "Состав смеси AFR" },
            new() { Name = "DASH_FUELL", Description = "Уровень топлива" },
            new() { Name = "DASH_MAP", Description = "Давление MAP" },
            new() { Name = "DASH_GEAR", Description = "Передача" },
            new() { Name = "DASH_ENGT", Description = "Температура двигателя" },
            new() { Name = "DASH_OILP", Description = "Давление масла" },
            new() { Name = "DASH_OILT", Description = "Температура масла" },
            new() { Name = "DASH_FUELP", Description = "Давление топлива" },
            new() { Name = "DASH_M/H", Description = "Системная переменная M/H" },
            new() { Name = "DASH_ODO", Description = "Одометр" }
        };

        /// <summary>
        /// Все доступные переменные.
        /// </summary>
        public static IReadOnlyList<DashSignalInfo> All => Items;

        /// <summary>
        /// Имена переменных для выпадающего списка.
        /// </summary>
        public static IReadOnlyList<string> Names { get; } =
            Items.Select(item => item.Name).ToList();

        /// <summary>
        /// Проверяет, входит ли имя в справочник.
        /// </summary>
        public static bool IsKnown(string? name) =>
            !string.IsNullOrWhiteSpace(name) &&
            Items.Any(item => string.Equals(
                item.Name,
                name,
                StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Приводит имя к каноническому виду или возвращает значение по умолчанию.
        /// </summary>
        public static string Normalize(string? name)
        {
            var match = Items.FirstOrDefault(item => string.Equals(
                item.Name,
                name?.Trim(),
                StringComparison.OrdinalIgnoreCase));

            return match?.Name ?? DefaultSignal;
        }

        /// <summary>
        /// Пояснение к переменной.
        /// </summary>
        public static string GetDescription(string? name)
        {
            string normalized = Normalize(name);
            return Items.FirstOrDefault(item => item.Name == normalized)?.Description ?? "";
        }
    }
}
