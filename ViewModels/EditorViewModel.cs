// ============================================================================
// EditorViewModel.cs
// ============================================================================
// Управляет выделением элементов, их свойствами и манипуляциями на холсте.
// 
// Автор: Likus
// 04.11.2026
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
        private readonly ElementTypeRegistry _typeRegistry;

        public EditorViewModel(
            EditorState editor,
            AssetLibrary assets,
            DialogService dialogService,
            NotificationService notificationService,
            Action onStateChanged,
            CommandHistory history,
            ElementTypeRegistry typeRegistry)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _onStateChanged = onStateChanged ?? throw new ArgumentNullException(nameof(onStateChanged));
            _history = history ?? throw new ArgumentNullException(nameof(history));
            _typeRegistry = typeRegistry ?? throw new ArgumentNullException(nameof(typeRegistry));

            _editor.PropertyChanged += OnEditorPropertyChanged;
            _editor.ElementsCollectionChanged += OnElementsCollectionChanged;

            _history.HistoryChanged += (_, _) => _onStateChanged();
        }

        private Element? _selectedElement;
        public Element? SelectedElement 
        { 
            get => _selectedElement; 
            set 
            { 
                var previous = _selectedElement;

                if (SetProperty(ref _selectedElement, value))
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
                    OnPropertyChanged(nameof(HasSelection));
                    OnPropertyChanged(nameof(IsRectangleSelected));
                    OnPropertyChanged(nameof(IsTextSelected));
                    OnPropertyChanged(nameof(IsImageSelected));
                    OnPropertyChanged(nameof(IsPictogramSelected));
                    OnPropertyChanged(nameof(IsGradientMode));
                }
            } 
        }

        /// <summary>
        /// Поддерживает свойства заливки в EditorViewModel в актуальном состоянии.
        /// Срабатывает при Undo/Redo и любых изменениях модели, не создавая новых команд.
        /// </summary>
        private void OnSelectedElementPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not RectangleElement rectangle) return;

            switch (e.PropertyName)
            {
                case nameof(RectangleElement.FillMode):
                {
                    int mode = (int)rectangle.FillMode;
                    if (_selectedFillModeIndex != mode)
                    {
                        _selectedFillModeIndex = mode;
                        OnPropertyChanged(nameof(SelectedFillModeIndex));
                        OnPropertyChanged(nameof(IsGradientMode));
                    }
                    break;
                }

                case nameof(RectangleElement.ColorAssetId):
                {
                    var color = string.IsNullOrEmpty(rectangle.ColorAssetId) ? null : _assets.FindColorById(rectangle.ColorAssetId);
                    if (!ReferenceEquals(_selectedFillColor, color))
                    {
                        _selectedFillColor = color;
                        OnPropertyChanged(nameof(SelectedFillColor));
                    }
                    break;
                }

                case nameof(RectangleElement.SecondaryColorAssetId):
                {
                    var color = string.IsNullOrEmpty(rectangle.SecondaryColorAssetId) ? null : _assets.FindColorById(rectangle.SecondaryColorAssetId);
                    if (!ReferenceEquals(_selectedSecondaryColor, color))
                    {
                        _selectedSecondaryColor = color;
                        OnPropertyChanged(nameof(SelectedSecondaryColor));
                    }
                    break;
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
                    if (SelectedElement is RectangleElement rectangle && value >= 0 && value < FillModeOptions.Length)
                    {
                        var oldMode = rectangle.FillMode;
                        var newMode = (RectangleFillMode)value;

                        if (oldMode != newMode)
                        {
                            var command = new ChangeProperty<RectangleFillMode>(
                                rectangle, (el, v) => ((RectangleElement)el).FillMode = v, oldMode, newMode, "FillMode");
                            _history.Execute(command);
                        }
                    }
                    OnPropertyChanged(nameof(IsGradientMode));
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
                    if (SelectedElement is RectangleElement rectangle)
                    {
                        var oldId = rectangle.ColorAssetId;
                        var newId = value?.Id ?? "";

                        if (oldId != newId)
                        {
                            var command = new ChangeProperty<string>(
                                rectangle, (el, v) => ((RectangleElement)el).ColorAssetId = v, oldId, newId, "ColorAssetId");
                            _history.Execute(command);
                        }
                    }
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
                    if (SelectedElement is RectangleElement rectangle)
                    {
                        var oldId = rectangle.SecondaryColorAssetId;
                        var newId = value?.Id ?? "";

                        if (oldId != newId)
                        {
                            var command = new ChangeProperty<string>(
                                rectangle, (el, v) => ((RectangleElement)el).SecondaryColorAssetId = v, oldId, newId, "SecondaryColorAssetId");
                            _history.Execute(command);
                        }
                    }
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

            if (e.Action == NotifyCollectionChangedAction.Remove && SelectedElement is not null && e.OldItems != null && e.OldItems.Contains(SelectedElement))
                SelectedElement = null;

            _onStateChanged();
        }

        public bool TryUpdateElementProperty(string propertyName, string rawValue)
        {
            if (SelectedElement == null) return false;
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            switch (propertyName)
            {
                case nameof(Element.Name):
                {
                    var old = SelectedElement.Name;
                    var command = new ChangeProperty<string>(
                        SelectedElement, (el, v) => el.Name = v, old, rawValue, "Name");
                    _history.Execute(command);
                    return true;
                }

                case nameof(Element.X):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double x))
                    {
                        var old = SelectedElement.X;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.X = v, old, x, "X");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Координата X должна быть числом");
                    return false;

                case nameof(Element.Y):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double y))
                    {
                        var old = SelectedElement.Y;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.Y = v, old, y, "Y");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Координата Y должна быть числом");
                    return false;

                case nameof(Element.Width):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double w) && w > 0)
                    {
                        var old = SelectedElement.Width;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.Width = v, old, w, "Width");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Ширина должна быть числом > 0");
                    return false;

                case nameof(Element.Height):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double h) && h > 0)
                    {
                        var old = SelectedElement.Height;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.Height = v, old, h, "Height");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Высота должна быть числом > 0");
                    return false;

                case nameof(IRotatable.Rotation):
                    if (SelectedElement is not IRotatable rotatable)
                        return false;

                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double r))
                    {
                        r = r % 360;
                        if (r < 0) r += 360;
                        var old = rotatable.Rotation;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => ((IRotatable)el).Rotation = v, old, r, "Rotation");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Угол поворота должен быть числом");
                    return false;

                default:
                    return false;
            }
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
            if (SelectedElement == null) return;
            if (await _dialogService.ShowConfirmAsync("Удалить элемент", $"Вы уверены, что хотите удалить \"{SelectedElement.Name}\"?"))
            {
                var command = new DeleteElement(_editor, SelectedElement);
                _history.Execute(command);
                SelectedElement = null;
            }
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

            var command = new AddElement(_editor, newElement);
            _history.Execute(command);
            SelectedElement = newElement;
        }

        public void AddRectangle() => AddElementOfType(ElementType.Rectangle);
    }
}