// ============================================================================
// LogicSnapshotService.cs
// ============================================================================
// Глубокое копирование состояния графа логики.
// Снимок нужен для отмены и повтора: узлы в документе — живые объекты,
// поэтому просто сохранить ссылку на LogicGraphDocument нельзя.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Text.Json;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Создаёт независимые копии документа логики.
    /// </summary>
    public static class LogicSnapshotService
    {
        /// <summary>
        /// Копирует граф через JSON-сериализацию.
        /// </summary>
        public static LogicGraphDocument Clone(LogicGraphDocument document)
        {
            if (document is null)
                throw new ArgumentNullException(nameof(document));

            string json = JsonSerializer.Serialize(document);

            return JsonSerializer.Deserialize<LogicGraphDocument>(json)
                   ?? new LogicGraphDocument();
        }
    }
}
