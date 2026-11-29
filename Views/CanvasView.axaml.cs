// ============================================================================
// CanvasView.axaml.cs
// ============================================================================
// Часть partial-класса CanvasView.
//
// Автор: Likus
// 29.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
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
        private readonly List<(Element Element, double StartX, double StartY)> _dragElements = new();

        private Rectangle? _marquee;
        private bool _isMarqueeSelecting;
        private Point _marqueeStart;
        private readonly List<Element> _marqueeBaseSelection = new();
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
        private bool _spacePanPressed;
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

            ActualThemeVariantChanged += (_, _) =>
            {
                TopRuler.InvalidateVisual();
                LeftRuler.InvalidateVisual();
            };

            _systemClockTimer.Tick += OnSystemClockTick;

            BarLFillFrameControl.SetAccent(Color.Parse("#FF9F43"));
            BarLFillFrameControl.SetHandleInset(-8);

            CreateArrowGuide();
            CreateSnapGuides();
            CreateMarquee();

            ElementsCanvas.PointerPressed += OnCanvasClicked;
            ElementsCanvas.PointerMoved += OnCanvasPointerMoved;
            ElementsCanvas.PointerReleased += OnCanvasPointerReleased;
            SubscribeToResizeHandles();
            SubscribeToRotateHandle();
            SubscribeToBarTImageFrame();
            SubscribeToBarLFillFrame();

            Viewport.PointerWheelChanged += OnViewportWheel;
            Viewport.AddHandler(
                PointerPressedEvent,
                OnViewportPointerPressed,
                RoutingStrategies.Tunnel);
            Viewport.AddHandler(
                PointerMovedEvent,
                OnViewportPointerMoved,
                RoutingStrategies.Tunnel);
            Viewport.AddHandler(
                PointerReleasedEvent,
                OnViewportPointerReleased,
                RoutingStrategies.Tunnel);
            Viewport.SizeChanged += OnViewportSizeChanged;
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
        /// Сбрасывает выделение и начинает рамку выделения.
        /// </summary>
        private void OnCanvasClicked(object? sender, PointerPressedEventArgs e)
        {
            if (_viewModel == null) return;

            if (e.Source != ElementsCanvas)
                return;

            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed)
                return;

            if (_viewModel.EditorVM.SelectedElement is ArrowElement arrow &&
                TryBeginArrowHandleDrag(arrow, e.GetPosition(ElementsCanvas), e))
            {
                return;
            }

            bool additive = (e.KeyModifiers & KeyModifiers.Control) != 0;

            BeginMarqueeSelection(e.GetPosition(ElementsCanvas), additive);

            e.Pointer.Capture(ElementsCanvas);
            HideSnapGuides();
            e.Handled = true;
        }

        /// <summary>
        /// Начинает рамку выделения из указанной точки холста.
        /// Точка может быть и за пределами холста — тогда рамка
        /// начинается на сером поле вокруг.
        /// </summary>
        private void BeginMarqueeSelection(Point start, bool additive)
        {
            if (_viewModel is null)
                return;

            _marqueeBaseSelection.Clear();

            if (additive)
                _marqueeBaseSelection.AddRange(_viewModel.EditorVM.SelectedElements);
            else
                _viewModel.EditorVM.ClearSelection();

            _isMarqueeSelecting = true;
            _marqueeStart = start;
            ShowMarquee(start, start);
        }

        /// <summary>
        /// Создаёт рамку выделения. Она живёт вне визуалов элементов
        /// и не участвует в экспорте.
        /// </summary>
        private void CreateMarquee()
        {
            _marquee = new Rectangle
            {
                Stroke = new SolidColorBrush(Color.Parse("#4A90E2")),
                StrokeThickness = 1,
                StrokeDashArray = new AvaloniaList<double> { 4, 3 },
                Fill = new SolidColorBrush(Color.Parse("#334A90E2")),
                IsVisible = false,
                IsHitTestVisible = false,
                ZIndex = 150
            };
        }

        private void EnsureMarquee()
        {
            if (_marquee is not null &&
                !ElementsCanvas.Children.Contains(_marquee))
            {
                ElementsCanvas.Children.Add(_marquee);
            }
        }

        private void ShowMarquee(Point start, Point current)
        {
            if (_marquee is null) return;

            EnsureMarquee();

            double x = Math.Min(start.X, current.X);
            double y = Math.Min(start.Y, current.Y);

            _marquee.Width = Math.Abs(current.X - start.X);
            _marquee.Height = Math.Abs(current.Y - start.Y);
            Canvas.SetLeft(_marquee, x);
            Canvas.SetTop(_marquee, y);
            _marquee.IsVisible = true;
        }

        private void FinishMarqueeSelection(Point current)
        {
            _isMarqueeSelecting = false;

            if (_marquee is not null)
                _marquee.IsVisible = false;

            if (_viewModel is null)
            {
                _marqueeBaseSelection.Clear();
                return;
            }

            double x = Math.Min(_marqueeStart.X, current.X);
            double y = Math.Min(_marqueeStart.Y, current.Y);
            double width = Math.Abs(current.X - _marqueeStart.X);
            double height = Math.Abs(current.Y - _marqueeStart.Y);

            var selection = _marqueeBaseSelection
                .Where(element => element.Page == _viewModel.Editor.CurrentPage)
                .ToList();

            if (width >= 2 && height >= 2)
            {
                var marquee = new Rect(x, y, width, height);

                foreach (var element in _viewModel.Editor.Elements)
                {
                    if (element.Page != _viewModel.Editor.CurrentPage)
                        continue;

                    var bounds = ElementGeometry.GetBounds(element);
                    var elementRect = new Rect(
                        bounds.X,
                        bounds.Y,
                        bounds.Width,
                        bounds.Height);

                    if (marquee.Intersects(elementRect) &&
                        !selection.Contains(element))
                    {
                        selection.Add(element);
                    }
                }
            }

            _marqueeBaseSelection.Clear();
            _viewModel.EditorVM.SelectElements(selection);
        }

        /// <summary>
        /// Перетаскивание точки вращения или наконечника на уровне холста.
        /// Работает, даже если техническая графика не получила событие мыши.
        /// </summary>
        private void OnCanvasPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_isMarqueeSelecting)
            {
                ShowMarquee(_marqueeStart, e.GetPosition(ElementsCanvas));
                e.Handled = true;
            }
            else if (_isDraggingPivot)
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
            if (_isMarqueeSelecting)
            {
                FinishMarqueeSelection(e.GetPosition(ElementsCanvas));
                e.Pointer.Capture(null);
                e.Handled = true;
            }
            else if (_isDraggingPivot)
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
                _viewModel.Editor.ElementChanged -= OnElementChanged;
                _viewModel.Editor.PropertyChanged -= OnEditorPropertyChanged;
                _viewModel.EditorVM.PropertyChanged -= OnViewModelPropertyChanged;
                _viewModel.Assets.ColorChanged -= OnColorAssetChanged;
            }

            _viewModel = DataContext as MainViewModel;
            _visualFactory = _viewModel is null
                ? null
                : new ElementVisualFactory(_viewModel.Assets);

            if (_viewModel != null)
            {
                _viewModel.Editor.ElementsCollectionChanged += OnElementsCollectionChanged;
                _viewModel.Editor.ElementChanged += OnElementChanged;
                _viewModel.Editor.PropertyChanged += OnEditorPropertyChanged;
                _viewModel.EditorVM.PropertyChanged += OnViewModelPropertyChanged;
                _viewModel.Assets.ColorChanged += OnColorAssetChanged;

                RedrawElements();
            }
        }

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            SyncElementVisuals();
        }

        /// <summary>
        /// Цвета общие: правка HEX в библиотеке меняет все элементы,
        /// которые ссылаются на этот ColorAsset.
        /// </summary>
        private void OnColorAssetChanged(object? sender, EventArgs e)
        {
            SyncElementVisuals();
        }

        private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EditorState.CurrentPage))
            {
                SyncElementVisuals();
            }
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(EditorViewModel.SelectedElement)
                or nameof(EditorViewModel.SelectedElements)
                or nameof(EditorViewModel.SelectionCount))
            {
                UpdateSelectionFrame();
            }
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

            // Толщина рамки должна убираться вместе с обводкой:
            // иначе заливка RECTANGLE занимает на 1 px меньше
            // со всех сторон, и соседние фигуры получают ложный зазор.
            visual.BorderThickness = ShowTechnicalGraphics
                ? new Thickness(1)
                : new Thickness(0);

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
        /// Прозрачность изображения-подложки на холсте.
        /// </summary>
        private static double GetElementOpacity(Element element) => element switch
        {
            ImageElement { IsTemplateOverlay: true, OverlayHidden: true } => 0.0,
            ImageElement { IsTemplateOverlay: true } => 0.4,
            _ => 1.0
        };

        private static IEnumerable<Element> OrderForDisplay(
            IEnumerable<Element> elements) =>
            elements.OrderBy(element => element switch
            {
                ImageElement { IsTemplateOverlay: true, OverlayAboveAll: false } => 0,
                ImageElement { IsTemplateOverlay: true, OverlayAboveAll: true } => 2,
                _ => 1
            });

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
                Opacity = GetElementOpacity(element),
                IsHitTestVisible = element is not ImageElement { IsTemplateOverlay: true }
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
                ElementVisualFactory.GetDisplayRotation(
                    element,
                    _isPreviewMode));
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

            if ((e.KeyModifiers & KeyModifiers.Control) != 0)
            {
                _viewModel.EditorVM.ToggleSelection(element);
                e.Handled = true;
                return;
            }

            if (element is ArrowElement arrow &&
                _viewModel.EditorVM.SelectedElement == arrow &&
                TryBeginArrowHandleDrag(arrow, e.GetPosition(ElementsCanvas), e))
            {
                return;
            }

            // Клик по элементу, который уже входит в группу, сохраняет
            // выделение — иначе группу нельзя перетащить.
            if (!_viewModel.EditorVM.SelectedElements.Contains(element))
            {
                if (!string.IsNullOrWhiteSpace(element.Group))
                {
                    var members = Services.ElementGroupService.GetGroupMembers(
                        _viewModel.Editor.Elements,
                        element);
                    _viewModel.EditorVM.SelectGroupElements(
                        element.Group,
                        members);
                }
                else
                {
                    _viewModel.EditorVM.SelectedElement = element;
                }
            }

            _draggedElement = element;
            _dragStartMouse = e.GetPosition(ElementsCanvas);
            _dragStartX = element.X;
            _dragStartY = element.Y;

            _dragElements.Clear();

            foreach (var selected in _viewModel.EditorVM.SelectedElements)
            {
                if (selected.Page == _viewModel.Editor.CurrentPage)
                    _dragElements.Add((selected, selected.X, selected.Y));
            }

            if (_dragElements.Count == 0)
                _dragElements.Add((element, element.X, element.Y));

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

            // Маркеры выделения рисуются в координатах холста,
            // но должны выглядеть одинаково при любом масштабе.
            SelectionFrameControl.SetZoom(_zoom);
            BarTImageFrameControl.SetZoom(_zoom);
            BarLFillFrameControl.SetZoom(_zoom);
            UpdateSelectionFrame();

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
