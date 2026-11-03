// ============================================================================
// CanvasView.axaml.cs
// ============================================================================
// UserControl для отрисовки элементов на холсте.
// Подписывается на изменения EditorState и обновляет визуальное представление.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using tdg_dash_studio.Models;
using tdg_dash_studio.ViewModels;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.Views
{
    public partial class CanvasView : UserControl
    {
        private readonly Dictionary<Element, Border> _elementVisuals = new();
        private MainViewModel? _viewModel;

        private Element? _draggedElement;
        private Point _dragStartMouse;
        private double _dragStartX;
        private double _dragStartY;
        private int _resizeHandleIndex = -1;
        private Point _resizeStartMouse;
        private double _resizeStartX;
        private double _resizeStartY;
        private double _resizeStartWidth;
        private double _resizeStartHeight;
        private bool _isRotating = false;
        private double _rotateStartAngle;

        public CanvasView()
        {
            InitializeComponent();

            ElementsCanvas.PointerPressed += OnCanvasClicked;
            SubscribeToResizeHandles();
            SubscribeToRotateHandle();

            if (_viewModel != null)
            {
                _viewModel.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(MainViewModel.SelectedElement))
                    {
                        UpdateSelectionFrame(); // Или перерисовка рамки
                    }
                };
            }
        }

        /// <summary>
        /// Обработчик клика по пустому месту холста.
        /// Сбрасывает выделение, если клик произошёл по самому Canvas (а не по элементу или маркеру).
        /// </summary>
        private void OnCanvasClicked(object? sender, PointerPressedEventArgs e)
        {
            if (_viewModel == null) return;
            
            // Если клик по самому Canvas (а не по дочернему элементу)
            if (e.Source == ElementsCanvas)
            {
                _viewModel.SelectedElement = null;
                e.Handled = true;
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            
            // Отписываемся от старого ViewModel
            if (_viewModel != null)
            {
                _viewModel.Editor.ElementsCollectionChanged -= OnElementsCollectionChanged;
                _viewModel.Editor.PropertyChanged -= OnEditorPropertyChanged;
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            // Подписываемся на новый ViewModel
            _viewModel = DataContext as MainViewModel;
            if (_viewModel != null)
            {
                _viewModel.Editor.ElementsCollectionChanged += OnElementsCollectionChanged;
                _viewModel.Editor.PropertyChanged += OnEditorPropertyChanged;
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;

                // Перерисовываем элементы при первой привязке
                RedrawElements();
            }
        }

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            RedrawElements();
        }

        private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EditorState.CurrentPage))
            {
                RedrawElements();
            }
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.SelectedElement))
            {
                UpdateSelectionFrame();
            }
        }

        /// <summary>
        /// Полностью перерисовывает элементы на холсте.
        /// </summary>
        private void RedrawElements()
        {
            if (_viewModel == null) return;

            foreach (var element in _elementVisuals.Keys)
            element.PropertyChanged -= OnElementPropertyChanged;

            // Очищаем холст
            ElementsCanvas.Children.Clear();
            _elementVisuals.Clear();

            var currentPage = _viewModel.Editor.CurrentPage;

            // Создаём визуальные представления для элементов текущей страницы
            foreach (var element in _viewModel.Editor.Elements)
            {
                if (element.Page != currentPage) continue;

                var visual = CreateElementVisual(element);
                ElementsCanvas.Children.Add(visual);
                _elementVisuals[element] = visual;
                element.PropertyChanged += OnElementPropertyChanged;
            }

            // Перемещаем рамку выделения в конец, чтобы она была поверх элементов
            ElementsCanvas.Children.Remove(SelectionFrameControl);
            ElementsCanvas.Children.Add(SelectionFrameControl);

            UpdateSelectionFrame();
        }

        /// <summary>
        /// Обновляет визуальное представление элемента при изменении его свойств.
        /// Вызывается при правках из панели свойств, а позже — при перетаскивании.
        /// </summary>
        private void OnElementPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not Element element) return;
            if (!_elementVisuals.TryGetValue(element, out var visual)) return;

            visual.Width = element.Width;
            visual.Height = element.Height;
            Canvas.SetLeft(visual, element.X);
            Canvas.SetTop(visual, element.Y);

            // Применяем поворот вокруг центра элемента
            visual.RenderTransform = new RotateTransform(element.Rotation);
            visual.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

            if (visual.Child is TextBlock text)
                text.Text = element.Name;

            // === Обновление фона при изменении свойств заливки ===
            if (e.PropertyName == nameof(Element.ColorAssetId) ||
                e.PropertyName == nameof(Element.SecondaryColorAssetId) ||
                e.PropertyName == nameof(Element.FillMode) ||
                e.PropertyName == nameof(Element.Type))
            {
                if (element.Type == ElementType.Rectangle)
                {
                    visual.Background = CreateRectangleBackground(element);
                }
            }
            // ============================================================

            // Рамка выделения живёт отдельно и должна следовать за элементом.
            if (_viewModel?.SelectedElement == element)
                UpdateSelectionFrame();
        }

        /// <summary>
        /// Создаёт визуальное представление элемента (пока прямоугольник с текстом).
        /// </summary>
        private Border CreateElementVisual(Element element)
        {
            var border = new Border
            {
                Width = element.Width,
                Height = element.Height,
                // Тонкая рамка по умолчанию, чтобы элемент был виден даже без заливки
                BorderBrush = new SolidColorBrush(Color.Parse("#2E5C8A")),
                BorderThickness = new Thickness(1),
            };

            // Применяем фон в зависимости от типа элемента
            if (element.Type == ElementType.Rectangle)
            {
                border.Background = CreateRectangleBackground(element);
            }
            else
            {
                // Временная заглушка для других типов (Text, Image и т.д.)
                border.Background = new SolidColorBrush(Color.Parse("#4A90E2"));
                border.Child = new TextBlock
                {
                    Text = element.Name,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                };
            }

            // Позиционирование на Canvas
            Canvas.SetLeft(border, element.X);
            Canvas.SetTop(border, element.Y);

            // Поворот должен применяться сразу при создании визуала,
            // иначе после RedrawElements() (reorder, добавление, смена страницы)
            // элемент визуально теряет поворот до следующей правки свойств.
            border.RenderTransform = new RotateTransform(element.Rotation);
            border.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

            // Обработчики drag для перемещения
            border.PointerPressed += (sender, e) => OnElementPointerPressed(element, border, e);
            border.PointerMoved += (sender, e) => OnElementDragMoved(e);
            border.PointerReleased += (sender, e) => OnElementDragEnded(e);

            return border;
        }

        /// <summary>
        /// Обработчик клика по элементу.
        /// </summary>
        private void OnElementPointerPressed(Element element, Border border, PointerPressedEventArgs e)
        {
            if (_viewModel == null) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            _viewModel.SelectedElement = element;

            // Начинаем drag
            _draggedElement = element;
            _dragStartMouse = e.GetPosition(ElementsCanvas);
            _dragStartX = element.X;
            _dragStartY = element.Y;

            // Захватываем мышь
            e.Pointer.Capture(border);

            e.Handled = true; // Предотвращаем всплытие события
        }

        /// <summary>
        /// Обновляет позицию и видимость рамки выделения.
        /// </summary>
        private void UpdateSelectionFrame()
        {
            if (_viewModel?.SelectedElement == null)
            {
                SelectionFrameControl.IsVisible = false;
                return;
            }

            var selected = _viewModel.SelectedElement;

            // Проверяем, что выделенный элемент на текущей странице
            if (selected.Page != _viewModel.Editor.CurrentPage)
            {
                SelectionFrameControl.IsVisible = false;
                return;
            }

            // Позиционируем сам UserControl на главном Canvas
            SelectionFrameControl.IsVisible = true;
            Canvas.SetLeft(SelectionFrameControl, selected.X);
            Canvas.SetTop(SelectionFrameControl, selected.Y);
            
            // Передаём размеры и поворот внутрь UserControl
            // Если в твоей модели Element есть свойство Rotation, передай selected.Rotation вместо 0
            SelectionFrameControl.UpdatePosition(selected.Width, selected.Height, selected.Rotation);
        }

        /// <summary>
        /// Процесс перетаскивания элемента.
        /// </summary>
        private void OnElementDragMoved(PointerEventArgs e)
        {
            if (_draggedElement == null) return;
            
            var currentMouse = e.GetPosition(ElementsCanvas);
            var deltaX = currentMouse.X - _dragStartMouse.X;
            var deltaY = currentMouse.Y - _dragStartMouse.Y;
            
            _draggedElement.X = _dragStartX + deltaX;
            _draggedElement.Y = _dragStartY + deltaY;
        }

        /// <summary>
        /// Завершение перетаскивания элемента.
        /// </summary>
        private void OnElementDragEnded(PointerReleasedEventArgs e)
        {
            if (_draggedElement == null || _viewModel == null) return;

            // Вычисляем смещение с учётом погрешности float/double
            double dx = Math.Abs(_draggedElement.X - _dragStartX);
            double dy = Math.Abs(_draggedElement.Y - _dragStartY);
    
            // Создаём команду только если элемент реально сдвинулся (порог 0.5 пикселя)
            if (dx > 0.5 || dy > 0.5)
            {
                var command = new Services.Commands.MoveElement(
                    _draggedElement,
                    _dragStartX,
                    _dragStartY,
                    _draggedElement.X, // Текущие координаты = конечные
                    _draggedElement.Y
                );
                
                _viewModel.Project.History.Execute(command);
            }

            _draggedElement = null;
            e.Pointer.Capture(null);
        }

        /// <summary>
        /// Подписывается на события маркеров SelectionFrame для изменения размеров.
        /// </summary>
        private void SubscribeToResizeHandles()
        {
            foreach (var handle in SelectionFrameControl.Handles)
            {
                handle.PointerPressed += OnResizeHandlePressed;
                handle.PointerMoved += OnResizeHandleMoved;
                handle.PointerReleased += OnResizeHandleReleased;
            }
        }

        /// <summary>
        /// Начало изменения размера через маркер.
        /// </summary>
        private void OnResizeHandlePressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is not Border handle) return;
            if (_viewModel?.SelectedElement == null) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            // Получаем индекс маркера из Tag
            if (handle.Tag is not int handleIndex) return;

            _resizeHandleIndex = handleIndex;
            _resizeStartMouse = e.GetPosition(ElementsCanvas);
            
            var element = _viewModel.SelectedElement;
            _resizeStartX = element.X;
            _resizeStartY = element.Y;
            _resizeStartWidth = element.Width;
            _resizeStartHeight = element.Height;

            // Захватываем мышь на самом маркере
            e.Pointer.Capture(handle);
            
            //System.Diagnostics.Debug.WriteLine($"Resize started: handle={handleIndex}, mouse=({_resizeStartMouse.X}, {_resizeStartMouse.Y})");
            
            e.Handled = true;
        }

        /// <summary>
        /// Процесс изменения размера через маркер.
        /// </summary>
        private void OnResizeHandleMoved(object? sender, PointerEventArgs e)
        {
            if (_resizeHandleIndex < 0) return;
            if (_viewModel?.SelectedElement == null) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            var currentMouse = e.GetPosition(ElementsCanvas);
            var deltaX = currentMouse.X - _resizeStartMouse.X;
            var deltaY = currentMouse.Y - _resizeStartMouse.Y;

            var element = _viewModel.SelectedElement;

            // Проецируем delta на локальную систему координат элемента (повёрнутую на -Rotation)
            double rotationRadians = -element.Rotation * Math.PI / 180.0;
            double cos = Math.Cos(rotationRadians);
            double sin = Math.Sin(rotationRadians);
            
            double localDeltaX = deltaX * cos - deltaY * sin;
            double localDeltaY = deltaX * sin + deltaY * cos;

            double newX = _resizeStartX;
            double newY = _resizeStartY;
            double newWidth = _resizeStartWidth;
            double newHeight = _resizeStartHeight;
            
            // Применяем изменения в зависимости от индекса маркера
            switch (_resizeHandleIndex)
            {
                case 0: // Верхний левый
                    newX = _resizeStartX + localDeltaX;
                    newY = _resizeStartY + localDeltaY;
                    newWidth = _resizeStartWidth - localDeltaX;
                    newHeight = _resizeStartHeight - localDeltaY;
                    break;
                case 1: // Верхний центр
                    newY = _resizeStartY + localDeltaY;
                    newHeight = _resizeStartHeight - localDeltaY;
                    break;
                case 2: // Верхний правый
                    newY = _resizeStartY + localDeltaY;
                    newWidth = _resizeStartWidth + localDeltaX;
                    newHeight = _resizeStartHeight - localDeltaY;
                    break;
                case 3: // Правый центр
                    newWidth = _resizeStartWidth +localDeltaX;
                    break;
                case 4: // Нижний правый
                    newWidth = _resizeStartWidth + localDeltaX;
                    newHeight = _resizeStartHeight + localDeltaY;
                    break;
                case 5: // Нижний центр
                    newHeight = _resizeStartHeight + localDeltaY;
                    break;
                case 6: // Нижний левый
                    newX = _resizeStartX + localDeltaX;
                    newWidth = _resizeStartWidth - localDeltaX;
                    newHeight = _resizeStartHeight + localDeltaY;
                    break;
                case 7: // Левый центр
                    newX = _resizeStartX + localDeltaX;
                    newWidth = _resizeStartWidth - localDeltaX;
                    break;
            }

            // Применяем минимальные ограничения ДО присваивания
            const double minSize = 10.0;

            if (newWidth < minSize)
            {
                newWidth = minSize;
                // Если маркер слева, корректируем X, чтобы ширина не "перепрыгнула"
                if (_resizeHandleIndex is 0 or 6 or 7)
                {
                    newX = _resizeStartX + _resizeStartWidth - minSize;
                }
            }
            
            if (newHeight < minSize)
            {
                newHeight = minSize;
                // Если маркер сверху, корректируем Y, чтобы высота не "перепрыгнула"
                if (_resizeHandleIndex is 0 or 1 or 2)
                {
                    newY = _resizeStartY + _resizeStartHeight - minSize;
                }
            }

            element.X = newX;
            element.Y = newY;
            element.Width = newWidth;
            element.Height = newHeight;

            //System.Diagnostics.Debug.WriteLine($"Resize moved: handle={_resizeHandleIndex}, size=({element.Width}, {element.Height})");
        }

        /// <summary>
        /// Завершение изменения размера через маркер.
        /// </summary>
        private void OnResizeHandleReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_resizeHandleIndex < 0 || _viewModel?.SelectedElement == null) return;

            var element = _viewModel.SelectedElement;

            // Вычисляем дельты для фильтрации нулевых изменений
            double dx = Math.Abs(element.X - _resizeStartX);
            double dy = Math.Abs(element.Y - _resizeStartY);
            double dw = Math.Abs(element.Width - _resizeStartWidth);
            double dh = Math.Abs(element.Height - _resizeStartHeight);

            // Создаём команду только если произошло реальное изменение (>0.5px)
            if (dx > 0.5 || dy > 0.5 || dw > 0.5 || dh > 0.5)
            {
                var command = new Services.Commands.ResizeElement(
                    element,
                    _resizeStartX, _resizeStartY, _resizeStartWidth, _resizeStartHeight,
                    element.X, element.Y, element.Width, element.Height
                );

                _viewModel.Project.History.Execute(command);
            }

            _resizeHandleIndex = -1;
            e.Pointer.Capture(null);
        }

        private void SubscribeToRotateHandle()
        {
            var rotateHandle = SelectionFrameControl.RotateHandle;
            if (rotateHandle != null)
            {
                rotateHandle.PointerPressed += OnRotateHandlePressed;
                rotateHandle.PointerMoved += OnRotateHandleMoved;
                rotateHandle.PointerReleased += OnRotateHandleReleased;
            }
        }

        /// <summary>
        /// Начало поворота элемента.
        /// </summary>
        private void OnRotateHandlePressed(object? sender, PointerPressedEventArgs e)
        {
            if (_viewModel?.SelectedElement == null) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            _isRotating = true;
            _rotateStartAngle = _viewModel.SelectedElement.Rotation;

            // Захватываем мышь на маркере поворота
            if (sender is Border handle)
            {
                e.Pointer.Capture(handle);
            }
            
            e.Handled = true;
        }

        /// <summary>
        /// Процесс поворота элемента.
        /// </summary>
        private void OnRotateHandleMoved(object? sender, PointerEventArgs e)
        {
            if (!_isRotating || _viewModel?.SelectedElement == null) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            var element = _viewModel.SelectedElement;
            
            // Центр элемента (точка вращения)
            double centerX = element.X + element.Width / 2.0;
            double centerY = element.Y + element.Height / 2.0;

            // Текущая позиция мыши
            var currentMouse = e.GetPosition(ElementsCanvas);
            double dx = currentMouse.X - centerX;
            double dy = currentMouse.Y - centerY;

            // Вычисляем угол в радианах и переводим в градусы.
            // Math.Atan2 возвращает угол от положительной оси X. 
            // Добавляем 90 градусов, чтобы 0° соответствовал направлению "Вверх" (12 часов).
            double angleRadians = Math.Atan2(dy, dx);
            double angleDegrees = angleRadians * (180.0 / Math.PI) + 90.0;

            // Округляем до 1 знака для плавности и чистоты данных
            element.Rotation = Math.Round(angleDegrees, 1);
        }

        /// <summary>
        /// Завершение поворота элемента.
        /// </summary>
        private void OnRotateHandleReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!_isRotating || _viewModel?.SelectedElement == null) return;

            var element = _viewModel.SelectedElement;
            
            double delta = Math.Abs(element.Rotation - _rotateStartAngle);
            if (delta > 180) delta = 360 - delta; // Учитываем переход через 0/360

            // Создаём команду только если реальный поворот > 0.5 градуса
            if (delta > 0.5)
            {
                var command = new Services.Commands.RotateElement(
                    element,
                    _rotateStartAngle,
                    element.Rotation
                );

                _viewModel.Project.History.Execute(command);
            }

            _isRotating = false;
            if (sender is Border handle)
            {
                e.Pointer.Capture(null);
            }
        }

        /// <summary>
        /// Получает кисть (Brush) для заливки прямоугольника на основе его свойств.
        /// </summary>
        private IBrush CreateRectangleBackground(Element element)
        {
            var primaryBrush = GetBrushFromAssetId(element.ColorAssetId);
            
            // Если режим сплошной заливки или нет вторичного цвета, возвращаем основной
            if (element.FillMode == RectangleFillMode.Solid)
                return primaryBrush;

            var secondaryBrush = GetBrushFromAssetId(element.SecondaryColorAssetId);
            
            // Если вторичный цвет не найден, деградируем до сплошного цвета
            if (secondaryBrush is not SolidColorBrush secondarySolid)
                return primaryBrush;

            // Создаём градиент
            var gradient = new LinearGradientBrush();
            
            var color1 = ((SolidColorBrush)primaryBrush).Color;
            var color2 = secondarySolid.Color;

            gradient.GradientStops.Add(new GradientStop(color1, 0.0));
            gradient.GradientStops.Add(new GradientStop(color2, 1.0));

            if (element.FillMode == RectangleFillMode.VerticalGradient)
            {
                gradient.StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative);
                gradient.EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative);
            }
            else if (element.FillMode == RectangleFillMode.HorizontalGradient)
            {
                gradient.StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative);
                gradient.EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative);
            }

            return gradient;
        }

        /// <summary>
        /// Получает кисть по ID цвета из библиотеки.
        /// </summary>
        private IBrush GetBrushFromAssetId(string? assetId)
        {
            if (string.IsNullOrEmpty(assetId) || _viewModel == null)
                return Brushes.Transparent;

            var colorAsset = _viewModel.Assets.FindColorById(assetId);
            return colorAsset?.Brush ?? Brushes.Transparent;
        }
    }
}