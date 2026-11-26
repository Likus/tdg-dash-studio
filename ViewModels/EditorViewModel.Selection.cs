// ============================================================================
// EditorViewModel.Selection.cs
// ============================================================================
// Одиночное и множественное выделение элементов.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.ViewModels
{
    public partial class EditorViewModel
    {
        private Element? _selectedElement;
        public Element? SelectedElement 
        { 
            get => _selectedElement; 
            set 
            { 
                SetSelectedGroup(null);

                var previous = _selectedElement;

                if (!SetProperty(ref _selectedElement, value))
                    return;

                _selectedElements.Clear();
                if (value != null)
                    _selectedElements.Add(value);

                NotifySelectionChanged();
                UpdatePrimarySelection(previous, value);
            } 
        }

        private readonly List<Element> _selectedElements = new();

        /// <summary>
        /// Все выделенные элементы. Основной элемент для панели свойств —
        /// <see cref="SelectedElement"/>, остальные участвуют в групповых
        /// операциях: перемещение, удаление, выравнивание.
        /// </summary>
        public IReadOnlyList<Element> SelectedElements => _selectedElements;

        /// <summary>Количество выделенных элементов.</summary>
        public int SelectionCount => _selectedElements.Count;

        /// <summary>True, если выделено больше одного элемента.</summary>
        public bool HasMultipleSelection => _selectedElements.Count > 1;

        /// <summary>
        /// Выделяет только один элемент и сбрасывает остальные.
        /// </summary>
        public void SelectOnly(Element? element) => SelectedElement = element;

        /// <summary>
        /// Добавляет элемент к выделению или убирает его (Ctrl+клик).
        /// Основным становится добавляемый элемент; при удалении
        /// основного — последний оставшийся.
        /// </summary>
        public void ToggleSelection(Element element)
        {
            if (element == null)
                return;

            SetSelectedGroup(null);

            if (_selectedElements.Remove(element))
            {
                if (ReferenceEquals(_selectedElement, element))
                    SetPrimarySelection(_selectedElements.LastOrDefault());
            }
            else
            {
                _selectedElements.Add(element);
                SetPrimarySelection(element);
            }

            NotifySelectionChanged();
        }

        /// <summary>
        /// Заменяет выделение набором элементов (рамка выделения).
        /// Основным становится последний элемент набора.
        /// </summary>
        public void SelectElements(IEnumerable<Element> elements)
        {
            SetSelectedGroup(null);

            var list = elements?.Distinct().ToList() ?? new List<Element>();
            var primary = list.LastOrDefault();
            var previous = _selectedElement;

            _selectedElements.Clear();
            _selectedElements.AddRange(list);

            if (!ReferenceEquals(previous, primary))
            {
                SetProperty(ref _selectedElement, primary);
                UpdatePrimarySelection(previous, primary);
            }

            NotifySelectionChanged();
        }

        /// <summary>
        /// Сбрасывает всё выделение.
        /// </summary>
        public void ClearSelection()
        {
            SetSelectedGroup(null);
            SelectedElement = null;
        }

        private void NotifySelectionChanged()
        {
            OnPropertyChanged(nameof(SelectedElements));
            OnPropertyChanged(nameof(SelectionCount));
            OnPropertyChanged(nameof(HasMultipleSelection));
            OnPropertyChanged(nameof(HasSelection));

            if (!_isChangingGroupSelection)
                OnPropertyChanged(nameof(SelectedRow));
        }

        private void SetPrimarySelection(Element? value)
        {
            var previous = _selectedElement;

            if (!SetProperty(ref _selectedElement, value))
                return;

            UpdatePrimarySelection(previous, value);
        }

        /// <summary>
        /// Подписывается на основной элемент и обновляет зависимые
        /// свойства панели свойств.
        /// </summary>
        private void UpdatePrimarySelection(Element? previous, Element? value)
        {
            if (previous != null)
                previous.PropertyChanged -= OnSelectedElementPropertyChanged;

            if (value != null)
                value.PropertyChanged += OnSelectedElementPropertyChanged;

            if (value is RectangleElement rectangle)
            {
                _selectedFillModeIndex = (int)rectangle.FillMode;
                _selectedFillColor = string.IsNullOrEmpty(rectangle.ColorAssetId) ? null : _assets.FindColorById(rectangle.ColorAssetId);
                _selectedSecondaryColor = string.IsNullOrEmpty(rectangle.SecondaryColorAssetId) ? null : _assets.FindColorById(rectangle.SecondaryColorAssetId);
            }
            else
            {
                _selectedFillModeIndex = 0;
                _selectedFillColor = null;
                _selectedSecondaryColor = null;
            }

            OnPropertyChanged(nameof(SelectedFillModeIndex));
            OnPropertyChanged(nameof(SelectedFillColor));
            OnPropertyChanged(nameof(SelectedSecondaryColor));
            OnPropertyChanged(nameof(IsRectangleSelected));
            OnPropertyChanged(nameof(IsTextSelected));
            OnPropertyChanged(nameof(IsImageSelected));
            OnPropertyChanged(nameof(IsPictogramSelected));
            OnPropertyChanged(nameof(IsDigitSelected));
            OnPropertyChanged(nameof(IsArrowSelected));
            OnPropertyChanged(nameof(SelectedArrowPreviewEnabled));
            OnPropertyChanged(nameof(IsBarTSelected));
            OnPropertyChanged(nameof(SelectedBarTOrientationIndex));
            OnPropertyChanged(nameof(SelectedBarTReColor));
            OnPropertyChanged(nameof(IsBarLSelected));
            OnPropertyChanged(nameof(SelectedBarLOrientationIndex));
            OnPropertyChanged(nameof(SelectedBarLImage1));
            OnPropertyChanged(nameof(SelectedBarLImage2));
            OnPropertyChanged(nameof(IsBarSSelected));
            OnPropertyChanged(nameof(SelectedBarSTypeIndex));
            OnPropertyChanged(nameof(SelectedBarSColor1));
            OnPropertyChanged(nameof(SelectedBarSColor2));
            OnPropertyChanged(nameof(IsTicksSelected));
            OnPropertyChanged(nameof(SelectedTicksTypeIndex));
            OnPropertyChanged(nameof(SelectedTicksReColor));
            OnPropertyChanged(nameof(IsGradientMode));
            OnPropertyChanged(nameof(SelectedElementImage));
            OnPropertyChanged(nameof(SelectedElementColor));
            OnPropertyChanged(nameof(SelectedElementFont));
            OnPropertyChanged(nameof(SelectedElementTextAlignment));
            OnPropertyChanged(nameof(SelectedDigitFormatIndex));
        }

        /// <summary>
        /// Поддерживает свойства заливки в EditorViewModel в актуальном состоянии.
        /// Срабатывает при Undo/Redo и любых изменениях модели, не создавая новых команд.
        /// </summary>
    }
}
