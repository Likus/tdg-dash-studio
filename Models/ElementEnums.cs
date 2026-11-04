// ============================================================================
// ElementEnums.cs
// ============================================================================
// Перечисления, специфичные для типов элементов.
// 
// Автор: Likus
// 04.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Смысл координат X/Y у элемента.
    /// </summary>
    public enum ElementAnchor
    {
        /// <summary>Левый верхний угол.</summary>
        TopLeft,

        /// <summary>Край по выравниванию текста.</summary>
        AlignmentEdge,

        /// <summary>Точка вращения внутри изображения.</summary>
        Pivot,

        /// <summary>Центр элемента.</summary>
        Center
    }

    /// <summary>
    /// Режимы заливки прямоугольника.
    /// </summary>
    public enum RectangleFillMode
    {
        Solid,
        VerticalGradient,
        HorizontalGradient
    }

    /// <summary>
    /// Выравнивание текста.
    /// </summary>
    public enum TextAlignment
    {
        Left,
        Center,
        Right
    }

    /// <summary>
    /// Ориентация баров BAR_T и BAR_L.
    /// </summary>
    public enum BarOrientation
    {
        Horizontal,
        Vertical
    }

    /// <summary>
    /// Тип баров BAR_S и шкалы TICKS.
    /// </summary>
    public enum BarType
    {
        Horizontal,
        Vertical,
        Circular
    }

    /// <summary>
    /// Предустановленный формат DIGT.
    /// </summary>
    public enum DigitFormat
    {
        Numeric,
        TimeMinutes,
        TimeSeconds,
        TimeDetailed,
        Data,
        MinSecMs
    }
}
