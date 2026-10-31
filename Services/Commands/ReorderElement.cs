// ============================================================================
// ReorderElement.cs
// ============================================================================
// Отменяемая операция изменения порядка отрисовки элемента (Z-order).
// Использует существующие методы EditorState для Execute.
// 
// Автор: Likus
// 31.10.2026
// ============================================================================

using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Перемещает элемент вверх или вниз в списке отрисовки.
    /// Execute вызывает EditorState.MoveElementUp/Down, Undo возвращает на исходную позицию.
    /// </summary>
    public class ReorderElement : IEditorCommand
    {
        private readonly EditorState _editor;
        private readonly Element _element;
        private readonly int _oldIndex;
        private readonly bool _moveUp; // true = вверх, false = вниз

        public string Description => $"Изменён порядок \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду перемещения.
        /// </summary>
        /// <param name="editor">Состояние редактора.</param>
        /// <param name="element">Элемент для перемещения.</param>
        /// <param name="oldIndex">Индекс до перемещения (для Undo).</param>
        /// <param name="moveUp">Направление: true = вверх, false = вниз.</param>
        public ReorderElement(EditorState editor, Element element, int oldIndex, bool moveUp)
        {
            _editor = editor ?? throw new System.ArgumentNullException(nameof(editor));
            _element = element ?? throw new System.ArgumentNullException(nameof(element));
            _oldIndex = oldIndex;
            _moveUp = moveUp;
        }

        public void Execute()
        {
            if (_moveUp)
                _editor.MoveElementUp(_element);
            else
                _editor.MoveElementDown(_element);
        }

        public void Undo()
        {
            _editor.MoveElementToIndex(_element, _oldIndex);
        }
    }
}