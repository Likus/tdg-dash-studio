// ============================================================================
// GpsSignalCatalog.cs
// ============================================================================
// Справочник GPS-сигналов дисплея.
// Одна нода GPS выбирает сигнал из списка, как нода DASH.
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
    /// Описание GPS-сигнала.
    /// </summary>
    public sealed class GpsSignalInfo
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
    /// Список доступных GPS-сигналов.
    /// </summary>
    public static class GpsSignalCatalog
    {
        /// <summary>Сигнал по умолчанию для новой ноды.</summary>
        public const string DefaultSignal = "GPS_Speed";

        private static readonly GpsSignalInfo[] Items =
        {
            new() { Name = "GPS_Speed", Description = "Скорость по GPS" },
            new() { Name = "GPS_SatCount", Description = "Количество спутников GPS" },
            new() { Name = "GPS_Lon", Description = "Долгота" },
            new() { Name = "GPS_Lat", Description = "Широта" },
            new() { Name = "GPS_Heading", Description = "Курс GPS" },
            new() { Name = "GPS_Time", Description = "Время GPS" },
            new() { Name = "GPS_Date", Description = "Дата GPS" }
        };

        /// <summary>
        /// Все доступные GPS-сигналы.
        /// </summary>
        public static IReadOnlyList<GpsSignalInfo> All => Items;

        /// <summary>
        /// Имена сигналов для выпадающего списка.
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
                name.Trim(),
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
        /// Пояснение к сигналу.
        /// </summary>
        public static string GetDescription(string? name)
        {
            string normalized = Normalize(name);
            return Items.FirstOrDefault(item => item.Name == normalized)?.Description ?? "";
        }
    }
}
