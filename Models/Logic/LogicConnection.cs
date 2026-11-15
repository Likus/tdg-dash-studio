// ============================================================================
// LogicConnection.cs
// ============================================================================
// Связь между портами нод логики.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Провод от выходного порта одной ноды к входному порту другой.
    /// </summary>
    public sealed class LogicConnection
    {
        /// <summary>
        /// Уникальный идентификатор связи.
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// ID ноды-источника.
        /// </summary>
        public string SourceNodeId { get; set; } = "";

        /// <summary>
        /// ID выходного порта источника.
        /// </summary>
        public string SourcePortId { get; set; } = "";

        /// <summary>
        /// ID ноды-приёмника.
        /// </summary>
        public string TargetNodeId { get; set; } = "";

        /// <summary>
        /// ID входного порта приёмника.
        /// </summary>
        public string TargetPortId { get; set; } = "";
    }
}
