// ============================================================================
// ElementTypeInfo.cs
// ============================================================================
// Иконки типов элементов для списков и палитр.
// Единственный источник emoji-обозначений: используется реестром типов
// и моделью элемента, чтобы список элементов и палитра совпадали.
// 
// Автор: Likus
// 14.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Иконки типов элементов.
    /// </summary>
    public static class ElementTypeInfo
    {
        private const string DefaultIcon = "?";

        /// <summary>
        /// Возвращает emoji-иконку для типа элемента.
        /// </summary>
        public static string GetIcon(ElementType type) => type switch
        {
            ElementType.Rectangle => "🟧",
            ElementType.Text => "🔤",
            ElementType.Image => "🖼️",
            ElementType.Pictogram => "🎨",
            ElementType.Arrow => "➡️",
            ElementType.BarT => "▬",
            ElementType.BarL => "☰",
            ElementType.BarS => "◔",
            ElementType.Digit => "🔢",
            ElementType.Ticks => "📏",
            _ => DefaultIcon
        };
    }
}
