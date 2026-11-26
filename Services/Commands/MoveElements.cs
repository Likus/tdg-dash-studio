// ============================================================================
// MoveElements.cs
// ============================================================================
// Отменяемое перемещение группы элементов одним drag-действием.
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
    /// Перемещает несколько элементов и откатывает всё одной командой.
    /// </summary>
    public sealed class MoveElements : IEditorCommand
    {
        private readonly List<(Element Element, double OldX, double OldY, double NewX, double NewY)> _items;

        public MoveElements(
            IEnumerable<(Element Element, double OldX, double OldY, double NewX, double NewY)> items)
        {
            _items = items?.ToList()
                ?? throw new ArgumentNullException(nameof(items));

            if (_items.Count == 0)
                throw new ArgumentException("Нет элементов для перемещения.", nameof(items));
        }

        public string Description => _items.Count == 1
            ? $"Перемещён \"{_items[0].Element.Name}\""
            : $"Перемещено элементов: {_items.Count}";

        public void Execute()
        {
            foreach (var item in _items)
            {
                item.Element.X = item.NewX;
                item.Element.Y = item.NewY;
            }
        }

        public void Undo()
        {
            foreach (var item in _items)
            {
                item.Element.X = item.OldX;
                item.Element.Y = item.OldY;
            }
        }
    }
}
