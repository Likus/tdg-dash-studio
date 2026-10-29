// ============================================================================
// DeleteElement.cs
// ============================================================================
// Отменяемая операция удаления элемента с холста.
// 
// Автор: Likus
// 29.10.2026
// ============================================================================

using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Удаляет элемент из коллекции редактора. Undo возвращает его обратно.
    /// </summary>
    public class DeleteElement : IEditorCommand
    {
        private readonly EditorState _editor;
        private readonly Element _element;

        public string Description => $"Удалён \"{_element.Name}\"";

        public DeleteElement(EditorState editor, Element element)
        {
            _editor = editor ?? throw new System.ArgumentNullException(nameof(editor));
            _element = element ?? throw new System.ArgumentNullException(nameof(element));
        }

        public void Execute()
        {
            _editor.RemoveElement(_element);
        }

        public void Undo()
        {
            if (!_editor.Elements.Contains(_element))
                _editor.AddElement(_element);
        }
    }
}