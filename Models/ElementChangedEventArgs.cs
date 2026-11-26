// ============================================================================
// ElementChangedEventArgs.cs
// ============================================================================
// Аргументы агрегированного события изменения элемента: кто изменился
// и какое свойство. Позволяет подписчикам не слушать каждый элемент.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Изменение свойства элемента на холсте.
    /// </summary>
    public sealed class ElementChangedEventArgs : EventArgs
    {
        public ElementChangedEventArgs(Element element, string? propertyName)
        {
            Element = element ?? throw new ArgumentNullException(nameof(element));
            PropertyName = propertyName;
        }

        /// <summary>
        /// Изменившийся элемент.
        /// </summary>
        public Element Element { get; }

        /// <summary>
        /// Имя изменившегося свойства или null, если изменилось всё.
        /// </summary>
        public string? PropertyName { get; }
    }
}
