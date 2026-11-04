// ============================================================================
// ElementTypeDescriptor.cs
// ============================================================================
// Дескриптор типа элемента: метаданные для создания и отображения.
// 
// Автор: Likus
// 04.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Дескриптор типа элемента: метаданные для создания и отображения.
    /// </summary>
    public class ElementTypeDescriptor
    {
        public ElementType Type { get; init; }
        public string DisplayName { get; init; } = "Неизвестный";
        public string Icon { get; init; } = "?";
        public bool IsImplemented { get; init; }
        public double DefaultWidth { get; init; } = 100;
        public double DefaultHeight { get; init; } = 100;
        
        public bool RequiresImage { get; init; }
        public bool RequiresColor { get; init; }
        public bool RequiresFont { get; init; }

        /// <summary>
        /// Допустимая политика поворота для этого типа.
        /// </summary>
        public RotationPolicy RotationPolicy { get; init; } = RotationPolicy.None;
    }
}