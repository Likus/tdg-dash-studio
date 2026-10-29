// ============================================================================
// EditorViewModel.cs
// ============================================================================
// Управляет выделением элементов, их свойствами и манипуляциями на холсте.
// 
// Автор: Likus
// 10.2026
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
    /// <summary>
    /// Управляет состоянием редактора: выделение, свойства элементов, добавление/удаление.
    /// </summary>
    public class EditorViewModel : ObservableObject
    {
        private readonly EditorState _editor;
        private readonly AssetLibrary _assets;
        private readonly DialogService _dialogService;
        private readonly NotificationService _notificationService;
        private readonly Action _onStateChanged;
        private readonly CommandHistory _history;

        public EditorViewModel(
            EditorState editor,
            AssetLibrary assets,
            DialogService dialogService,
            NotificationService notificationService,
            Action onStateChanged,
            CommandHistory history)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _onStateChanged = onStateChanged ?? throw new ArgumentNullException(nameof(onStateChanged));
            _history = history ?? throw new ArgumentNullException(nameof(history));

            _editor.PropertyChanged += OnEditorPropertyChanged;
            _editor.ElementsCollectionChanged += OnElementsCollectionChanged;
        }

        private Element? _selectedElement;
        public Element? SelectedElement 
        { 
            get => _selectedElement; 
            set 
            { 
                if (SetProperty(ref _selectedElement, value))
                {
                    // Вся остальная логика синхронизации FillMode, Colors и т.д. остаётся здесь
                    if (value != null)
                    {
                        SelectedFillModeIndex = (int)value.FillMode;
                        SelectedFillColor = string.IsNullOrEmpty(value.ColorAssetId) ? null : _assets.FindColorById(value.ColorAssetId);
                        SelectedSecondaryColor = string.IsNullOrEmpty(value.SecondaryColorAssetId) ? null : _assets.FindColorById(value.SecondaryColorAssetId);
                    }
                    else
                    {
                        SelectedFillModeIndex = 0;
                        SelectedFillColor = null;
                        SelectedSecondaryColor = null;
                    }

                    OnPropertyChanged(nameof(HasSelection));
                    OnPropertyChanged(nameof(IsRectangleSelected));
                    OnPropertyChanged(nameof(IsTextSelected));
                    OnPropertyChanged(nameof(IsImageSelected));
                    OnPropertyChanged(nameof(IsPictogramSelected));
                }
            } 
        }

        public bool HasSelection => _selectedElement is not null;
        public bool IsRectangleSelected => SelectedElement?.Type == ElementType.Rectangle;
        public bool IsTextSelected => SelectedElement?.Type == ElementType.Text;
        public bool IsImageSelected => SelectedElement?.Type == ElementType.Image;
        public bool IsPictogramSelected => SelectedElement?.Type == ElementType.Pictogram;

        public IEnumerable<Element> ElementsOnCurrentPage => _editor.GetElementsForPage(_editor.CurrentPage);

        public string[] FillModeOptions { get; } = new[] { "Сплошной", "Вертикальный градиент", "Горизонтальный градиент" };
        public bool IsGradientMode => SelectedFillModeIndex == (int)RectangleFillMode.VerticalGradient || SelectedFillModeIndex == (int)RectangleFillMode.HorizontalGradient;

        private int _selectedFillModeIndex;
        public int SelectedFillModeIndex
        {
            get => _selectedFillModeIndex;
            set
            {
                if (SetProperty(ref _selectedFillModeIndex, value))
                {
                    if (SelectedElement != null && value >= 0 && value < FillModeOptions.Length)
                        SelectedElement.FillMode = (RectangleFillMode)value;
                    OnPropertyChanged(nameof(IsGradientMode));
                    _onStateChanged();
                }
            }
        }

        private ColorAsset? _selectedFillColor;
        public ColorAsset? SelectedFillColor
        {
            get => _selectedFillColor;
            set
            {
                if (SetProperty(ref _selectedFillColor, value))
                {
                    if (SelectedElement != null) SelectedElement.ColorAssetId = value?.Id ?? "";
                    _onStateChanged();
                }
            }
        }

        private ColorAsset? _selectedSecondaryColor;
        public ColorAsset? SelectedSecondaryColor
        {
            get => _selectedSecondaryColor;
            set
            {
                if (SetProperty(ref _selectedSecondaryColor, value))
                {
                    if (SelectedElement != null) SelectedElement.SecondaryColorAssetId = value?.Id ?? "";
                    _onStateChanged();
                }
            }
        }

        private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EditorState.CurrentPage))
                SelectedElement = null;
        }

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems is not null)
                foreach (Element element in e.OldItems) element.PropertyChanged -= OnElementPropertyChanged;

            if (e.NewItems is not null)
                foreach (Element element in e.NewItems) element.PropertyChanged += OnElementPropertyChanged;

            if (e.Action == NotifyCollectionChangedAction.Remove && SelectedElement is not null && e.OldItems != null && e.OldItems.Contains(SelectedElement))
                SelectedElement = null;

            _onStateChanged();
        }

        private void OnElementPropertyChanged(object? sender, PropertyChangedEventArgs e) => _onStateChanged();

        public bool TryUpdateElementProperty(string propertyName, string rawValue)
        {
            if (SelectedElement == null) return false;
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            switch (propertyName)
            {
                case nameof(Element.Name): SelectedElement.Name = rawValue; return true;
                case nameof(Element.X): if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double x)) { SelectedElement.X = x; return true; } _notificationService.ShowError("Координата X должна быть числом"); return false;
                case nameof(Element.Y): if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double y)) { SelectedElement.Y = y; return true; } _notificationService.ShowError("Координата Y должна быть числом"); return false;
                case nameof(Element.Width): if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double w) && w > 0) { SelectedElement.Width = w; return true; } _notificationService.ShowError("Ширина должна быть числом > 0"); return false;
                case nameof(Element.Height): if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double h) && h > 0) { SelectedElement.Height = h; return true; } _notificationService.ShowError("Высота должна быть числом > 0"); return false;
                case nameof(Element.Rotation): if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double r)) { r = r % 360; if (r < 0) r += 360; SelectedElement.Rotation = r; return true; } _notificationService.ShowError("Угол поворота должен быть числом"); return false;
                default: return false;
            }
        }

        public void MoveElementUp() { if (SelectedElement != null) { _editor.MoveElementUp(SelectedElement); _onStateChanged(); } }
        public void MoveElementDown() { if (SelectedElement != null) { _editor.MoveElementDown(SelectedElement); _onStateChanged(); } }

        public async Task RemoveElementAsync()
        {
            if (SelectedElement == null) return;
            if (await _dialogService.ShowConfirmAsync("Удалить элемент", $"Вы уверены, что хотите удалить \"{SelectedElement.Name}\"?"))
            {
                var command = new DeleteElement(_editor, SelectedElement);
                _history.Execute(command);
                SelectedElement = null;
            }
        }

        public void AddRectangle()
        {
            var descriptor = new ElementTypeRegistry().GetDescriptor(ElementType.Rectangle);
            int offset = (_editor.Elements.Count % 10) * 20;

            var newElement = new Element
            {
                Type = ElementType.Rectangle,
                Name = $"Прямоугольник {_editor.Elements.Count + 1}",
                X = 100 + offset, Y = 100 + offset,
                Width = descriptor.DefaultWidth, Height = descriptor.DefaultHeight,
                Page = _editor.CurrentPage,
                FillMode = RectangleFillMode.Solid,
                ColorAssetId = ""
            };

            var command = new AddElement(_editor, newElement);
            _history.Execute(command);
            SelectedElement = newElement;
        }
    }
}