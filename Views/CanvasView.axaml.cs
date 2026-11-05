// ============================================================================
// CanvasView.axaml.cs
// ============================================================================
// UserControl для отрисовки элементов на холсте.
// Подписывается на изменения EditorState и обновляет визуальное представление.
// 
// Автор: Likus
// 05.11.2026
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
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Fonts;
using tdg_dash_studio.ViewModels;
using tdg_dash_studio.Views.Components;
using AvaloniaTextAlignment = Avalonia.Media.TextAlignment;
using ModelTextAlignment = tdg_dash_studio.Models.TextAlignment;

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
                        UpdateSelectionFrame();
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
            
            if (e.Source == ElementsCanvas)
            {
                _viewModel.SelectedElement = null;
                e.Handled = true;
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            
            if (_viewModel != null)
            {
                _viewModel.Editor.ElementsCollectionChanged -= OnElementsCollectionChanged;
                _viewModel.Editor.PropertyChanged -= OnEditorPropertyChanged;
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            _viewModel = DataContext as MainViewModel;
            if (_viewModel != null)
            {
                _viewModel.Editor.ElementsCollectionChanged += OnElementsCollectionChanged;
                _viewModel.Editor.PropertyChanged += OnEditorPropertyChanged;
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;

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

            ElementsCanvas.Children.Clear();
            _elementVisuals.Clear();

            var currentPage = _viewModel.Editor.CurrentPage;

            foreach (var element in _viewModel.Editor.Elements)
            {
                if (element.Page != currentPage) continue;

                var visual = CreateElementVisual(element);
                ElementsCanvas.Children.Add(visual);
                _elementVisuals[element] = visual;
                element.PropertyChanged += OnElementPropertyChanged;
            }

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

            var bounds = ElementGeometry.GetBounds(element);
            visual.Width = bounds.Width;
            visual.Height = bounds.Height;
            Canvas.SetLeft(visual, bounds.X);
            Canvas.SetTop(visual, bounds.Y);

            visual.RenderTransform = new RotateTransform(GetRotation(element));
            visual.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

            if (visual.Child is TextBlock text &&
                element is not ImageElement &&
                element is not PictogramElement &&
                element is not TextElement &&
                element is not DigitElement)
            {
                text.Text = element.Name;
            }

            if (element is ImageElement imageElement &&
                e.PropertyName == nameof(ImageElement.ImageAssetId))
            {
                visual.Child = CreateImageVisual(imageElement);
            }

            if (element is PictogramElement pictogram &&
                (e.PropertyName == nameof(PictogramElement.ImageAssetId) ||
                 e.PropertyName == nameof(PictogramElement.ColorAssetId)))
            {
                visual.Child = CreatePictogramVisual(pictogram);
            }

            if (element is TextElement textElement &&
                (e.PropertyName == nameof(TextElement.Text) ||
                 e.PropertyName == nameof(TextElement.FontAssetId) ||
                 e.PropertyName == nameof(TextElement.ColorAssetId) ||
                 e.PropertyName == nameof(TextElement.FontSize) ||
                 e.PropertyName == nameof(TextElement.Alignment) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = CreateTextVisual(textElement);
            }

            if (element is DigitElement digitElement &&
                (e.PropertyName == nameof(DigitElement.FontAssetId) ||
                 e.PropertyName == nameof(DigitElement.ColorAssetId) ||
                 e.PropertyName == nameof(DigitElement.FontSize) ||
                 e.PropertyName == nameof(DigitElement.Alignment) ||
                 e.PropertyName == nameof(DigitElement.Dps) ||
                 e.PropertyName == nameof(DigitElement.Format) ||
                 e.PropertyName == nameof(DigitElement.PreviewValue) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = CreateDigitVisual(digitElement);
            }

            if (e.PropertyName == nameof(RectangleElement.ColorAssetId) ||
                e.PropertyName == nameof(RectangleElement.SecondaryColorAssetId) ||
                e.PropertyName == nameof(RectangleElement.FillMode))
            {
                if (element is RectangleElement rectangle)
                {
                    visual.Background = CreateRectangleBackground(rectangle);
                }
            }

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
                BorderBrush = new SolidColorBrush(Color.Parse("#2E5C8A")),
                BorderThickness = new Thickness(1),
            };

            if (element is RectangleElement rectangle)
            {
                border.Background = CreateRectangleBackground(rectangle);
            }
            else if (element is ImageElement imageElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateImageVisual(imageElement);
            }
            else if (element is PictogramElement pictogramElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreatePictogramVisual(pictogramElement);
            }
            else if (element is TextElement textElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateTextVisual(textElement);
            }
            else if (element is DigitElement digitElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateDigitVisual(digitElement);
            }
            else
            {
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

            var bounds = ElementGeometry.GetBounds(element);
            Canvas.SetLeft(border, bounds.X);
            Canvas.SetTop(border, bounds.Y);

            border.RenderTransform = new RotateTransform(GetRotation(element));
            border.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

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

            _draggedElement = element;
            _dragStartMouse = e.GetPosition(ElementsCanvas);
            _dragStartX = element.X;
            _dragStartY = element.Y;

            e.Pointer.Capture(border);

            e.Handled = true;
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

            if (selected.Page != _viewModel.Editor.CurrentPage)
            {
                SelectionFrameControl.IsVisible = false;
                return;
            }

            SelectionFrameControl.IsVisible = true;
            var bounds = ElementGeometry.GetBounds(selected);
            Canvas.SetLeft(SelectionFrameControl, bounds.X);
            Canvas.SetTop(SelectionFrameControl, bounds.Y);

            var canResize = selected.Anchor == ElementAnchor.TopLeft &&
                            selected is not IAutoSizedElement;
            var canRotate = selected is IRotatable;
            SelectionFrameControl.UpdateCapabilities(canResize, canRotate);

            SelectionFrameControl.UpdatePosition(bounds.Width, bounds.Height, GetRotation(selected));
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

            double dx = Math.Abs(_draggedElement.X - _dragStartX);
            double dy = Math.Abs(_draggedElement.Y - _dragStartY);
    
            if (dx > 0.5 || dy > 0.5)
            {
                var command = new Services.Commands.MoveElement(
                    _draggedElement,
                    _dragStartX,
                    _dragStartY,
                    _draggedElement.X,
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

            if (handle.Tag is not int handleIndex) return;

            _resizeHandleIndex = handleIndex;
            _resizeStartMouse = e.GetPosition(ElementsCanvas);
            
            var element = _viewModel.SelectedElement;
            _resizeStartX = element.X;
            _resizeStartY = element.Y;
            _resizeStartWidth = element.Width;
            _resizeStartHeight = element.Height;

            e.Pointer.Capture(handle);
            
            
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
            if (element.Anchor != ElementAnchor.TopLeft) return;

            double theta = GetRotation(element) * Math.PI / 180.0;
            double cos = Math.Cos(theta);
            double sin = Math.Sin(theta);

            double localDeltaX = deltaX * cos + deltaY * sin;
            double localDeltaY = -deltaX * sin + deltaY * cos;

            var (sx, sy) = GetResizeDirection(_resizeHandleIndex);

            const double minSize = 10.0;
            double newWidth = Math.Max(minSize, _resizeStartWidth + sx * localDeltaX);
            double newHeight = Math.Max(minSize, _resizeStartHeight + sy * localDeltaY);

            double startCenterX = _resizeStartX + _resizeStartWidth / 2.0;
            double startCenterY = _resizeStartY + _resizeStartHeight / 2.0;

            double anchorLocalX = sx > 0 ? 0 : (sx < 0 ? _resizeStartWidth : _resizeStartWidth / 2.0);
            double anchorLocalY = sy > 0 ? 0 : (sy < 0 ? _resizeStartHeight : _resizeStartHeight / 2.0);

            double anchorOffsetX = anchorLocalX - _resizeStartWidth / 2.0;
            double anchorOffsetY = anchorLocalY - _resizeStartHeight / 2.0;

            double anchorWorldX = startCenterX + anchorOffsetX * cos - anchorOffsetY * sin;
            double anchorWorldY = startCenterY + anchorOffsetX * sin + anchorOffsetY * cos;

            double newAnchorLocalX = sx > 0 ? 0 : (sx < 0 ? newWidth : newWidth / 2.0);
            double newAnchorLocalY = sy > 0 ? 0 : (sy < 0 ? newHeight : newHeight / 2.0);

            double newAnchorOffsetX = newAnchorLocalX - newWidth / 2.0;
            double newAnchorOffsetY = newAnchorLocalY - newHeight / 2.0;

            double newCenterX = anchorWorldX - (newAnchorOffsetX * cos - newAnchorOffsetY * sin);
            double newCenterY = anchorWorldY - (newAnchorOffsetX * sin + newAnchorOffsetY * cos);

            element.Width = newWidth;
            element.Height = newHeight;
            element.X = newCenterX - newWidth / 2.0;
            element.Y = newCenterY - newHeight / 2.0;

        }

        /// <summary>
        /// Направление изменения размера для маркера.
        /// Sx: -1 — левая сторона, 0 — ширина не меняется, 1 — правая.
        /// Sy: -1 — верхняя сторона, 0 — высота не меняется, 1 — нижняя.
        /// </summary>
        private static (int Sx, int Sy) GetResizeDirection(int handleIndex) => handleIndex switch
        {
            0 => (-1, -1),
            1 => (0, -1),
            2 => (1, -1),
            3 => (1, 0),
            4 => (1, 1),
            5 => (0, 1),
            6 => (-1, 1),
            7 => (-1, 0),
            _ => (0, 0)
        };

        /// <summary>
        /// Завершение изменения размера через маркер.
        /// </summary>
        private void OnResizeHandleReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_resizeHandleIndex < 0 || _viewModel?.SelectedElement == null) return;

            var element = _viewModel.SelectedElement;

            double dx = Math.Abs(element.X - _resizeStartX);
            double dy = Math.Abs(element.Y - _resizeStartY);
            double dw = Math.Abs(element.Width - _resizeStartWidth);
            double dh = Math.Abs(element.Height - _resizeStartHeight);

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
            if (_viewModel?.SelectedElement is not IRotatable rotatable) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            _isRotating = true;
            _rotateStartAngle = rotatable.Rotation;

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
            if (!_isRotating || _viewModel?.SelectedElement is not IRotatable rotatable) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            var element = _viewModel.SelectedElement;
            
            double centerX = element.X + element.Width / 2.0;
            double centerY = element.Y + element.Height / 2.0;

            var currentMouse = e.GetPosition(ElementsCanvas);
            double dx = currentMouse.X - centerX;
            double dy = currentMouse.Y - centerY;

            double angleRadians = Math.Atan2(dy, dx);
            double angleDegrees = angleRadians * (180.0 / Math.PI) + 90.0;

            rotatable.Rotation = Math.Round(angleDegrees, 1);
        }

        /// <summary>
        /// Завершение поворота элемента.
        /// </summary>
        private void OnRotateHandleReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!_isRotating || _viewModel?.SelectedElement is not IRotatable rotatable) return;

            var element = _viewModel.SelectedElement;
            
            double delta = Math.Abs(rotatable.Rotation - _rotateStartAngle);
            if (delta > 180) delta = 360 - delta;

            if (delta > 0.5)
            {
                var command = new Services.Commands.RotateElement(
                    element,
                    _rotateStartAngle,
                    rotatable.Rotation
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
        /// Создаёт визуальное представление изображения.
        /// </summary>
        private Control CreateImageVisual(ImageElement element)
        {
            var asset = _viewModel?.Assets.FindImageById(element.ImageAssetId);

            if (asset?.PreviewImage is { } bitmap)
            {
                return new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }

            return new TextBlock
            {
                Text = "Нет изображения",
                Foreground = Brushes.Gray,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        /// <summary>
        /// Создаёт визуальное представление пиктограммы с перекраской.
        /// </summary>
        private Control CreatePictogramVisual(PictogramElement element)
        {
            var imageAsset = _viewModel?.Assets.FindImageById(element.ImageAssetId);

            if (imageAsset?.PreviewImage is not { } bitmap)
            {
                return new TextBlock
                {
                    Text = "Нет изображения",
                    Foreground = Brushes.Gray,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            var colorAsset = _viewModel?.Assets.FindColorById(element.ColorAssetId);
            if (colorAsset?.Brush is not { } brush)
            {
                return new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }

            return new Border
            {
                Background = brush,
                OpacityMask = new ImageBrush
                {
                    Source = bitmap,
                    Stretch = Stretch.Fill
                },
                IsHitTestVisible = false
            };
        }

        /// <summary>
        /// Создаёт визуальное представление текстового элемента.
        /// </summary>
        private Control CreateTextVisual(TextElement element)
        {
            var fontAsset = _viewModel?.Assets.FindFontById(element.FontAssetId);
            var colorAsset = _viewModel?.Assets.FindColorById(element.ColorAssetId);

            if (fontAsset is not null)
            {
                var bitmap = TextBitmapCache.Get(
                    fontAsset,
                    element.Text,
                    element.FontSize,
                    colorAsset);

                if (bitmap is not null)
                {
                    return new Image
                    {
                        Source = bitmap,
                        Stretch = Stretch.Fill,
                        IsHitTestVisible = false
                    };
                }
            }

            return new TextBlock
            {
                Text = element.Text,
                FontFamily = fontAsset?.FontFamily ?? FontFamily.Default,
                FontSize = Math.Max(1, element.FontSize),
                Foreground = colorAsset?.Brush ?? Brushes.White,
                TextAlignment = element.Alignment switch
                {
                    ModelTextAlignment.Center => AvaloniaTextAlignment.Center,
                    ModelTextAlignment.Right => AvaloniaTextAlignment.Right,
                    _ => AvaloniaTextAlignment.Left
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
                TextWrapping = TextWrapping.NoWrap,
                IsHitTestVisible = false
            };
        }

        /// <summary>
        /// Создаёт визуальное представление цифрового элемента DIGT.
        /// </summary>
        private Control CreateDigitVisual(DigitElement element)
        {
            var fontAsset = _viewModel?.Assets.FindFontById(element.FontAssetId);
            var colorAsset = _viewModel?.Assets.FindColorById(element.ColorAssetId);
            string text = DigitPreviewService.Format(element);

            if (fontAsset is not null)
            {
                var bitmap = TextBitmapCache.Get(
                    fontAsset,
                    text,
                    element.FontSize,
                    colorAsset);

                if (bitmap is not null)
                {
                    return new Image
                    {
                        Source = bitmap,
                        Stretch = Stretch.Fill,
                        IsHitTestVisible = false
                    };
                }
            }

            return new TextBlock
            {
                Text = text,
                FontFamily = fontAsset?.FontFamily ?? FontFamily.Default,
                FontSize = Math.Max(1, element.FontSize),
                Foreground = colorAsset?.Brush ?? Brushes.White,
                TextAlignment = element.Alignment switch
                {
                    ModelTextAlignment.Center => AvaloniaTextAlignment.Center,
                    ModelTextAlignment.Right => AvaloniaTextAlignment.Right,
                    _ => AvaloniaTextAlignment.Left
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
                TextWrapping = TextWrapping.NoWrap,
                IsHitTestVisible = false
            };
        }

        /// <summary>
        /// Возвращает угол поворота элемента или 0, если тип не поддерживает поворот.
        /// </summary>
        private static double GetRotation(Element element) =>
            element is IRotatable rotatable ? rotatable.Rotation : 0;

        /// <summary>
        /// Получает кисть (Brush) для заливки прямоугольника на основе его свойств.
        /// </summary>
        private IBrush CreateRectangleBackground(RectangleElement element)
        {
            var primaryBrush = GetBrushFromAssetId(element.ColorAssetId);
            
            if (element.FillMode == RectangleFillMode.Solid)
                return primaryBrush;

            var secondaryBrush = GetBrushFromAssetId(element.SecondaryColorAssetId);
            
            if (secondaryBrush is not SolidColorBrush secondarySolid)
                return primaryBrush;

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