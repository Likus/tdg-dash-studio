// ============================================================================
// AddElement.cs
// ============================================================================
// Отменяемая операция добавления элемента на холст.
// 
// Автор: Likus
// 29.10.2026
// ============================================================================

using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Добавляет элемент в коллекцию редактора. Undo удаляет его обратно.
    /// </summary>
    public class AddElement : IEditorCommand
    {
        private readonly EditorState _editor;
        private readonly Element _element;

        public string Description => $"Добавлен \"{_element.Name}\"";

        public AddElement(EditorState editor, Element element)
        {
            _editor = editor ?? throw new System.ArgumentNullException(nameof(editor));
            _element = element ?? throw new System.ArgumentNullException(nameof(element));
        }

        public void Execute()
        {
            if (!_editor.Elements.Contains(_element))
                _editor.AddElement(_element);
        }

        public void Undo()
        {
            _editor.RemoveElement(_element);
        }
    }
}