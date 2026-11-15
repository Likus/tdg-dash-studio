// ============================================================================
// CanvasView.axaml.cs
// ============================================================================
// UserControl для отрисовки элементов на холсте.
// Подписывается на изменения EditorState и обновляет визуальное представление.
// 
// Автор: Likus
// 14.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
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
        private readonly Dictionary<DigitElement, string> _digitPreviewTexts = new();
        private readonly DispatcherTimer _systemClockTimer = new()
        {
            Interval = TimeSpan.FromSeconds(1)
        };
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
        private double _resizeStartBoundsX;
        private double _resizeStartBoundsY;
        private double _resizeStartXc;
        private double _resizeStartYc;
        private bool _isRotating = false;
        private double _rotateStartAngle;
        private double _rotateStartPointerAngle;

        private readonly Line _arrowBaseGuide = new();
        private readonly Line _arrowDirectionLine = new();
        private readonly Line _arrowDirectionHeadLeft = new();
        private readonly Line _arrowDirectionHeadRight = new();
        private readonly Ellipse _arrowPivotMarker = new();
        private readonly Ellipse _arrowTipHandle = new();

        private bool _isDraggingPivot;
        private Point _pivotDragStartMouse;
        private double _pivotDragStartX;
        private double _pivotDragStartY;
        private double _pivotDragStartXc;
        private double _pivotDragStartYc;

        private bool _isDraggingArrowTip;
        private double _arrowTipStartPreviewInput;
        private bool _arrowTipStartShowPreview;
        private bool _arrowTipChanged;

        private int _barTImageResizeHandleIndex = -1;
        private Point _barTImageResizeStartMouse;
        private double _barTImageStartWidth;
        private double _barTImageStartHeight;
        private double _barTImageStartRotation;
        private bool _isBarTImageRotating;
        private double _barTImageRotateStartAngle;
        private double _barTImageRotateStartPointerAngle;
        private Point _barTImageRotateCenter;

        private int _barLFillResizeHandleIndex = -1;
        private Point _barLFillResizeStartMouse;
        private double _barLFillStartWidth;
        private double _barLFillStartHeight;

        private const double ArtboardWidth = 1024.0;
        private const double ArtboardHeight = 600.0;
        private const double MinZoom = 0.25;
        private const double MaxZoom = 4.0;
        private const double ZoomStep = 1.1;
        private const double GridStep = 20.0;
        private const double SnapThresholdScreen = 6.0;

        private double _zoom = 1.0;
        private double _offsetX;
        private double _offsetY;
        private bool _isFitMode = true;
        private bool _viewInitialized;
        private bool _snapEnabled = true;
        private bool _isPanning;
        private Point _panStartMouse;
        private double _panStartOffsetX;
        private double _panStartOffsetY;

        private bool _gridVisible = true;
        private bool _rulersVisible = true;
        private bool _techGraphicsVisible = true;
        private bool _isPreviewMode;

        /// <summary>
        /// Служебная графика: рамки, маркеры, обводки, сетка и направляющие.
        /// В режиме предпросмотра всегда выключена.
        /// </summary>
        private bool ShowTechnicalGraphics => _techGraphicsVisible && !_isPreviewMode;

        private readonly Line _snapGuideX = new();
        private readonly Line _snapGuideY = new();

        public CanvasView()
        {
            InitializeComponent();

            _systemClockTimer.Tick += OnSystemClockTick;

            BarLFillFrameControl.SetAccent(Color.Parse("#FF9F43"));
            BarLFillFrameControl.SetHandleInset(-8);

            CreateArrowGuide();
            CreateSnapGuides();

            ElementsCanvas.PointerPressed += OnCanvasClicked;
            ElementsCanvas.PointerMoved += OnCanvasPointerMoved;
            ElementsCanvas.PointerReleased += OnCanvasPointerReleased;
            SubscribeToResizeHandles();
            SubscribeToRotateHandle();
            SubscribeToBarTImageFrame();
            SubscribeToBarLFillFrame();

            Viewport.PointerWheelChanged += OnViewportWheel;
            Viewport.PointerPressed += OnViewportPointerPressed;
            Viewport.PointerMoved += OnViewportPointerMoved;
            Viewport.PointerReleased += OnViewportPointerReleased;
            Viewport.SizeChanged += OnViewportSizeChanged;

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

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _systemClockTimer.Start();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            _systemClockTimer.Stop();
            base.OnDetachedFromVisualTree(e);
        }

        /// <summary>
        /// Обновляет предпросмотр DIGT с INPUT:DATA/TIME_* раз в секунду.
        /// </summary>
        private void OnSystemClockTick(object? sender, EventArgs e)
        {
            foreach (var pair in _elementVisuals)
            {
                if (pair.Key is not DigitElement digit ||
                    !DigitPreviewService.UsesSystemSignal(digit.Input))
                {
                    continue;
                }

                string text = DigitPreviewService.Format(digit);
                if (_digitPreviewTexts.TryGetValue(digit, out string? previous) &&
                    previous == text)
                {
                    continue;
                }

                pair.Value.Child = CreateDigitVisual(digit);
                ApplyElementVisualState(digit, pair.Value);
            }
        }

        /// <summary>
        /// Создаёт техническую графику ARROW: направляющую «вверх»,
        /// линию текущего направления, точку вращения и наконечник.
        /// </summary>
        private void CreateArrowGuide()
        {
            var guideBrush = new SolidColorBrush(Color.Parse("#8A9BAE"));
            var directionBrush = new SolidColorBrush(Color.Parse("#4FC3F7"));

            _arrowBaseGuide.Stroke = guideBrush;
            _arrowBaseGuide.StrokeThickness = 1.2;
            _arrowBaseGuide.Opacity = 0.55;

            foreach (var line in new[] { _arrowDirectionLine, _arrowDirectionHeadLeft, _arrowDirectionHeadRight })
            {
                line.Stroke = directionBrush;
                line.StrokeThickness = 1.8;
                line.Opacity = 0.95;
            }

            foreach (var line in new[] { _arrowBaseGuide, _arrowDirectionLine, _arrowDirectionHeadLeft, _arrowDirectionHeadRight })
                line.IsHitTestVisible = false;

            _arrowPivotMarker.Width = 12;
            _arrowPivotMarker.Height = 12;
            _arrowPivotMarker.Stroke = directionBrush;
            _arrowPivotMarker.StrokeThickness = 1.6;
            _arrowPivotMarker.Fill = new SolidColorBrush(Color.Parse("#334FC3F7"));
            _arrowPivotMarker.IsHitTestVisible = true;
            _arrowPivotMarker.Cursor = new Cursor(StandardCursorType.SizeAll);

            _arrowTipHandle.Width = 16;
            _arrowTipHandle.Height = 16;
            _arrowTipHandle.Stroke = directionBrush;
            _arrowTipHandle.StrokeThickness = 1.6;
            _arrowTipHandle.Fill = new SolidColorBrush(Color.Parse("#554FC3F7"));
            _arrowTipHandle.IsHitTestVisible = true;
            _arrowTipHandle.Cursor = new Cursor(StandardCursorType.Hand);

            _arrowPivotMarker.PointerPressed += OnArrowPivotPressed;
            _arrowTipHandle.PointerPressed += OnArrowTipPressed;

            SetArrowGuideVisibility(false);
        }

        /// <summary>
        /// Добавляет техническую графику ARROW поверх элементов и рамки.
        /// </summary>
        private void AddArrowGuideToCanvas()
        {
            var controls = new Control[]
            {
                _arrowBaseGuide,
                _arrowDirectionLine,
                _arrowDirectionHeadLeft,
                _arrowDirectionHeadRight,
                _arrowPivotMarker,
                _arrowTipHandle
            };

            foreach (var control in controls)
                ElementsCanvas.Children.Remove(control);

            foreach (var control in controls)
                ElementsCanvas.Children.Add(control);

            SetArrowGuideVisibility(false);
        }

        private void SetArrowGuideVisibility(bool visible)
        {
            _arrowBaseGuide.IsVisible = visible;
            _arrowDirectionLine.IsVisible = visible;
            _arrowDirectionHeadLeft.IsVisible = visible;
            _arrowDirectionHeadRight.IsVisible = visible;
            _arrowPivotMarker.IsVisible = visible;
            _arrowTipHandle.IsVisible = visible;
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
                if (_viewModel.SelectedElement is ArrowElement arrow &&
                    TryBeginArrowHandleDrag(arrow, e.GetPosition(ElementsCanvas), e))
                {
                    return;
                }

                _viewModel.SelectedElement = null;
                HideSnapGuides();
                e.Handled = true;
            }
        }

        /// <summary>
        /// Перетаскивание точки вращения или наконечника на уровне холста.
        /// Работает, даже если техническая графика не получила событие мыши.
        /// </summary>
        private void OnCanvasPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_isDraggingPivot)
            {
                UpdatePivotDrag(e);
                e.Handled = true;
            }
            else if (_isDraggingArrowTip)
            {
                UpdateArrowTipDrag(e);
                e.Handled = true;
            }
        }

        /// <summary>
        /// Завершение перетаскивания технической ручки на уровне холста.
        /// </summary>
        private void OnCanvasPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_isDraggingPivot)
            {
                FinishPivotDrag(e);
                e.Handled = true;
            }
            else if (_isDraggingArrowTip)
            {
                FinishArrowTipDrag(e);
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

            HideSnapGuides();

            foreach (var element in _elementVisuals.Keys)
            element.PropertyChanged -= OnElementPropertyChanged;

            ElementsCanvas.Children.Clear();
            ElementsCanvas.Children.Add(GridLayer);
            _elementVisuals.Clear();
            _digitPreviewTexts.Clear();

            var currentPage = _viewModel.Editor.CurrentPage;

            foreach (var element in _viewModel.Editor.Elements)
            {
                if (element.Page != currentPage) continue;

                var visual = CreateElementVisual(element);
                ElementsCanvas.Children.Add(visual);
                _elementVisuals[element] = visual;
                element.PropertyChanged += OnElementPropertyChanged;
            }

            ElementsCanvas.Children.Add(_snapGuideX);
            ElementsCanvas.Children.Add(_snapGuideY);

            ElementsCanvas.Children.Remove(SelectionFrameControl);
            ElementsCanvas.Children.Add(SelectionFrameControl);
            BarTImageFrameControl.IsVisible = false;
            ElementsCanvas.Children.Remove(BarTImageFrameControl);
            ElementsCanvas.Children.Add(BarTImageFrameControl);
            BarLFillFrameControl.IsVisible = false;
            ElementsCanvas.Children.Remove(BarLFillFrameControl);
            ElementsCanvas.Children.Add(BarLFillFrameControl);
            AddArrowGuideToCanvas();

            ApplyChromeVisibility();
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

            visual.RenderTransform = new RotateTransform(GetDisplayRotation(element));
            visual.RenderTransformOrigin = GetRotationOrigin(element);

            if (visual.Child is TextBlock text &&
                element is not ImageElement &&
                element is not PictogramElement &&
                element is not TextElement &&
                element is not DigitElement &&
                element is not ArrowElement)
            {
                text.Text = element.Name;
            }

            if (element is ImageElement imageElement &&
                e.PropertyName == nameof(ImageElement.ImageAssetId))
            {
                visual.Child = CreateImageVisual(imageElement);
            }

            if (element is ArrowElement arrowElement &&
                e.PropertyName == nameof(ArrowElement.ImageAssetId))
            {
                visual.Child = CreateArrowVisual(arrowElement);
            }

            if (element is BarTElement barTElement &&
                (e.PropertyName == nameof(BarTElement.ImageAssetId) ||
                 e.PropertyName == nameof(BarTElement.ColorAssetId) ||
                 e.PropertyName == nameof(BarTElement.ReColor) ||
                 e.PropertyName == nameof(BarTElement.Orientation) ||
                 e.PropertyName == nameof(BarTElement.Range) ||
                 e.PropertyName == nameof(BarTElement.ImageWidth) ||
                 e.PropertyName == nameof(BarTElement.ImageHeight) ||
                 e.PropertyName == nameof(BarTElement.ImageRotation) ||
                 e.PropertyName == nameof(BarTElement.PreviewInput) ||
                 e.PropertyName == nameof(BarTElement.FirstInput) ||
                 e.PropertyName == nameof(BarTElement.LastInput) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = CreateBarTVisual(barTElement);
            }

            if (element is BarLElement barLElement &&
                (e.PropertyName == nameof(BarLElement.Image1AssetId) ||
                 e.PropertyName == nameof(BarLElement.Image2AssetId) ||
                 e.PropertyName == nameof(BarLElement.Orientation) ||
                 e.PropertyName == nameof(BarLElement.PreviewInput) ||
                 e.PropertyName == nameof(BarLElement.FirstInput) ||
                 e.PropertyName == nameof(BarLElement.LastInput) ||
                 e.PropertyName == nameof(BarLElement.FillWidth) ||
                 e.PropertyName == nameof(BarLElement.FillHeight) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = CreateBarLVisual(barLElement);
            }

            if (element is BarSElement barSElement &&
                (e.PropertyName == nameof(BarSElement.BarType) ||
                 e.PropertyName == nameof(BarSElement.FirstAngle) ||
                 e.PropertyName == nameof(BarSElement.LastAngle) ||
                 e.PropertyName == nameof(BarSElement.Color1AssetId) ||
                 e.PropertyName == nameof(BarSElement.Color2AssetId) ||
                 e.PropertyName == nameof(BarSElement.PreviewInput) ||
                 e.PropertyName == nameof(BarSElement.FirstInput) ||
                 e.PropertyName == nameof(BarSElement.LastInput) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = CreateBarSVisual(barSElement);
            }

            if (element is TicksElement ticksElement &&
                (e.PropertyName == nameof(TicksElement.ScaleType) ||
                 e.PropertyName == nameof(TicksElement.Yc) ||
                 e.PropertyName == nameof(TicksElement.FirstValue) ||
                 e.PropertyName == nameof(TicksElement.LastValue) ||
                 e.PropertyName == nameof(TicksElement.Divider) ||
                 e.PropertyName == nameof(TicksElement.ImageAssetId) ||
                 e.PropertyName == nameof(TicksElement.ImageWidth) ||
                 e.PropertyName == nameof(TicksElement.ImageHeight) ||
                 e.PropertyName == nameof(TicksElement.ColorAssetId) ||
                 e.PropertyName == nameof(TicksElement.ReColor)))
            {
                visual.Child = CreateTicksVisual(ticksElement);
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
                 e.PropertyName == nameof(DigitElement.Input) ||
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

            ApplyElementVisualState(element, visual);

            if (_viewModel?.SelectedElement == element)
                UpdateSelectionFrame();
        }

        /// <summary>
        /// Скрывает содержимое выключенного элемента, оставляя только рамку.
        /// </summary>
        private void ApplyElementVisualState(Element element, Border visual)
        {
            bool enabled = element.IsEnabledByExpression;

            // Служебная обводка видна только при включённой технической графике.
            visual.BorderBrush = ShowTechnicalGraphics
                ? new SolidColorBrush(Color.Parse(enabled ? "#2E5C8A" : "#666666"))
                : Brushes.Transparent;

            if (element is RectangleElement rectangle)
            {
                visual.Background = enabled
                    ? CreateRectangleBackground(rectangle)
                    : Brushes.Transparent;
                return;
            }

            if (visual.Child is Control child)
                child.Opacity = enabled ? 1 : 0;
        }

        /// <summary>
        /// Создаёт визуальное представление элемента (пока прямоугольник с текстом).
        /// </summary>
        private Border CreateElementVisual(Element element)
        {
            var bounds = ElementGeometry.GetBounds(element);

            var border = new Border
            {
                Width = bounds.Width,
                Height = bounds.Height,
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
            else if (element is ArrowElement arrowElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateArrowVisual(arrowElement);
            }
            else if (element is BarTElement barTElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateBarTVisual(barTElement);
            }
            else if (element is BarLElement barLElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateBarLVisual(barLElement);
            }
            else if (element is BarSElement barSElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateBarSVisual(barSElement);
            }
            else if (element is TicksElement ticksElement)
            {
                border.Background = Brushes.Transparent;
                border.Child = CreateTicksVisual(ticksElement);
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

            Canvas.SetLeft(border, bounds.X);
            Canvas.SetTop(border, bounds.Y);
            border.RenderTransform = new RotateTransform(GetDisplayRotation(element));
            border.RenderTransformOrigin = GetRotationOrigin(element);

            ApplyElementVisualState(element, border);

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

            if ((e.KeyModifiers & KeyModifiers.Alt) != 0 &&
                TrySelectNextElementUnderPoint(e.GetPosition(ElementsCanvas)))
            {
                e.Handled = true;
                return;
            }

            if (element is ArrowElement arrow &&
                _viewModel.SelectedElement == arrow &&
                TryBeginArrowHandleDrag(arrow, e.GetPosition(ElementsCanvas), e))
            {
                return;
            }

            _viewModel.SelectedElement = element;

            _draggedElement = element;
            _dragStartMouse = e.GetPosition(ElementsCanvas);
            _dragStartX = element.X;
            _dragStartY = element.Y;

            e.Pointer.Capture(border);

            e.Handled = true;
        }

        /// <summary>
        /// Alt+клик перебирает элементы под курсором по Z-order:
        /// от верхнего к нижнему и снова к верхнему.
        /// </summary>
        private bool TrySelectNextElementUnderPoint(Point point)
        {
            if (_viewModel == null)
                return false;

            var candidates = _viewModel.Editor.Elements
                .Where(element =>
                    element.Page == _viewModel.Editor.CurrentPage &&
                    ContainsPoint(element, point))
                .ToList();

            if (candidates.Count < 2)
                return false;

            int currentIndex = _viewModel.SelectedElement != null
                ? candidates.IndexOf(_viewModel.SelectedElement)
                : -1;

            var next = currentIndex > 0
                ? candidates[currentIndex - 1]
                : candidates[candidates.Count - 1];

            _viewModel.SelectedElement = next;
            return true;
        }

        /// <summary>
        /// Проверяет попадание точки в элемент с учётом его поворота.
        /// </summary>
        private bool ContainsPoint(Element element, Point point)
        {
            var bounds = ElementGeometry.GetBounds(element);
            var rect = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);

            double rotation = GetDisplayRotation(element);
            if (Math.Abs(rotation) < 0.01)
                return rect.Contains(point);

            var origin = GetRotationOrigin(element);
            double originX = bounds.X + bounds.Width * origin.Point.X;
            double originY = bounds.Y + bounds.Height * origin.Point.Y;

            double theta = -rotation * Math.PI / 180.0;
            double cos = Math.Cos(theta);
            double sin = Math.Sin(theta);

            double dx = point.X - originX;
            double dy = point.Y - originY;

            var localPoint = new Point(
                originX + dx * cos - dy * sin,
                originY + dx * sin + dy * cos);

            return rect.Contains(localPoint);
        }

        /// <summary>
        /// Создаёт направляющие линии привязки. Они рисуются над элементами,
        /// но под рамкой выделения и техническими маркерами.
        /// </summary>
        private void CreateSnapGuides()
        {
            var brush = new SolidColorBrush(Color.Parse("#FF4D9EFF"));

            _snapGuideX.Stroke = brush;
            _snapGuideY.Stroke = brush;
            _snapGuideX.IsVisible = false;
            _snapGuideY.IsVisible = false;
            _snapGuideX.IsHitTestVisible = false;
            _snapGuideY.IsHitTestVisible = false;

            _snapGuideX.ZIndex = 100;
            _snapGuideY.ZIndex = 100;
            SelectionFrameControl.ZIndex = 200;
            BarTImageFrameControl.ZIndex = 200;
            BarLFillFrameControl.ZIndex = 200;

            ElementsCanvas.Children.Add(_snapGuideX);
            ElementsCanvas.Children.Add(_snapGuideY);
        }

        /// <summary>
        /// Пересчитывает расположение холста, линеек и сетки.
        /// </summary>
        private void ApplyView()
        {
            _zoom = Math.Clamp(_zoom, MinZoom, MaxZoom);

            ArtboardHost.LayoutTransform = new ScaleTransform(_zoom, _zoom);
            Canvas.SetLeft(ArtboardHost, _offsetX);
            Canvas.SetTop(ArtboardHost, _offsetY);

            GridLayer.Scale = _zoom;
            TopRuler.Scale = _zoom;
            TopRuler.Offset = _offsetX;
            LeftRuler.Scale = _zoom;
            LeftRuler.Offset = _offsetY;

            ZoomResetButton.Content = $"{Math.Round(_zoom * 100)}%";

            double guideThickness = Math.Max(0.5, 1.0 / _zoom);
            _snapGuideX.StrokeThickness = guideThickness;
            _snapGuideY.StrokeThickness = guideThickness;
        }

        /// <summary>
        /// Вписывает холст в окно с небольшим отступом.
        /// </summary>
        private void FitToView()
        {
            double viewportWidth = Viewport.Bounds.Width;
            double viewportHeight = Viewport.Bounds.Height;

            if (viewportWidth <= 1 || viewportHeight <= 1)
                return;

            double scale = Math.Min(
                viewportWidth / ArtboardWidth,
                viewportHeight / ArtboardHeight);

            _zoom = Math.Clamp(scale * 0.97, MinZoom, MaxZoom);
            _offsetX = (viewportWidth - ArtboardWidth * _zoom) / 2.0;
            _offsetY = (viewportHeight - ArtboardHeight * _zoom) / 2.0;
            _isFitMode = true;

            ApplyView();
        }

        /// <summary>
        /// Масштабирует холст так, чтобы точка под курсором осталась на месте.
        /// </summary>
        private void ZoomAt(Point viewportPoint, double targetZoom)
        {
            targetZoom = Math.Clamp(targetZoom, MinZoom, MaxZoom);
            if (Math.Abs(targetZoom - _zoom) < 0.0001)
                return;

            double artboardX = (viewportPoint.X - _offsetX) / _zoom;
            double artboardY = (viewportPoint.Y - _offsetY) / _zoom;

            _zoom = targetZoom;
            _offsetX = viewportPoint.X - artboardX * _zoom;
            _offsetY = viewportPoint.Y - artboardY * _zoom;

            _isFitMode = false;
            ApplyView();
        }

        private void OnViewportSizeChanged(object? sender, SizeChangedEventArgs e)
        {
            if (!_viewInitialized && e.NewSize.Width > 1 && e.NewSize.Height > 1)
            {
                _viewInitialized = true;
                FitToView();
                return;
            }

            if (_isFitMode)
                FitToView();
        }

        private void OnViewportWheel(object? sender, PointerWheelEventArgs e)
        {
            if (Math.Abs(e.Delta.Y) < 0.001)
                return;

            double factor = e.Delta.Y > 0 ? ZoomStep : 1.0 / ZoomStep;
            ZoomAt(e.GetPosition(Viewport), _zoom * factor);
            e.Handled = true;
        }

        private void OnViewportPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(Viewport).Properties.IsMiddleButtonPressed)
                return;

            _isPanning = true;
            _panStartMouse = e.GetPosition(Viewport);
            _panStartOffsetX = _offsetX;
            _panStartOffsetY = _offsetY;
            e.Pointer.Capture(Viewport);
            e.Handled = true;
        }

        private void OnViewportPointerMoved(object? sender, PointerEventArgs e)
        {
            if (!_isPanning)
                return;

            var current = e.GetPosition(Viewport);
            _offsetX = _panStartOffsetX + current.X - _panStartMouse.X;
            _offsetY = _panStartOffsetY + current.Y - _panStartMouse.Y;
            _isFitMode = false;
            ApplyView();
            e.Handled = true;
        }

        private void OnViewportPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!_isPanning)
                return;

            _isPanning = false;
            e.Pointer.Capture(null);
            e.Handled = true;
        }

        private void OnZoomInClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            ZoomAt(GetViewportCenter(), _zoom * ZoomStep);
        }

        private void OnZoomOutClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            ZoomAt(GetViewportCenter(), _zoom / ZoomStep);
        }

        private void OnZoomResetClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            ZoomAt(GetViewportCenter(), 1.0);
        }

        private void OnFitClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            FitToView();
        }

        private Point GetViewportCenter()
        {
            return new Point(
                Viewport.Bounds.Width / 2.0,
                Viewport.Bounds.Height / 2.0);
        }

        private void OnGridToggleClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            _gridVisible = GridToggleButton.IsChecked == true;
            ApplyChromeVisibility();
        }

        private void OnRulersToggleClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            _rulersVisible = RulersToggleButton.IsChecked == true;
            ApplyChromeVisibility();
        }

        private void OnTechGraphicsToggleClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            _techGraphicsVisible = TechGraphicsToggleButton.IsChecked == true;
            ApplyChromeVisibility();
        }

        private void OnPreviewToggleClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            _isPreviewMode = PreviewToggleButton.IsChecked == true;
            ApplyChromeVisibility();

            // После скрытия линеек и панели рабочая область меняется:
            // вписываем холст, чтобы предпросмотр показывал его целиком.
            Dispatcher.UIThread.Post(FitToView);
        }

        private void OnPreviewExitClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            ExitPreviewMode();
        }

        /// <summary>
        /// Текущий режим предпросмотра.
        /// </summary>
        public bool IsPreviewMode => _isPreviewMode;

        /// <summary>
        /// Выходит из режима предпросмотра.
        /// </summary>
        public void ExitPreviewMode()
        {
            if (!_isPreviewMode)
                return;

            _isPreviewMode = false;
            PreviewToggleButton.IsChecked = false;
            ApplyChromeVisibility();
            Dispatcher.UIThread.Post(FitToView);
        }

        /// <summary>
        /// Применяет видимость технической графики, сетки, линеек
        /// и режима предпросмотра.
        /// </summary>
        private void ApplyChromeVisibility()
        {
            bool tech = ShowTechnicalGraphics;
            bool chrome = !_isPreviewMode;

            HorizontalRulerHost.IsVisible = chrome && _rulersVisible;
            VerticalRulerHost.IsVisible = chrome && _rulersVisible;
            RulerCorner.IsVisible = chrome && _rulersVisible;
            ViewControls.IsVisible = chrome;
            PreviewExitButton.IsVisible = _isPreviewMode;
            GridLayer.IsVisible = tech && _gridVisible;

            foreach (var pair in _elementVisuals)
                ApplyElementVisualState(pair.Key, pair.Value);

            if (!tech)
            {
                SelectionFrameControl.IsVisible = false;
                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                SetArrowGuideVisibility(false);
                HideSnapGuides();
                return;
            }

            UpdateSelectionFrame();
        }

        private void OnSnapToggleClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            _snapEnabled = SnapToggleButton.IsChecked == true;

            if (!_snapEnabled)
                HideSnapGuides();
        }

        /// <summary>
        /// Привязывает положение элемента к сетке, краям и центрам
        /// других элементов. Возвращает скорректированные координаты.
        /// </summary>
        private (double X, double Y) ApplyDragSnapping(
            Element element,
            double proposedX,
            double proposedY)
        {
            HideSnapGuides();

            if (!_snapEnabled || !ShowTechnicalGraphics || _viewModel == null)
                return (proposedX, proposedY);

            var bounds = ElementGeometry.GetBounds(element);
            double offsetX = bounds.X - element.X;
            double offsetY = bounds.Y - element.Y;

            double left = proposedX + offsetX;
            double top = proposedY + offsetY;
            double centerX = left + bounds.Width / 2.0;
            double centerY = top + bounds.Height / 2.0;
            double right = left + bounds.Width;
            double bottom = top + bounds.Height;

            double threshold = SnapThresholdScreen / Math.Max(_zoom, 0.01);

            var xTargets = BuildSnapTargets(element, horizontal: true);
            var yTargets = BuildSnapTargets(element, horizontal: false);

            double bestDx = 0;
            double bestDy = 0;
            double bestDistanceX = double.MaxValue;
            double bestDistanceY = double.MaxValue;
            double guideX = 0;
            double guideY = 0;

            foreach (double target in xTargets)
            {
                foreach (double edge in new[] { left, centerX, right })
                {
                    double distance = Math.Abs(target - edge);
                    if (distance <= threshold && distance < bestDistanceX)
                    {
                        bestDistanceX = distance;
                        bestDx = target - edge;
                        guideX = target;
                    }
                }
            }

            foreach (double target in yTargets)
            {
                foreach (double edge in new[] { top, centerY, bottom })
                {
                    double distance = Math.Abs(target - edge);
                    if (distance <= threshold && distance < bestDistanceY)
                    {
                        bestDistanceY = distance;
                        bestDy = target - edge;
                        guideY = target;
                    }
                }
            }

            if (bestDistanceX < double.MaxValue)
                ShowSnapGuideX(guideX);

            if (bestDistanceY < double.MaxValue)
                ShowSnapGuideY(guideY);

            return (proposedX + bestDx, proposedY + bestDy);
        }

        /// <summary>
        /// Собирает координаты для привязки: границы холста, линии сетки
        /// и края/центры остальных элементов текущей страницы.
        /// </summary>
        private List<double> BuildSnapTargets(Element element, bool horizontal)
        {
            var targets = new List<double>();
            double length = horizontal ? ArtboardWidth : ArtboardHeight;

            targets.Add(0);
            targets.Add(length / 2.0);
            targets.Add(length);

            if (GridToggleButton.IsChecked == true)
            {
                for (double value = GridStep; value < length; value += GridStep)
                    targets.Add(value);
            }

            if (_viewModel == null)
                return targets;

            foreach (var other in _viewModel.Editor.Elements)
            {
                if (other == element || other.Page != _viewModel.Editor.CurrentPage)
                    continue;

                var otherBounds = ElementGeometry.GetBounds(other);

                if (horizontal)
                {
                    targets.Add(otherBounds.X);
                    targets.Add(otherBounds.X + otherBounds.Width / 2.0);
                    targets.Add(otherBounds.Right);
                }
                else
                {
                    targets.Add(otherBounds.Y);
                    targets.Add(otherBounds.Y + otherBounds.Height / 2.0);
                    targets.Add(otherBounds.Bottom);
                }
            }

            return targets;
        }

        private void ShowSnapGuideX(double x)
        {
            _snapGuideX.StartPoint = new Point(x, 0);
            _snapGuideX.EndPoint = new Point(x, ArtboardHeight);
            _snapGuideX.IsVisible = true;
        }

        private void ShowSnapGuideY(double y)
        {
            _snapGuideY.StartPoint = new Point(0, y);
            _snapGuideY.EndPoint = new Point(ArtboardWidth, y);
            _snapGuideY.IsVisible = true;
        }

        private void HideSnapGuides()
        {
            _snapGuideX.IsVisible = false;
            _snapGuideY.IsVisible = false;
        }

        /// <summary>
        /// Обновляет позицию и видимость рамки выделения.
        /// </summary>
        private void UpdateSelectionFrame()
        {
            if (!ShowTechnicalGraphics)
            {
                SelectionFrameControl.IsVisible = false;
                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                SetArrowGuideVisibility(false);
                return;
            }

            if (_viewModel?.SelectedElement == null)
            {
                SelectionFrameControl.IsVisible = false;
                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                UpdateArrowGuide();
                return;
            }

            var selected = _viewModel.SelectedElement;

            if (selected.Page != _viewModel.Editor.CurrentPage)
            {
                SelectionFrameControl.IsVisible = false;
                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                UpdateArrowGuide();
                return;
            }

            SelectionFrameControl.IsVisible = true;
            var bounds = ElementGeometry.GetBounds(selected);
            Canvas.SetLeft(SelectionFrameControl, bounds.X);
            Canvas.SetTop(SelectionFrameControl, bounds.Y);

            var canResize = selected is ArrowElement ||
                            selected is RectangleElement ||
                            selected is ImageElement ||
                            selected is PictogramElement ||
                            selected is BarLElement;
            var canRotate = selected is IRotatable;
            SelectionFrameControl.UpdateCapabilities(canResize, canRotate);

            Point? pivotLocal = selected is ArrowElement arrow
                ? new Point(arrow.Xc, arrow.Yc)
                : null;

            SelectionFrameControl.UpdatePosition(
                bounds.Width,
                bounds.Height,
                GetDisplayRotation(selected),
                pivotLocal);

            UpdateBarTImageFrame();
            UpdateBarLFillFrame();
            UpdateArrowGuide();
        }

        /// <summary>
        /// Показывает рамку изменения размера заливки BAR_L.
        /// </summary>
        private void UpdateBarLFillFrame()
        {
            if (_viewModel?.SelectedElement is not BarLElement barL ||
                barL.Page != _viewModel.Editor.CurrentPage)
            {
                BarLFillFrameControl.IsVisible = false;
                return;
            }

            double fillWidth = GetBarLFillWidth(barL);
            double fillHeight = GetBarLFillHeight(barL);

            if (fillWidth <= 0 || fillHeight <= 0)
            {
                BarLFillFrameControl.IsVisible = false;
                return;
            }

            BarLFillFrameControl.IsVisible = true;
            Canvas.SetLeft(BarLFillFrameControl, barL.X);
            Canvas.SetTop(BarLFillFrameControl, barL.Y);
            BarLFillFrameControl.UpdateCapabilities(true, false);
            BarLFillFrameControl.UpdatePosition(fillWidth, fillHeight, 0);
        }

        /// <summary>
        /// Ширина заливки BAR_L. Для старых проектов без FillWidth
        /// берётся натуральный размер изображения.
        /// </summary>
        private double GetBarLFillWidth(BarLElement barL)
        {
            if (barL.FillWidth > 0)
                return barL.FillWidth;

            return _viewModel?.Assets
                .FindImageById(barL.Image2AssetId)?
                .PreviewImage?
                .Size.Width ?? 0;
        }

        /// <summary>
        /// Высота заливки BAR_L. Для старых проектов без FillHeight
        /// берётся натуральный размер изображения.
        /// </summary>
        private double GetBarLFillHeight(BarLElement barL)
        {
            if (barL.FillHeight > 0)
                return barL.FillHeight;

            return _viewModel?.Assets
                .FindImageById(barL.Image2AssetId)?
                .PreviewImage?
                .Size.Height ?? 0;
        }

        /// <summary>
        /// Показывает рамку редактирования картинки BAR_T.
        /// </summary>
        private void UpdateBarTImageFrame()
        {
            if (_viewModel?.SelectedElement is not BarTElement barT ||
                barT.ImageWidth <= 0 ||
                barT.ImageHeight <= 0 ||
                barT.Page != _viewModel.Editor.CurrentPage)
            {
                BarTImageFrameControl.IsVisible = false;
                return;
            }

            var (left, top) = GetBarTImageTopLeft(barT);

            BarTImageFrameControl.IsVisible = true;
            Canvas.SetLeft(BarTImageFrameControl, left);
            Canvas.SetTop(BarTImageFrameControl, top);
            BarTImageFrameControl.UpdateCapabilities(true, true);
            BarTImageFrameControl.UpdatePosition(
                barT.ImageWidth,
                barT.ImageHeight,
                barT.ImageRotation);
        }

        /// <summary>
        /// Левый верхний угол неотрисованной картинки BAR_T на холсте.
        /// </summary>
        private static (double Left, double Top) GetBarTImageTopLeft(BarTElement barT)
        {
            double progress = RangePreviewService.GetProgress(barT);
            return barT.GetImageTopLeft(progress);
        }

        /// <summary>
        /// Показывает направляющую и точку вращения для выделенной стрелки.
        /// </summary>
        private void UpdateArrowGuide()
        {
            if (_viewModel?.SelectedElement is not ArrowElement arrow ||
                arrow.Page != _viewModel.Editor.CurrentPage)
            {
                SetArrowGuideVisibility(false);
                return;
            }

            SetArrowGuideVisibility(true);

            double pivotX = arrow.X;
            double pivotY = arrow.Y;
            double baseLength = Math.Clamp(arrow.Height * 0.9, 60, 180);
            double directionLength = Math.Clamp(baseLength + 40, 100, 220);

            _arrowBaseGuide.StartPoint = new Point(pivotX, pivotY);
            _arrowBaseGuide.EndPoint = new Point(pivotX, pivotY - baseLength);

            double signalAngle = ArrowPreviewService.GetSignalAngle(arrow);
            double angleRadians = signalAngle * Math.PI / 180.0;
            double dirX = Math.Sin(angleRadians);
            double dirY = -Math.Cos(angleRadians);

            double tipX = pivotX + dirX * directionLength;
            double tipY = pivotY + dirY * directionLength;

            _arrowDirectionLine.StartPoint = new Point(pivotX, pivotY);
            _arrowDirectionLine.EndPoint = new Point(tipX, tipY);

            double perpX = -dirY;
            double perpY = dirX;
            const double headLength = 10;
            const double headWidth = 5;

            _arrowDirectionHeadLeft.StartPoint = new Point(tipX, tipY);
            _arrowDirectionHeadLeft.EndPoint = new Point(
                tipX - dirX * headLength + perpX * headWidth,
                tipY - dirY * headLength + perpY * headWidth);

            _arrowDirectionHeadRight.StartPoint = new Point(tipX, tipY);
            _arrowDirectionHeadRight.EndPoint = new Point(
                tipX - dirX * headLength - perpX * headWidth,
                tipY - dirY * headLength - perpY * headWidth);

            Canvas.SetLeft(_arrowPivotMarker, pivotX - _arrowPivotMarker.Width / 2.0);
            Canvas.SetTop(_arrowPivotMarker, pivotY - _arrowPivotMarker.Height / 2.0);

            Canvas.SetLeft(_arrowTipHandle, tipX - _arrowTipHandle.Width / 2.0);
            Canvas.SetTop(_arrowTipHandle, tipY - _arrowTipHandle.Height / 2.0);
        }

        /// <summary>
        /// Начало перетаскивания точки вращения стрелки.
        /// </summary>
        private void OnArrowPivotPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_viewModel?.SelectedElement is not ArrowElement arrow) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            StartPivotDrag(arrow, e.GetPosition(ElementsCanvas), e);
        }

        /// <summary>
        /// Начало перетаскивания наконечника: тестовый вход стрелки.
        /// </summary>
        private void OnArrowTipPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_viewModel?.SelectedElement is not ArrowElement arrow) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            StartArrowTipDrag(arrow, e);
        }

        /// <summary>
        /// Проверяет попадание в точку вращения или наконечник и начинает drag.
        /// Используется как запасной путь, если техническая графика не получила
        /// событие мыши напрямую.
        /// </summary>
        private bool TryBeginArrowHandleDrag(
            ArrowElement arrow,
            Point pointer,
            PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed)
                return false;

            var pivot = new Point(arrow.X, arrow.Y);
            if (Distance(pointer, pivot) <= 10)
            {
                StartPivotDrag(arrow, pointer, e);
                return true;
            }

            if (Distance(pointer, GetArrowTipPoint(arrow)) <= 12)
            {
                StartArrowTipDrag(arrow, e);
                return true;
            }

            return false;
        }

        private void StartPivotDrag(ArrowElement arrow, Point pointer, PointerEventArgs e)
        {
            _isDraggingPivot = true;
            _pivotDragStartMouse = pointer;
            _pivotDragStartX = arrow.X;
            _pivotDragStartY = arrow.Y;
            _pivotDragStartXc = arrow.Xc;
            _pivotDragStartYc = arrow.Yc;

            e.Pointer.Capture(ElementsCanvas);
            e.Handled = true;
        }

        private void StartArrowTipDrag(ArrowElement arrow, PointerEventArgs e)
        {
            _isDraggingArrowTip = true;
            _arrowTipStartPreviewInput = arrow.PreviewInput;
            _arrowTipStartShowPreview = arrow.ShowSignalPreview;
            _arrowTipChanged = false;

            e.Pointer.Capture(ElementsCanvas);
            e.Handled = true;
        }

        private void UpdatePivotDrag(PointerEventArgs e)
        {
            if (_viewModel?.SelectedElement is not ArrowElement arrow)
                return;

            var currentMouse = e.GetPosition(ElementsCanvas);
            double dx = currentMouse.X - _pivotDragStartMouse.X;
            double dy = currentMouse.Y - _pivotDragStartMouse.Y;

            // Двигаем точку вращения внутри картинки, а не сам элемент:
            // левый верхний угол изображения остаётся на месте.
            arrow.Xc = _pivotDragStartXc + dx;
            arrow.Yc = _pivotDragStartYc + dy;
            arrow.X = _pivotDragStartX + dx;
            arrow.Y = _pivotDragStartY + dy;
        }

        private void FinishPivotDrag(PointerReleasedEventArgs e)
        {
            if (_viewModel?.SelectedElement is ArrowElement arrow)
            {
                double dx = Math.Abs(arrow.Xc - _pivotDragStartXc);
                double dy = Math.Abs(arrow.Yc - _pivotDragStartYc);

                if (dx > 0.5 || dy > 0.5)
                {
                    var command = new Services.Commands.MoveArrowPivot(
                        arrow,
                        _pivotDragStartX,
                        _pivotDragStartY,
                        _pivotDragStartXc,
                        _pivotDragStartYc,
                        arrow.X,
                        arrow.Y,
                        arrow.Xc,
                        arrow.Yc);

                    _viewModel.Project.History.Execute(command);
                }
            }

            _isDraggingPivot = false;
            e.Pointer.Capture(null);
        }

        private void UpdateArrowTipDrag(PointerEventArgs e)
        {
            if (_viewModel?.SelectedElement is not ArrowElement arrow)
                return;

            double pointerAngle = GetPointerAngle(arrow, e.GetPosition(ElementsCanvas));
            double signalAngle = GetSignalAngleForPointer(arrow, pointerAngle);
            double previewInput = SignalAngleToPreviewInput(arrow, signalAngle);

            arrow.PreviewInput = previewInput;
            arrow.ShowSignalPreview = true;

            _arrowTipChanged = true;
        }

        private void FinishArrowTipDrag(PointerReleasedEventArgs e)
        {
            if (_viewModel?.SelectedElement is ArrowElement arrow && _arrowTipChanged)
            {
                var command = new Services.Commands.SetArrowPreview(
                    arrow,
                    _arrowTipStartShowPreview,
                    arrow.ShowSignalPreview,
                    _arrowTipStartPreviewInput,
                    arrow.PreviewInput);

                _viewModel.Project.History.Execute(command);
            }

            _isDraggingArrowTip = false;
            e.Pointer.Capture(null);
        }

        private static Point GetArrowTipPoint(ArrowElement arrow)
        {
            double baseLength = Math.Clamp(arrow.Height * 0.9, 60, 180);
            double directionLength = Math.Clamp(baseLength + 40, 100, 220);
            double angleRadians = ArrowPreviewService.GetSignalAngle(arrow) * Math.PI / 180.0;

            return new Point(
                arrow.X + Math.Sin(angleRadians) * directionLength,
                arrow.Y - Math.Cos(angleRadians) * directionLength);
        }

        private static double Distance(Point a, Point b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Сигнальный угол, соответствующий положению указателя.
        /// </summary>
        private static double GetSignalAngleForPointer(ArrowElement arrow, double pointerAngle)
        {
            double middleAngle = (arrow.FirstAngle + arrow.LastAngle) / 2.0;
            double signalAngle = pointerAngle;

            while (signalAngle - middleAngle > 180.0) signalAngle -= 360.0;
            while (signalAngle - middleAngle < -180.0) signalAngle += 360.0;

            return signalAngle;
        }

        /// <summary>
        /// Переводит сигнальный угол в тестовый вход по диапазону.
        /// </summary>
        private static double SignalAngleToPreviewInput(ArrowElement arrow, double signalAngle)
        {
            double angleRange = arrow.LastAngle - arrow.FirstAngle;
            if (Math.Abs(angleRange) < 1e-9)
                return arrow.FirstInput;

            double t = (signalAngle - arrow.FirstAngle) / angleRange;
            t = Math.Clamp(t, 0.0, 1.0);

            double input = arrow.FirstInput + (arrow.LastInput - arrow.FirstInput) * t;
            return Math.Round(input, 3);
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

            var (x, y) = ApplyDragSnapping(
                _draggedElement,
                _dragStartX + deltaX,
                _dragStartY + deltaY);

            _draggedElement.X = x;
            _draggedElement.Y = y;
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
            HideSnapGuides();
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

            var startBounds = ElementGeometry.GetBounds(element);
            _resizeStartBoundsX = startBounds.X;
            _resizeStartBoundsY = startBounds.Y;

            if (element is ArrowElement arrow)
            {
                _resizeStartXc = arrow.Xc;
                _resizeStartYc = arrow.Yc;
            }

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
            if (element is ArrowElement arrowElement)
            {
                UpdateArrowResize(arrowElement, currentMouse, e.KeyModifiers);
                return;
            }

            if (element.Anchor != ElementAnchor.TopLeft) return;

            double theta = GetDisplayRotation(element) * Math.PI / 180.0;
            double cos = Math.Cos(theta);
            double sin = Math.Sin(theta);

            double localDeltaX = deltaX * cos + deltaY * sin;
            double localDeltaY = -deltaX * sin + deltaY * cos;

            var (sx, sy) = GetResizeDirection(_resizeHandleIndex);

            const double minSize = 10.0;
            double newWidth = Math.Max(minSize, _resizeStartWidth + sx * localDeltaX);
            double newHeight = Math.Max(minSize, _resizeStartHeight + sy * localDeltaY);

            ApplyProportionalResize(ref newWidth, ref newHeight, sx, sy, e.KeyModifiers);
            ApplyResizeSnapping(element, ref newWidth, ref newHeight, sx, sy, e.KeyModifiers);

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
        /// Shift на угловом маркере сохраняет пропорции элемента:
        /// масштаб берётся по оси, которая изменилась сильнее.
        /// </summary>
        private void ApplyProportionalResize(
            ref double newWidth,
            ref double newHeight,
            int sx,
            int sy,
            KeyModifiers modifiers)
        {
            if ((modifiers & KeyModifiers.Shift) == 0)
                return;

            if (sx == 0 || sy == 0)
                return;

            if (_resizeStartWidth <= 0 || _resizeStartHeight <= 0)
                return;

            double scaleX = newWidth / _resizeStartWidth;
            double scaleY = newHeight / _resizeStartHeight;
            double scale = Math.Abs(scaleX - 1.0) >= Math.Abs(scaleY - 1.0)
                ? scaleX
                : scaleY;

            const double minSize = 10.0;
            newWidth = Math.Max(minSize, _resizeStartWidth * scale);
            newHeight = Math.Max(minSize, _resizeStartHeight * scale);
        }

        /// <summary>
        /// Привязка края при изменении размера. Работает для неповёрнутых
        /// элементов с якорем в левом верхнем углу.
        /// </summary>
        private void ApplyResizeSnapping(
            Element element,
            ref double newWidth,
            ref double newHeight,
            int sx,
            int sy,
            KeyModifiers modifiers)
        {
            HideSnapGuides();

            if (!_snapEnabled || !ShowTechnicalGraphics || element.Anchor != ElementAnchor.TopLeft)
                return;
            if ((modifiers & KeyModifiers.Shift) != 0)
                return;

            double rotation = NormalizeRotation(GetDisplayRotation(element));
            if (rotation > 0.5 && rotation < 359.5)
                return;

            double threshold = SnapThresholdScreen / Math.Max(_zoom, 0.01);
            const double minSize = 10.0;

            if (sx > 0)
            {
                double target = FindNearestTarget(
                    BuildSnapTargets(element, horizontal: true),
                    _resizeStartX + newWidth,
                    threshold);

                if (!double.IsNaN(target))
                {
                    newWidth = Math.Max(minSize, target - _resizeStartX);
                    ShowSnapGuideX(target);
                }
            }
            else if (sx < 0)
            {
                double fixedRight = _resizeStartX + _resizeStartWidth;
                double target = FindNearestTarget(
                    BuildSnapTargets(element, horizontal: true),
                    fixedRight - newWidth,
                    threshold);

                if (!double.IsNaN(target))
                {
                    newWidth = Math.Max(minSize, fixedRight - target);
                    ShowSnapGuideX(target);
                }
            }

            if (sy > 0)
            {
                double target = FindNearestTarget(
                    BuildSnapTargets(element, horizontal: false),
                    _resizeStartY + newHeight,
                    threshold);

                if (!double.IsNaN(target))
                {
                    newHeight = Math.Max(minSize, target - _resizeStartY);
                    ShowSnapGuideY(target);
                }
            }
            else if (sy < 0)
            {
                double fixedBottom = _resizeStartY + _resizeStartHeight;
                double target = FindNearestTarget(
                    BuildSnapTargets(element, horizontal: false),
                    fixedBottom - newHeight,
                    threshold);

                if (!double.IsNaN(target))
                {
                    newHeight = Math.Max(minSize, fixedBottom - target);
                    ShowSnapGuideY(target);
                }
            }
        }

        private static double FindNearestTarget(
            List<double> targets,
            double value,
            double threshold)
        {
            double best = double.NaN;
            double bestDistance = double.MaxValue;

            foreach (double target in targets)
            {
                double distance = Math.Abs(target - value);
                if (distance <= threshold && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = target;
                }
            }

            return best;
        }

        /// <summary>
        /// Изменение размера стрелки. Рамка вращается вокруг точки вращения,
        /// поэтому противоположный маркер удерживается в мировых координатах
        /// отдельно от логики статических элементов.
        /// </summary>
        private void UpdateArrowResize(ArrowElement arrow, Point currentMouse, KeyModifiers modifiers)
        {
            double deltaX = currentMouse.X - _resizeStartMouse.X;
            double deltaY = currentMouse.Y - _resizeStartMouse.Y;

            double theta = GetDisplayRotation(arrow) * Math.PI / 180.0;
            double cos = Math.Cos(theta);
            double sin = Math.Sin(theta);

            double localDeltaX = deltaX * cos + deltaY * sin;
            double localDeltaY = -deltaX * sin + deltaY * cos;

            var (sx, sy) = GetResizeDirection(_resizeHandleIndex);

            const double minSize = 10.0;
            double newWidth = Math.Max(minSize, _resizeStartWidth + sx * localDeltaX);
            double newHeight = Math.Max(minSize, _resizeStartHeight + sy * localDeltaY);

            ApplyProportionalResize(ref newWidth, ref newHeight, sx, sy, modifiers);

            double fractionX = _resizeStartWidth > 0
                ? _resizeStartXc / _resizeStartWidth
                : 0.5;
            double fractionY = _resizeStartHeight > 0
                ? _resizeStartYc / _resizeStartHeight
                : 0.5;

            double anchorLocalX = sx > 0
                ? 0
                : (sx < 0 ? _resizeStartWidth : _resizeStartWidth / 2.0);
            double anchorLocalY = sy > 0
                ? 0
                : (sy < 0 ? _resizeStartHeight : _resizeStartHeight / 2.0);

            double anchorOffsetX = anchorLocalX - _resizeStartXc;
            double anchorOffsetY = anchorLocalY - _resizeStartYc;

            double anchorWorldX = _resizeStartBoundsX + _resizeStartXc +
                                  anchorOffsetX * cos - anchorOffsetY * sin;
            double anchorWorldY = _resizeStartBoundsY + _resizeStartYc +
                                  anchorOffsetX * sin + anchorOffsetY * cos;

            double newXc = fractionX * newWidth;
            double newYc = fractionY * newHeight;

            double newAnchorLocalX = sx > 0
                ? 0
                : (sx < 0 ? newWidth : newWidth / 2.0);
            double newAnchorLocalY = sy > 0
                ? 0
                : (sy < 0 ? newHeight : newHeight / 2.0);

            double newAnchorOffsetX = newAnchorLocalX - newXc;
            double newAnchorOffsetY = newAnchorLocalY - newYc;

            double newLeft = anchorWorldX - newXc -
                             (newAnchorOffsetX * cos - newAnchorOffsetY * sin);
            double newTop = anchorWorldY - newYc -
                            (newAnchorOffsetX * sin + newAnchorOffsetY * cos);

            arrow.Width = newWidth;
            arrow.Height = newHeight;
            arrow.Xc = newXc;
            arrow.Yc = newYc;
            arrow.X = newLeft + newXc;
            arrow.Y = newTop + newYc;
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
                double? oldXc = null;
                double? oldYc = null;
                double? newXc = null;
                double? newYc = null;

                if (element is ArrowElement arrow)
                {
                    oldXc = _resizeStartXc;
                    oldYc = _resizeStartYc;
                    newXc = arrow.Xc;
                    newYc = arrow.Yc;
                }

                var command = new Services.Commands.ResizeElement(
                    element,
                    _resizeStartX, _resizeStartY, _resizeStartWidth, _resizeStartHeight,
                    element.X, element.Y, element.Width, element.Height,
                    oldXc, oldYc, newXc, newYc
                );

                _viewModel.Project.History.Execute(command);
            }

            _resizeHandleIndex = -1;
            HideSnapGuides();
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
        /// Подписывается на маркеры рамки картинки BAR_T.
        /// </summary>
        private void SubscribeToBarTImageFrame()
        {
            foreach (var handle in BarTImageFrameControl.Handles)
            {
                handle.PointerPressed += OnBarTImageResizeHandlePressed;
                handle.PointerMoved += OnBarTImageResizeHandleMoved;
                handle.PointerReleased += OnBarTImageResizeHandleReleased;
            }

            var rotateHandle = BarTImageFrameControl.RotateHandle;
            if (rotateHandle != null)
            {
                rotateHandle.PointerPressed += OnBarTImageRotateHandlePressed;
                rotateHandle.PointerMoved += OnBarTImageRotateHandleMoved;
                rotateHandle.PointerReleased += OnBarTImageRotateHandleReleased;
            }
        }

        /// <summary>
        /// Подписывается на маркеры рамки заливки BAR_L.
        /// </summary>
        private void SubscribeToBarLFillFrame()
        {
            foreach (var handle in BarLFillFrameControl.Handles)
            {
                handle.PointerPressed += OnBarLFillResizeHandlePressed;
                handle.PointerMoved += OnBarLFillResizeHandleMoved;
                handle.PointerReleased += OnBarLFillResizeHandleReleased;
            }
        }

        private void OnBarLFillResizeHandlePressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is not Border handle) return;
            if (_viewModel?.SelectedElement is not BarLElement barL) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;
            if (handle.Tag is not int handleIndex) return;

            _barLFillResizeHandleIndex = handleIndex;
            _barLFillResizeStartMouse = e.GetPosition(ElementsCanvas);
            _barLFillStartWidth = GetBarLFillWidth(barL);
            _barLFillStartHeight = GetBarLFillHeight(barL);

            e.Pointer.Capture(handle);
            e.Handled = true;
        }

        private void OnBarLFillResizeHandleMoved(object? sender, PointerEventArgs e)
        {
            if (_barLFillResizeHandleIndex < 0) return;
            if (_viewModel?.SelectedElement is not BarLElement barL) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            var currentMouse = e.GetPosition(ElementsCanvas);
            double deltaX = currentMouse.X - _barLFillResizeStartMouse.X;
            double deltaY = currentMouse.Y - _barLFillResizeStartMouse.Y;

            var (sx, sy) = GetResizeDirection(_barLFillResizeHandleIndex);

            const double minSize = 4.0;
            barL.FillWidth = Math.Max(minSize, _barLFillStartWidth + sx * deltaX);
            barL.FillHeight = Math.Max(minSize, _barLFillStartHeight + sy * deltaY);

            e.Handled = true;
        }

        private void OnBarLFillResizeHandleReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_barLFillResizeHandleIndex < 0 ||
                _viewModel?.SelectedElement is not BarLElement barL)
            {
                return;
            }

            double widthDelta = Math.Abs(barL.FillWidth - _barLFillStartWidth);
            double heightDelta = Math.Abs(barL.FillHeight - _barLFillStartHeight);

            if (widthDelta > 0.5 || heightDelta > 0.5)
            {
                var command = new Services.Commands.ResizeBarLFill(
                    barL,
                    _barLFillStartWidth,
                    _barLFillStartHeight,
                    barL.FillWidth,
                    barL.FillHeight);

                _viewModel.Project.History.Execute(command);
            }

            _barLFillResizeHandleIndex = -1;
            e.Pointer.Capture(null);
            e.Handled = true;
        }

        private void OnBarTImageResizeHandlePressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is not Border handle) return;
            if (_viewModel?.SelectedElement is not BarTElement barT) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;
            if (handle.Tag is not int handleIndex) return;

            _barTImageResizeHandleIndex = handleIndex;
            _barTImageResizeStartMouse = e.GetPosition(ElementsCanvas);
            _barTImageStartWidth = barT.ImageWidth;
            _barTImageStartHeight = barT.ImageHeight;
            _barTImageStartRotation = barT.ImageRotation;

            e.Pointer.Capture(handle);
            e.Handled = true;
        }

        private void OnBarTImageResizeHandleMoved(object? sender, PointerEventArgs e)
        {
            if (_barTImageResizeHandleIndex < 0) return;
            if (_viewModel?.SelectedElement is not BarTElement barT) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            var currentMouse = e.GetPosition(ElementsCanvas);
            double deltaX = currentMouse.X - _barTImageResizeStartMouse.X;
            double deltaY = currentMouse.Y - _barTImageResizeStartMouse.Y;

            double theta = barT.ImageRotation * Math.PI / 180.0;
            double cos = Math.Cos(theta);
            double sin = Math.Sin(theta);

            double localDeltaX = deltaX * cos + deltaY * sin;
            double localDeltaY = -deltaX * sin + deltaY * cos;

            var (sx, sy) = GetResizeDirection(_barTImageResizeHandleIndex);

            const double minSize = 4.0;
            double newWidth = Math.Max(minSize, _barTImageStartWidth + sx * localDeltaX);
            double newHeight = Math.Max(minSize, _barTImageStartHeight + sy * localDeltaY);

            barT.ImageWidth = newWidth;
            barT.ImageHeight = newHeight;

            e.Handled = true;
        }

        private void OnBarTImageResizeHandleReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_barTImageResizeHandleIndex < 0 ||
                _viewModel?.SelectedElement is not BarTElement barT)
            {
                return;
            }

            double widthDelta = Math.Abs(barT.ImageWidth - _barTImageStartWidth);
            double heightDelta = Math.Abs(barT.ImageHeight - _barTImageStartHeight);

            if (widthDelta > 0.5 || heightDelta > 0.5)
            {
                var command = new Services.Commands.TransformBarTImage(
                    barT,
                    _barTImageStartWidth,
                    _barTImageStartHeight,
                    _barTImageStartRotation,
                    barT.ImageWidth,
                    barT.ImageHeight,
                    barT.ImageRotation);

                _viewModel.Project.History.Execute(command);
            }

            _barTImageResizeHandleIndex = -1;
            e.Pointer.Capture(null);
            e.Handled = true;
        }

        private void OnBarTImageRotateHandlePressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is not Border handle) return;
            if (_viewModel?.SelectedElement is not BarTElement barT) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            _isBarTImageRotating = true;
            _barTImageStartWidth = barT.ImageWidth;
            _barTImageStartHeight = barT.ImageHeight;
            _barTImageRotateStartAngle = barT.ImageRotation;
            _barTImageRotateCenter = GetBarTImageCenter(barT);
            _barTImageRotateStartPointerAngle = GetAngleFromCenter(
                _barTImageRotateCenter,
                e.GetPosition(ElementsCanvas));

            e.Pointer.Capture(handle);
            e.Handled = true;
        }

        private void OnBarTImageRotateHandleMoved(object? sender, PointerEventArgs e)
        {
            if (!_isBarTImageRotating ||
                _viewModel?.SelectedElement is not BarTElement barT)
            {
                return;
            }

            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            double pointerAngle = GetAngleFromCenter(
                _barTImageRotateCenter,
                e.GetPosition(ElementsCanvas));
            double delta = NormalizeAngleDelta(pointerAngle - _barTImageRotateStartPointerAngle);
            double newRotation = NormalizeRotation(_barTImageRotateStartAngle + delta);

            barT.ImageRotation = Math.Round(newRotation, 1);
            e.Handled = true;
        }

        private void OnBarTImageRotateHandleReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!_isBarTImageRotating ||
                _viewModel?.SelectedElement is not BarTElement barT)
            {
                return;
            }

            double delta = Math.Abs(barT.ImageRotation - _barTImageRotateStartAngle);
            if (delta > 180) delta = 360 - delta;

            if (delta > 0.5)
            {
                var command = new Services.Commands.TransformBarTImage(
                    barT,
                    _barTImageStartWidth,
                    _barTImageStartHeight,
                    _barTImageRotateStartAngle,
                    barT.ImageWidth,
                    barT.ImageHeight,
                    barT.ImageRotation);

                _viewModel.Project.History.Execute(command);
            }

            _isBarTImageRotating = false;
            e.Pointer.Capture(null);
            e.Handled = true;
        }

        private static Point GetBarTImageCenter(BarTElement barT)
        {
            var (left, top) = GetBarTImageTopLeft(barT);
            return new Point(
                left + barT.ImageWidth / 2.0,
                top + barT.ImageHeight / 2.0);
        }

        private static double GetAngleFromCenter(Point center, Point pointer)
        {
            double dx = pointer.X - center.X;
            double dy = pointer.Y - center.Y;
            return Math.Atan2(dy, dx) * (180.0 / Math.PI) + 90.0;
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
            _rotateStartPointerAngle = GetPointerAngle(
                _viewModel.SelectedElement!,
                e.GetPosition(ElementsCanvas));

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
            double currentPointerAngle = GetPointerAngle(
                element!,
                e.GetPosition(ElementsCanvas));

            double delta = NormalizeAngleDelta(currentPointerAngle - _rotateStartPointerAngle);
            double newRotation = NormalizeRotation(_rotateStartAngle + delta);

            rotatable.Rotation = Math.Round(newRotation, 1);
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
        /// Создаёт визуальное представление изображения стрелки.
        /// </summary>
        private Control CreateArrowVisual(ArrowElement element)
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
        /// Создаёт визуальное представление BAR_T: картинка, перемещаемая
        /// по диапазону и, при необходимости, перекрашенная.
        /// </summary>
        private Control CreateBarTVisual(BarTElement element)
        {
            var asset = _viewModel?.Assets.FindImageById(element.ImageAssetId);

            if (asset?.PreviewImage is not { } bitmap)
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
            Control imageVisual;
            double imageWidth = element.ImageWidth > 0
                ? element.ImageWidth
                : bitmap.Size.Width;
            double imageHeight = element.ImageHeight > 0
                ? element.ImageHeight
                : bitmap.Size.Height;

            if (element.ReColor && colorAsset?.Brush is { } brush)
            {
                imageVisual = new Border
                {
                    Width = imageWidth,
                    Height = imageHeight,
                    Background = brush,
                    OpacityMask = new ImageBrush
                    {
                        Source = bitmap,
                        Stretch = Stretch.Fill
                    },
                    IsHitTestVisible = false
                };
            }
            else
            {
                imageVisual = new Image
                {
                    Source = bitmap,
                    Width = imageWidth,
                    Height = imageHeight,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }

            imageVisual.RenderTransform = new RotateTransform(element.ImageRotation);
            imageVisual.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

            double progress = RangePreviewService.GetProgress(element);
            var (markerLeft, markerTop) = element.GetImageTopLeft(progress);

            var canvas = new Canvas
            {
                Width = element.Width,
                Height = element.Height,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(imageVisual, markerLeft - element.X);
            Canvas.SetTop(imageVisual, markerTop - element.Y);

            canvas.Children.Add(imageVisual);
            return canvas;
        }

        /// <summary>
        /// Создаёт визуальное представление BAR_L: фон и заливка,
        /// обрезанная по прогрессу тестового входа.
        /// </summary>
        private Control CreateBarLVisual(BarLElement element)
        {
            var image1 = _viewModel?.Assets.FindImageById(element.Image1AssetId)?.PreviewImage;
            var image2 = _viewModel?.Assets.FindImageById(element.Image2AssetId)?.PreviewImage;

            if (image1 is null && image2 is null)
            {
                return new TextBlock
                {
                    Text = "Нет изображения",
                    Foreground = Brushes.Gray,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            var canvas = new Canvas
            {
                Width = element.Width,
                Height = element.Height,
                IsHitTestVisible = false
            };

            if (image1 is not null)
            {
                var background = new Image
                {
                    Source = image1,
                    Width = element.Width,
                    Height = element.Height,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };

                Canvas.SetLeft(background, 0);
                Canvas.SetTop(background, 0);
                canvas.Children.Add(background);
            }

            if (image2 is not null)
            {
                double progress = RangePreviewService.GetProgress(element);
                double fillWidth = element.FillWidth > 0
                    ? element.FillWidth
                    : image2.Size.Width;
                double fillHeight = element.FillHeight > 0
                    ? element.FillHeight
                    : image2.Size.Height;

                var fill = new Image
                {
                    Source = image2,
                    Width = fillWidth,
                    Height = fillHeight,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };

                fill.Clip = element.Orientation == BarOrientation.Horizontal
                    ? new RectangleGeometry(new Rect(0, 0, fillWidth * progress, fillHeight))
                    : new RectangleGeometry(
                        new Rect(0, fillHeight * (1 - progress), fillWidth, fillHeight * progress));

                Canvas.SetLeft(fill, 0);
                Canvas.SetTop(fill, 0);
                canvas.Children.Add(fill);
            }

            return canvas;
        }

        /// <summary>
        /// Создаёт визуальное представление BAR_S: дугу или полосу,
        /// разделённую на две части точкой текущего значения.
        /// Цвета не накладываются друг на друга.
        /// </summary>
        private Control CreateBarSVisual(BarSElement element)
        {
            IBrush color1 = _viewModel?.Assets.FindColorById(element.Color1AssetId)?.Brush
                ?? new SolidColorBrush(Color.Parse("#4A90E2"));
            IBrush color2 = _viewModel?.Assets.FindColorById(element.Color2AssetId)?.Brush
                ?? new SolidColorBrush(Color.Parse("#3A3A3A"));

            double thickness = Math.Max(1, element.Width);
            double size = Math.Max(1, element.Height);
            double progress = RangePreviewService.GetProgress(element);

            if (element.BarType == BarType.Circular)
            {
                // H — внешний радиус дуги, W уходит только внутрь.
                double outerRadius = size;
                double canvasSize = outerRadius * 2.0;
                double center = outerRadius;

                var canvas = new Canvas
                {
                    Width = canvasSize,
                    Height = canvasSize,
                    IsHitTestVisible = false
                };

                // На дисплее такой BAR_S не отображается вообще.
                if (element.LastAngle < element.FirstAngle)
                    return canvas;

                double sweep = Math.Clamp(
                    element.LastAngle - element.FirstAngle,
                    -359.999,
                    359.999);

                if (Math.Abs(sweep) >= 0.01)
                {
                    double valueSweep = sweep * progress;
                    double remainingSweep = sweep - valueSweep;

                    // При инвертированном диапазоне входов дисплей меняет
                    // цвета частей местами относительно обычного режима.
                    bool invertedInput = element.LastInput < element.FirstInput;
                    IBrush valueBrush = invertedInput ? color1 : color2;
                    IBrush remainderBrush = invertedInput ? color2 : color1;

                    double arcThickness = Math.Clamp(
                        thickness,
                        1,
                        Math.Max(1, size * 2.0 - 1.0));
                    double arcRadius = Math.Max(
                        0.5,
                        size - arcThickness / 2.0);

                    if (Math.Abs(valueSweep) >= 0.01)
                    {
                        canvas.Children.Add(CreateArcVisual(
                            center, center, arcRadius,
                            element.FirstAngle, valueSweep,
                            arcThickness, valueBrush));
                    }

                    if (Math.Abs(remainingSweep) >= 0.01)
                    {
                        canvas.Children.Add(CreateArcVisual(
                            center, center, arcRadius,
                            element.FirstAngle + valueSweep,
                            remainingSweep, arcThickness, remainderBrush));
                    }
                }

                return canvas;
            }

            if (element.BarType == BarType.Horizontal)
            {
                var canvas = new Canvas
                {
                    Width = size,
                    Height = thickness,
                    IsHitTestVisible = false
                };

                double valueWidth = size * progress;
                double remainingWidth = size - valueWidth;

                if (valueWidth > 0)
                {
                    canvas.Children.Add(new Rectangle
                    {
                        Width = valueWidth,
                        Height = thickness,
                        Fill = color1,
                        IsHitTestVisible = false
                    });
                }

                if (remainingWidth > 0)
                {
                    var remaining = new Rectangle
                    {
                        Width = remainingWidth,
                        Height = thickness,
                        Fill = color2,
                        IsHitTestVisible = false
                    };

                    Canvas.SetLeft(remaining, valueWidth);
                    canvas.Children.Add(remaining);
                }

                return canvas;
            }

            var vertical = new Canvas
            {
                Width = thickness,
                Height = size,
                IsHitTestVisible = false
            };

            double valueHeight = size * progress;
            double remainingHeight = size - valueHeight;

            if (remainingHeight > 0)
            {
                vertical.Children.Add(new Rectangle
                {
                    Width = thickness,
                    Height = remainingHeight,
                    Fill = color2,
                    IsHitTestVisible = false
                });
            }

            if (valueHeight > 0)
            {
                var fill = new Rectangle
                {
                    Width = thickness,
                    Height = valueHeight,
                    Fill = color1,
                    IsHitTestVisible = false
                };

                Canvas.SetTop(fill, remainingHeight);
                vertical.Children.Add(fill);
            }

            return vertical;
        }

        /// <summary>
        /// Создаёт дугу как обводку окружности. Угол 0 — вверх,
        /// положительное направление — по часовой стрелке.
        /// </summary>
        private static Path CreateArcVisual(
            double centerX,
            double centerY,
            double radius,
            double startAngle,
            double sweep,
            double thickness,
            IBrush brush)
        {
            var figure = new PathFigure
            {
                StartPoint = PointOnCircle(centerX, centerY, radius, startAngle),
                IsClosed = false,
                IsFilled = false
            };

            figure.Segments!.Add(new ArcSegment
            {
                Point = PointOnCircle(centerX, centerY, radius, startAngle + sweep),
                Size = new Size(radius, radius),
                IsLargeArc = Math.Abs(sweep) > 180.0,
                SweepDirection = sweep >= 0
                    ? SweepDirection.Clockwise
                    : SweepDirection.CounterClockwise
            });

            var geometry = new PathGeometry();
            geometry.Figures!.Add(figure);

            return new Path
            {
                Data = geometry,
                Stroke = brush,
                StrokeThickness = thickness,
                StrokeLineCap = PenLineCap.Flat,
                IsHitTestVisible = false
            };
        }

        /// <summary>
        /// Точка на окружности для угла, отсчитанного вверх по часовой стрелке.
        /// </summary>
        private static Point PointOnCircle(
            double centerX,
            double centerY,
            double radius,
            double angleDegrees)
        {
            double radians = angleDegrees * Math.PI / 180.0;
            return new Point(
                centerX + Math.Sin(radians) * radius,
                centerY - Math.Cos(radians) * radius);
        }

        /// <summary>
        /// Создаёт визуальное представление шкалы TICKS: изображения делений
        /// по дуге или вдоль линии, с опциональной перекраской.
        /// </summary>
        private Control CreateTicksVisual(TicksElement element)
        {
            var asset = _viewModel?.Assets.FindImageById(element.ImageAssetId);
            if (asset?.PreviewImage is not { } bitmap)
            {
                return new TextBlock
                {
                    Text = "Нет изображения",
                    Foreground = Brushes.Gray,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            double imageWidth = element.ImageWidth > 0
                ? element.ImageWidth
                : bitmap.Size.Width;
            double imageHeight = element.ImageHeight > 0
                ? element.ImageHeight
                : bitmap.Size.Height;

            IBrush? tintBrush = element.ReColor
                ? _viewModel?.Assets.FindColorById(element.ColorAssetId)?.Brush
                : null;

            var bounds = ElementGeometry.GetBounds(element);
            var canvas = new Canvas
            {
                Width = bounds.Width,
                Height = bounds.Height,
                IsHitTestVisible = false
            };

            int divider = element.Divider;
            if (divider < 1)
                return canvas;

            double radius = Math.Max(1, element.Yc);
            double centerX = bounds.Width / 2.0;
            double centerY = bounds.Height / 2.0;

            for (int i = 0; i <= divider; i++)
            {
                double t = i / (double)divider;
                var tick = CreateTickVisual(asset, imageWidth, imageHeight, tintBrush);

                double x;
                double y;
                double rotation;

                if (element.ScaleType == BarType.Circular)
                {
                    double angle = element.FirstValue +
                                   (element.LastValue - element.FirstValue) * t;
                    double radians = angle * Math.PI / 180.0;

                    // Радиус задаёт внешнюю границу шкалы, как у BAR_S.
                    // Центр картинки деления сдвигается внутрь на её
                    // половину по радиусу.
                    double tickRadius = Math.Max(0, radius - imageHeight / 2.0);

                    x = centerX + Math.Sin(radians) * tickRadius;
                    y = centerY - Math.Cos(radians) * tickRadius;
                    rotation = angle;
                }
                else if (element.ScaleType == BarType.Horizontal)
                {
                    x = centerX - radius + radius * 2.0 * t;
                    y = centerY;
                    rotation = 0;
                }
                else
                {
                    x = centerX;
                    y = centerY - radius + radius * 2.0 * t;
                    rotation = 90;
                }

                tick.RenderTransform = new RotateTransform(rotation);
                tick.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

                Canvas.SetLeft(tick, x - imageWidth / 2.0);
                Canvas.SetTop(tick, y - imageHeight / 2.0);
                canvas.Children.Add(tick);
            }

            return canvas;
        }

        /// <summary>
        /// Создаёт одно изображение деления с перекраской по альфа-каналу.
        /// </summary>
        private static Control CreateTickVisual(
            ImageAsset asset,
            double width,
            double height,
            IBrush? tintBrush)
        {
            var bitmap = asset.PreviewImage!;

            if (tintBrush is not null)
            {
                return new Border
                {
                    Width = width,
                    Height = height,
                    Background = tintBrush,
                    OpacityMask = new ImageBrush
                    {
                        Source = bitmap,
                        Stretch = Stretch.Fill
                    },
                    IsHitTestVisible = false
                };
            }

            return new Image
            {
                Source = bitmap,
                Width = width,
                Height = height,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false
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
            _digitPreviewTexts[element] = text;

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
        /// Возвращает угол отображения элемента с учётом сигнального
        /// предпросмотра ARROW.
        /// </summary>
        private static double GetDisplayRotation(Element element) => element switch
        {
            ArrowElement arrow => ArrowPreviewService.GetDisplayAngle(arrow),
            IRotatable rotatable => rotatable.Rotation,
            _ => 0
        };

        /// <summary>
        /// Точка, вокруг которой вращается элемент.
        /// У ARROW это X/Y на холсте; у остальных — центр рамки.
        /// </summary>
        private static Point GetRotationCenter(Element element)
        {
            if (element.Anchor == ElementAnchor.Pivot)
                return new Point(element.X, element.Y);

            return new Point(
                element.X + element.Width / 2.0,
                element.Y + element.Height / 2.0);
        }

        /// <summary>
        /// Угол указателя относительно точки вращения, отсчитанный от
        /// вертикали вверх по часовой стрелке.
        /// </summary>
        private static double GetPointerAngle(Element element, Point pointer)
        {
            var center = GetRotationCenter(element);
            double dx = pointer.X - center.X;
            double dy = pointer.Y - center.Y;

            return Math.Atan2(dy, dx) * (180.0 / Math.PI) + 90.0;
        }

        private static double NormalizeAngleDelta(double delta)
        {
            while (delta > 180.0) delta -= 360.0;
            while (delta <= -180.0) delta += 360.0;
            return delta;
        }

        private static double NormalizeRotation(double rotation)
        {
            double result = rotation % 360.0;
            if (result < 0) result += 360.0;
            return result;
        }

        /// <summary>
        /// Возвращает точку вращения внутри рамки элемента.
        /// </summary>
        private static RelativePoint GetRotationOrigin(Element element)
        {
            if (element is ArrowElement arrow &&
                arrow.Width > 0 &&
                arrow.Height > 0)
            {
                return new RelativePoint(
                    arrow.Xc / arrow.Width,
                    arrow.Yc / arrow.Height,
                    RelativeUnit.Relative);
            }

            return new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        }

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