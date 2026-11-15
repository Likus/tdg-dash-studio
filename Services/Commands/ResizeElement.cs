// ============================================================================
// ResizeElement.cs
// ============================================================================
// Отменяемая операция изменения размеров элемента.
// Группирует весь процесс resize в одну команду истории.
// 
// Автор: Likus
// 07.11.2026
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
        private readonly IPivotElement? _pivotElement;
        private readonly double _oldXc;
        private readonly double _oldYc;
        private readonly double _newXc;
        private readonly double _newYc;
        private readonly bool _setPivot;

        public string Description => $"Изменён размер \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду изменения размера с фиксацией начального и конечного состояния.
        /// </summary>
        public ResizeElement(Element element, 
            double oldX, double oldY, double oldWidth, double oldHeight,
            double newX, double newY, double newWidth, double newHeight,
            double? oldXc = null, double? oldYc = null,
            double? newXc = null, double? newYc = null)
        {
            _element = element ?? throw new System.ArgumentNullException(nameof(element));
            _oldX = oldX; _oldY = oldY; _oldWidth = oldWidth; _oldHeight = oldHeight;
            _newX = newX; _newY = newY; _newWidth = newWidth; _newHeight = newHeight;

            _pivotElement = element as IPivotElement;
            _setPivot = _pivotElement is not null &&
                        oldXc.HasValue &&
                        oldYc.HasValue &&
                        newXc.HasValue &&
                        newYc.HasValue;

            _oldXc = oldXc ?? 0;
            _oldYc = oldYc ?? 0;
            _newXc = newXc ?? 0;
            _newYc = newYc ?? 0;
        }

        public void Execute()
        {
            _element.X = _newX;
            _element.Y = _newY;
            _element.Width = _newWidth;
            _element.Height = _newHeight;

            if (_setPivot && _pivotElement is not null)
            {
                _pivotElement.Xc = _newXc;
                _pivotElement.Yc = _newYc;
            }
        }

        public void Undo()
        {
            _element.X = _oldX;
            _element.Y = _oldY;
            _element.Width = _oldWidth;
            _element.Height = _oldHeight;

            if (_setPivot && _pivotElement is not null)
            {
                _pivotElement.Xc = _oldXc;
                _pivotElement.Yc = _oldYc;
            }
        }
    }
}