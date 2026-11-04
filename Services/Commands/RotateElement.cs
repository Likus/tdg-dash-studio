// ============================================================================
// RotateElement.cs
// ============================================================================
// Отменяемая операция поворота элемента.
// Группирует весь процесс вращения в одну команду истории.
// 
// Автор: Likus
// 04.11.2026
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
        private readonly IRotatable _element;
        private readonly string _elementName;
        private readonly double _oldRotation;
        private readonly double _newRotation;

        public string Description => $"Повёрнут \"{_elementName}\"";

        /// <summary>
        /// Создаёт команду с фиксацией начального и конечного угла поворота.
        /// </summary>
        public RotateElement(Element element, double oldRotation, double newRotation)
        {
            if (element is not IRotatable rotatable)
                throw new System.ArgumentException("Элемент не поддерживает поворот.", nameof(element));

            _element = rotatable;
            _elementName = element.Name;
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