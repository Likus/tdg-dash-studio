// ============================================================================
// LogicNode.cs
// ============================================================================
// Нода графа логики.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Нода графа логики. Может иметь входы, выходы и редактируемые поля.
    /// </summary>
    public sealed class LogicNode
    {
        /// <summary>
        /// Уникальный идентификатор ноды.
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Тип ноды.
        /// </summary>
        public LogicNodeKind Kind { get; set; }

        /// <summary>
        /// Заголовок ноды.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Имя ноды для человека. Пустая строка — имя вычисляется
        /// автоматически по типу и настройкам ноды.
        /// </summary>
        public string DisplayName { get; set; } = "";

        /// <summary>
        /// Координата X на холсте.
        /// </summary>
        public double X { get; set; }

        /// <summary>
        /// Координата Y на холсте.
        /// </summary>
        public double Y { get; set; }

        /// <summary>
        /// Позиция задана пользователем: автоматическая раскладка
        /// не должна возвращать ноду к приёмнику.
        /// </summary>
        public bool HasManualPosition { get; set; }

        /// <summary>
        /// Фиксированная нода: входная или выходная нода элемента.
        /// </summary>
        public bool IsFixed { get; set; }

        /// <summary>
        /// ID элемента для выходной ноды.
        /// </summary>
        public string? ElementId { get; set; }

        /// <summary>
        /// Входные порты.
        /// </summary>
        public List<LogicPort> Inputs { get; set; } = new();

        /// <summary>
        /// Выходные порты.
        /// </summary>
        public List<LogicPort> Outputs { get; set; } = new();

        /// <summary>
        /// Редактируемые поля.
        /// </summary>
        public List<LogicField> Fields { get; set; } = new();

        /// <summary>
        /// Первый входной порт.
        /// </summary>
        [JsonIgnore]
        public LogicPort? FirstInput => Inputs.FirstOrDefault();

        /// <summary>
        /// Первый выходной порт.
        /// </summary>
        [JsonIgnore]
        public LogicPort? FirstOutput => Outputs.FirstOrDefault();
    }
}
