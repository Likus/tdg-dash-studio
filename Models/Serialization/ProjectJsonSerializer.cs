// ============================================================================
// ProjectJsonSerializer.cs
// ============================================================================
// Единая точка сериализации project.json: полиморфные элементы,
// отступы и изоляция битых элементов при загрузке.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Text.Json;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Models.Serialization
{
    /// <summary>
    /// Читает и пишет документ проекта в JSON.
    /// </summary>
    public static class ProjectJsonSerializer
    {
        /// <summary>
        /// Сериализует документ проекта.
        /// </summary>
        public static string Serialize(ProjectDocument document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            return JsonSerializer.Serialize(document, CreateOptions());
        }

        /// <summary>
        /// Читает документ проекта. Битые элементы не прерывают загрузку:
        /// они пропускаются, а причины добавляются в <paramref name="diagnostics"/>.
        /// </summary>
        public static ProjectDocument? Deserialize(
            string json,
            ICollection<string>? diagnostics = null)
        {
            if (json == null)
                throw new ArgumentNullException(nameof(json));

            var options = CreateOptions((index, message) =>
                diagnostics?.Add($"#{index + 1}: {message}"));

            return JsonSerializer.Deserialize<ProjectDocument>(json, options);
        }

        private static JsonSerializerOptions CreateOptions(
            Action<int, string>? onElementSkipped = null) => new()
        {
            WriteIndented = true,
            Converters =
            {
                onElementSkipped is null
                    ? new ElementListJsonConverter()
                    : new ElementListJsonConverter(onElementSkipped)
            }
        };
    }
}
