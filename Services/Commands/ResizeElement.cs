// ============================================================================
// ResizeElement.cs
// ============================================================================
// Отменяемая операция изменения размеров элемента.
// Группирует весь процесс resize в одну команду истории.
// 
// Автор: Likus
// 31.10.2026
// ============================================================================

using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Изменяет размеры элемента из старых значений в новые.
    /// Создаётся один раз при завершении drag на маркере размера.
    /// </summary>
    public class ResizeElement : IEditorCommand
    {
        private readonly Element _element;
        private readonly double _oldX;
        private readonly double _oldY;
        private readonly double _oldWidth;
        private readonly double _oldHeight;
        private readonly double _newX;
        private readonly double _newY;
        private readonly double _newWidth;
        private readonly double _newHeight;

        public string Description => $"Изменён размер \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду изменения размера с фиксацией начального и конечного состояния.
        /// </summary>
        public ResizeElement(Element element, 
            double oldX, double oldY, double oldWidth, double oldHeight,
            double newX, double newY, double newWidth, double newHeight)
        {
            _element = element ?? throw new System.ArgumentNullException(nameof(element));
            _oldX = oldX; _oldY = oldY; _oldWidth = oldWidth; _oldHeight = oldHeight;
            _newX = newX; _newY = newY; _newWidth = newWidth; _newHeight = newHeight;
        }

        public void Execute()
        {
            _element.X = _newX;
            _element.Y = _newY;
            _element.Width = _newWidth;
            _element.Height = _newHeight;
        }

        public void Undo()
        {
            _element.X = _oldX;
            _element.Y = _oldY;
            _element.Width = _oldWidth;
            _element.Height = _oldHeight;
        }
    }
}