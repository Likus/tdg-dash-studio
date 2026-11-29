// ============================================================================
// EditorViewModel.Part3.cs
// ============================================================================
// Часть partial-класса EditorViewModel.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Commands;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.ViewModels
{
    public partial class EditorViewModel : ObservableObject
    {
        /// <summary>
        /// Разбирает число и проверяет, что оно конечное и не выходит за лимит.
        /// </summary>
        private static bool TryParseFinite(string rawValue, double limit, out double value)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            return double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out value) &&
                   !double.IsNaN(value) &&
                   !double.IsInfinity(value) &&
                   Math.Abs(value) <= limit;
        }

        public void MoveElementUp()
        {
            if (SelectedElement == null) return;
            
            int currentIndex = _editor.Elements.IndexOf(SelectedElement);
            if (currentIndex <= 0) return;

            var command = new ReorderElement(
                _editor, 
                SelectedElement, 
                currentIndex, 
                moveUp: true
            );
            
            _history.Execute(command);
        }

        public void MoveElementDown()
        {
            if (SelectedElement == null) return;
            
            int currentIndex = _editor.Elements.IndexOf(SelectedElement);
            if (currentIndex >= _editor.Elements.Count - 1) return;

            var command = new ReorderElement(
                _editor, 
                SelectedElement, 
                currentIndex, 
                moveUp: false
            );
            
            _history.Execute(command);
        }

        public async Task RemoveElementAsync()
        {
            var targets = SelectedElements.ToList();

            if (targets.Count == 0)
                return;

            string title = targets.Count == 1
                ? "Удалить элемент"
                : "Удалить элементы";

            string message = targets.Count == 1
                ? $"Вы уверены, что хотите удалить \"{targets[0].Name}\"?"
                : $"Вы уверены, что хотите удалить выбранные элементы ({targets.Count})?";

            if (!await _dialogService.ShowConfirmAsync(title, message))
                return;

            _history.Execute(new DeleteElements(_editor, targets));
            ClearSelection();
        }

        /// <summary>
        /// Копирует выделенный элемент в буфер обмена редактора.
        /// </summary>
        public void CopySelectedElement()
        {
            if (SelectedElement == null)
                return;

            _clipboardElement = ElementCloner.Clone(SelectedElement);
            _pasteCount = 0;

            _notificationService.ShowInfo($"\"{SelectedElement.Name}\" скопирован");
        }

        /// <summary>
        /// Вставляет элемент из буфера со смещением от оригинала.
        /// </summary>
        public void PasteElement()
        {
            if (_clipboardElement == null)
            {
                _notificationService.ShowInfo("Буфер обмена пуст");
                return;
            }

            var copy = ElementCloner.Clone(_clipboardElement);
            _pasteCount++;

            copy.Name = $"{_clipboardElement.Name} копия";
            copy.Page = _editor.CurrentPage;
            copy.X += 10 * _pasteCount;
            copy.Y += 10 * _pasteCount;

            _history.Execute(new AddElement(_editor, copy));
            SelectedElement = copy;
        }

        /// <summary>
        /// Создаёт дубликат выделенного элемента со смещением.
        /// </summary>
        public void DuplicateSelectedElement()
        {
            if (SelectedElement == null)
                return;

            var original = SelectedElement;
            var copy = ElementCloner.Clone(original);

            copy.Name = $"{original.Name} копия";
            copy.X += 10;
            copy.Y += 10;

            _history.Execute(new AddElement(_editor, copy));
            SelectedElement = copy;
        }

        public void AddElementOfType(ElementType type)
        {
            var descriptor = _typeRegistry.GetDescriptor(type);

            if (!descriptor.IsImplemented)
            {
                _notificationService.ShowInfo($"{descriptor.DisplayName}: в разработке");
                return;
            }

            Element newElement = type switch
            {
                ElementType.Rectangle => new RectangleElement(),
                ElementType.Image => new ImageElement(),
                ElementType.Pictogram => new PictogramElement(),
                ElementType.Text => new TextElement(),
                ElementType.Digit => new DigitElement(),
                ElementType.Arrow => new ArrowElement(),
                ElementType.BarT => new BarTElement(),
                ElementType.BarL => new BarLElement(),
                ElementType.BarS => new BarSElement(),
                ElementType.Ticks => new TicksElement(),
                _ => throw new InvalidOperationException($"Тип {type} ещё не реализован.")
            };

            int offset = (_editor.Elements.Count % 10) * 20;

            newElement.Name = $"{descriptor.DisplayName} {_editor.Elements.Count + 1}";
            newElement.X = 100 + offset;
            newElement.Y = 100 + offset;
            newElement.Width = descriptor.DefaultWidth;
            newElement.Height = descriptor.DefaultHeight;
            newElement.Page = _editor.CurrentPage;

            if (newElement is RectangleElement rectangle)
            {
                rectangle.FillMode = RectangleFillMode.Solid;
                rectangle.ColorAssetId = "";
            }

            if (newElement is ArrowElement arrow)
            {
                arrow.Xc = arrow.Width / 2.0;
                arrow.Yc = arrow.Height / 2.0;
            }

            var command = new AddElement(_editor, newElement);
            _history.Execute(command);
            SelectedElement = newElement;
        }

        public void AddRectangle() => AddElementOfType(ElementType.Rectangle);
    }
}
