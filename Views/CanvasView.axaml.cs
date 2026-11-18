// ============================================================================
// CanvasView.axaml.cs
// ============================================================================
// Часть partial-класса CanvasView.
//
// Автор: Likus
// 18.11.2026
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
using tdg_dash_studio.Services.Rendering;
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
        private ElementVisualFactory? _visualFactory;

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
                    if (e.PropertyName == nameof(EditorViewModel.SelectedElement))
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

                if (_visualFactory is null)
                    continue;

                var digitVisual = _visualFactory.CreateDigitVisual(digit, out string digitText);
                _digitPreviewTexts[digit] = digitText;
                pair.Value.Child = digitVisual;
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
                if (_viewModel.EditorVM.SelectedElement is ArrowElement arrow &&
                    TryBeginArrowHandleDrag(arrow, e.GetPosition(ElementsCanvas), e))
                {
                    return;
                }

                _viewModel.EditorVM.SelectedElement = null;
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
            _visualFactory = _viewModel is null
                ? null
                : new ElementVisualFactory(_viewModel.Assets);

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
            if (e.PropertyName == nameof(EditorViewModel.SelectedElement))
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

            visual.RenderTransform = new RotateTransform(
                ElementVisualFactory.GetDisplayRotation(element));
            visual.RenderTransformOrigin = ElementVisualFactory.GetRotationOrigin(element);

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
                visual.Child = _visualFactory?.CreateChild(imageElement);
            }

            if (element is ArrowElement arrowElement &&
                e.PropertyName == nameof(ArrowElement.ImageAssetId))
            {
                visual.Child = _visualFactory?.CreateChild(arrowElement);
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
                visual.Child = _visualFactory?.CreateChild(barTElement);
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
                visual.Child = _visualFactory?.CreateChild(barLElement);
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
                visual.Child = _visualFactory?.CreateChild(barSElement);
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
                visual.Child = _visualFactory?.CreateChild(ticksElement);
            }

            if (element is PictogramElement pictogram &&
                (e.PropertyName == nameof(PictogramElement.ImageAssetId) ||
                 e.PropertyName == nameof(PictogramElement.ColorAssetId)))
            {
                visual.Child = _visualFactory?.CreateChild(pictogram);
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
                visual.Child = _visualFactory?.CreateChild(textElement);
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
                if (_visualFactory?.CreateDigitVisual(digitElement, out string digitText) is { } digitVisual)
                {
                    _digitPreviewTexts[digitElement] = digitText;
                    visual.Child = digitVisual;
                }
            }

            if (e.PropertyName == nameof(RectangleElement.ColorAssetId) ||
                e.PropertyName == nameof(RectangleElement.SecondaryColorAssetId) ||
                e.PropertyName == nameof(RectangleElement.FillMode))
            {
                if (element is RectangleElement rectangle)
                {
                    visual.Background = _visualFactory?.CreateRectangleBackground(rectangle) ?? Brushes.Transparent;
                }
            }

            ApplyElementVisualState(element, visual);

            if (_viewModel?.EditorVM.SelectedElement == element)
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
                visual.Background = enabled && _visualFactory is not null
                    ? _visualFactory.CreateRectangleBackground(rectangle)
                    : Brushes.Transparent;
                return;
            }

            if (visual.Child is Control child)
                child.Opacity = enabled ? 1 : 0;
        }

        /// <summary>
        /// Создаёт визуальное представление элемента.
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
                border.Background = _visualFactory?.CreateRectangleBackground(rectangle)
                    ?? Brushes.Transparent;
            }
            else if (element is DigitElement digit)
            {
                border.Background = Brushes.Transparent;
                string digitText = "";
                Control? visual = null;

                if (_visualFactory is not null)
                    visual = _visualFactory.CreateDigitVisual(digit, out digitText);

                if (visual is null)
                {
                    border.Child = CreateMissingVisual(element);
                }
                else
                {
                    _digitPreviewTexts[digit] = digitText;
                    border.Child = visual;
                }
            }
            else if (_visualFactory?.CreateChild(element) is { } child)
            {
                border.Background = Brushes.Transparent;
                border.Child = child;
            }
            else
            {
                border.Background = new SolidColorBrush(Color.Parse("#4A90E2"));
                border.Child = CreateMissingVisual(element);
            }

            Canvas.SetLeft(border, bounds.X);
            Canvas.SetTop(border, bounds.Y);
            border.RenderTransform = new RotateTransform(
                ElementVisualFactory.GetDisplayRotation(element));
            border.RenderTransformOrigin = ElementVisualFactory.GetRotationOrigin(element);

            ApplyElementVisualState(element, border);

            border.PointerPressed += (sender, e) => OnElementPointerPressed(element, border, e);
            border.PointerMoved += (sender, e) => OnElementDragMoved(e);
            border.PointerReleased += (sender, e) => OnElementDragEnded(e);

            return border;
        }

        private static Control CreateMissingVisual(Element element) => new TextBlock
        {
            Text = element.Name,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };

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
                _viewModel.EditorVM.SelectedElement == arrow &&
                TryBeginArrowHandleDrag(arrow, e.GetPosition(ElementsCanvas), e))
            {
                return;
            }

            _viewModel.EditorVM.SelectedElement = element;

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

            int currentIndex = _viewModel.EditorVM.SelectedElement != null
                ? candidates.IndexOf(_viewModel.EditorVM.SelectedElement)
                : -1;

            var next = currentIndex > 0
                ? candidates[currentIndex - 1]
                : candidates[candidates.Count - 1];

            _viewModel.EditorVM.SelectedElement = next;
            return true;
        }

        /// <summary>
        /// Проверяет попадание точки в элемент с учётом его поворота.
        /// </summary>
        private bool ContainsPoint(Element element, Point point)
        {
            var bounds = ElementGeometry.GetBounds(element);
            var rect = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);

            double rotation = ElementVisualFactory.GetDisplayRotation(element);
            if (Math.Abs(rotation) < 0.01)
                return rect.Contains(point);

            var origin = ElementVisualFactory.GetRotationOrigin(element);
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
    }
}
