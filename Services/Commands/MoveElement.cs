// ============================================================================
// MoveElement.cs
// ============================================================================
// Отменяемая операция перемещения элемента.
// Группирует весь drag-процесс в одну команду истории.
// 
// Автор: Likus
// 29.10.2026
// ============================================================================

using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Перемещает элемент из старых координат в новые.
    /// Создаётся один раз при завершении drag-and-drop.
    /// </summary>
    public class MoveElement : IEditorCommand
    {
        private readonly Element _element;
        private readonly double _oldX;
        private readonly double _oldY;
        private readonly double _newX;
        private readonly double _newY;

        public string Description => $"Перемещён \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду перемещения с фиксацией начального и конечного состояния.
        /// </summary>
        public MoveElement(Element element, double oldX, double oldY, double newX, double newY)
        {
            _element = element ?? throw new System.ArgumentNullException(nameof(element));
            _oldX = oldX;
            _oldY = oldY;
            _newX = newX;
            _newY = newY;
        }

        public void Execute()
        {
            _element.X = _newX;
            _element.Y = _newY;
        }

        public void Undo()
        {
            _element.X = _oldX;
            _element.Y = _oldY;
        }
    }
}