// ============================================================================
// LogicPort.cs
// ============================================================================
// Порт ноды логики.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Входной или выходной порт ноды.
    /// </summary>
    public sealed class LogicPort
    {
        /// <summary>
        /// Идентификатор порта внутри ноды.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Подпись порта.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Тип значения порта.
        /// </summary>
        public LogicValueType ValueType { get; set; } = LogicValueType.Any;
    }
}
