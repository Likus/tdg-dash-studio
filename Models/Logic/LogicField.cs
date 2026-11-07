// ============================================================================
// LogicField.cs
// ============================================================================
// Редактируемое поле ноды логики.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Поле ноды: число, флаг, строка, выбор из списка и т.п.
    /// Значение хранится строкой, чтобы формат проекта оставался простым.
    /// </summary>
    public sealed class LogicField
    {
        /// <summary>
        /// Ключ поля внутри ноды.
        /// </summary>
        public string Key { get; set; } = "";

        /// <summary>
        /// Подпись поля в инспекторе.
        /// </summary>
        public string Label { get; set; } = "";

        /// <summary>
        /// Тип редактора поля.
        /// </summary>
        public LogicFieldType FieldType { get; set; }

        /// <summary>
        /// Текущее значение.
        /// </summary>
        public string Value { get; set; } = "";

        /// <summary>
        /// Варианты для поля типа Enum.
        /// </summary>
        public List<string> Options { get; set; } = new();

        /// <summary>
        /// Логическое значение поля.
        /// Не сохраняется в проект: это вычисляемое представление Value.
        /// </summary>
        [JsonIgnore]
        public bool BoolValue
        {
            get => Value == "1" ||
                   string.Equals(Value, "true", System.StringComparison.OrdinalIgnoreCase);
            set => Value = value ? "1" : "0";
        }
    }
}
