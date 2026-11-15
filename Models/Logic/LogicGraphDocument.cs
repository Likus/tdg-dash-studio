// ============================================================================
// LogicGraphDocument.cs
// ============================================================================
// Сериализуемое состояние графа логики.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System.Collections.Generic;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Граф логики в файле проекта.
    /// </summary>
    public sealed class LogicGraphDocument
    {
        /// <summary>
        /// Промежуточные ноды. Фиксированные входы и выходы элементов
        /// восстанавливаются автоматически.
        /// </summary>
        public List<LogicNode> Nodes { get; set; } = new();

        /// <summary>
        /// Связи между нодами.
        /// </summary>
        public List<LogicConnection> Connections { get; set; } = new();

        /// <summary>
        /// Элементы, для которых граф уже был инициализирован.
        /// Нужно, чтобы удалённые пользователем связи не создавались заново.
        /// </summary>
        public List<string> ElementIds { get; set; } = new();
    }
}
