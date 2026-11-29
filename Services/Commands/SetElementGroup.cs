// ============================================================================
// SetElementGroup.cs
// ============================================================================
// Отменяемое изменение поля GROUP у нескольких элементов.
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
    /// Присваивает элементам общую группу или очищает её.
    /// </summary>
    public sealed class SetElementGroup : IEditorCommand
    {
        private readonly List<(Element Element, string OldGroup, string NewGroup)> _items;

        public SetElementGroup(
            IEnumerable<(Element Element, string OldGroup, string NewGroup)> items)
        {
            _items = items?.ToList()
                ?? throw new ArgumentNullException(nameof(items));

            if (_items.Count == 0)
                throw new ArgumentException("Нет элементов для изменения группы.", nameof(items));
        }

        public string Description => _items.Count == 1
            ? $"Группа \"{_items[0].Element.Name}\""
            : $"Группа элементов: {_items.Count}";

        public void Execute()
        {
            foreach (var item in _items)
                item.Element.Group = item.NewGroup;
        }

        public void Undo()
        {
            foreach (var item in _items)
                item.Element.Group = item.OldGroup;
        }
    }
}
