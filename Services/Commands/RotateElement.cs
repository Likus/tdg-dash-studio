// ============================================================================
// RotateElement.cs
// ============================================================================
// Отменяемая операция поворота элемента.
// Группирует весь процесс вращения в одну команду истории.
// 
// Автор: Likus
// 31.10.2026
// ============================================================================

using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Поворачивает элемент из старого угла в новый.
    /// Создаётся один раз при завершении drag на маркере поворота.
    /// </summary>
    public class RotateElement : IEditorCommand
    {
        private readonly Element _element;
        private readonly double _oldRotation;
        private readonly double _newRotation;

        public string Description => $"Повёрнут \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду с фиксацией начального и конечного угла поворота.
        /// </summary>
        public RotateElement(Element element, double oldRotation, double newRotation)
        {
            _element = element ?? throw new System.ArgumentNullException(nameof(element));
            _oldRotation = oldRotation;
            _newRotation = newRotation;
        }

        public void Execute()
        {
            _element.Rotation = _newRotation;
        }

        public void Undo()
        {
            _element.Rotation = _oldRotation;
        }
    }
}