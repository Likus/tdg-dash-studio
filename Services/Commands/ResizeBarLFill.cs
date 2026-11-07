// ============================================================================
// ResizeBarLFill.cs
// ============================================================================
// Отменяемое изменение размера изображения заливки BAR_L.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Меняет размер изображения заливки BAR_L, не сдвигая его от левого
    /// верхнего угла элемента.
    /// </summary>
    public class ResizeBarLFill : IEditorCommand
    {
        private readonly BarLElement _element;
        private readonly double _oldWidth;
        private readonly double _oldHeight;
        private readonly double _newWidth;
        private readonly double _newHeight;

        public string Description => $"Изменён размер заливки у \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду изменения размера заливки BAR_L.
        /// </summary>
        public ResizeBarLFill(
            BarLElement element,
            double oldWidth,
            double oldHeight,
            double newWidth,
            double newHeight)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _oldWidth = oldWidth;
            _oldHeight = oldHeight;
            _newWidth = newWidth;
            _newHeight = newHeight;
        }

        public void Execute()
        {
            _element.FillWidth = _newWidth;
            _element.FillHeight = _newHeight;
        }

        public void Undo()
        {
            _element.FillWidth = _oldWidth;
            _element.FillHeight = _oldHeight;
        }
    }
}
