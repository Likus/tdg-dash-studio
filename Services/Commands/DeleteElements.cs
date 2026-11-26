// ============================================================================
// DeleteElements.cs
// ============================================================================
// Отменяемое удаление группы элементов.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Удаляет несколько элементов; Undo возвращает их на прежние места.
    /// </summary>
    public sealed class DeleteElements : IEditorCommand
    {
        private readonly EditorState _editor;
        private readonly List<(Element Element, int Index)> _items;

        public DeleteElements(EditorState editor, IEnumerable<Element> elements)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));

            _items = elements?
                .Select(element => (Element: element, Index: editor.Elements.IndexOf(element)))
                .Where(item => item.Index >= 0)
                .OrderBy(item => item.Index)
                .ToList()
                ?? throw new ArgumentNullException(nameof(elements));
        }

        public string Description => _items.Count == 1
            ? $"Удалён \"{_items[0].Element.Name}\""
            : $"Удалено элементов: {_items.Count}";

        public void Execute()
        {
            // Удаляем с конца, чтобы сохранённые индексы не смещались.
            for (int i = _items.Count - 1; i >= 0; i--)
                _editor.RemoveElement(_items[i].Element);
        }

        public void Undo()
        {
            // Возвращаем по возрастанию индекса на прежние места.
            foreach (var item in _items.OrderBy(item => item.Index))
            {
                if (_editor.Elements.Contains(item.Element))
                    continue;

                _editor.AddElement(item.Element);
                _editor.MoveElementToIndex(
                    item.Element,
                    Math.Min(item.Index, _editor.Elements.Count - 1));
            }
        }
    }
}
