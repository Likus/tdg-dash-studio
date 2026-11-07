// ============================================================================
// MoveArrowPivot.cs
// ============================================================================
// Отменяемое перемещение точки вращения ARROW внутри изображения.
// Картинка остаётся на месте: X/Y и XC/YC меняются согласованно.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Переносит точку вращения стрелки, не сдвигая изображение на холсте.
    /// </summary>
    public class MoveArrowPivot : IEditorCommand
    {
        private readonly ArrowElement _element;
        private readonly double _oldX;
        private readonly double _oldY;
        private readonly double _oldXc;
        private readonly double _oldYc;
        private readonly double _newX;
        private readonly double _newY;
        private readonly double _newXc;
        private readonly double _newYc;

        public string Description => $"Перемещена точка вращения у \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду переноса точки вращения.
        /// </summary>
        public MoveArrowPivot(
            ArrowElement element,
            double oldX,
            double oldY,
            double oldXc,
            double oldYc,
            double newX,
            double newY,
            double newXc,
            double newYc)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _oldX = oldX;
            _oldY = oldY;
            _oldXc = oldXc;
            _oldYc = oldYc;
            _newX = newX;
            _newY = newY;
            _newXc = newXc;
            _newYc = newYc;
        }

        public void Execute()
        {
            _element.Xc = _newXc;
            _element.Yc = _newYc;
            _element.X = _newX;
            _element.Y = _newY;
        }

        public void Undo()
        {
            _element.Xc = _oldXc;
            _element.Yc = _oldYc;
            _element.X = _oldX;
            _element.Y = _oldY;
        }
    }
}
