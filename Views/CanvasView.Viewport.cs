// ============================================================================
// CanvasView.axaml.Part2.cs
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

            if (_viewModel?.EditorVM.SelectedElement == null)
            {
                SelectionFrameControl.IsVisible = false;
                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                UpdateArrowGuide();
                return;
            }

            var selected = _viewModel.EditorVM.SelectedElement;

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
                ElementVisualFactory.GetDisplayRotation(selected),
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
            if (_viewModel?.EditorVM.SelectedElement is not BarLElement barL ||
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
            if (_viewModel?.EditorVM.SelectedElement is not BarTElement barT ||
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
            if (_viewModel?.EditorVM.SelectedElement is not ArrowElement arrow ||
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
            if (_viewModel?.EditorVM.SelectedElement is not ArrowElement arrow) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            StartPivotDrag(arrow, e.GetPosition(ElementsCanvas), e);
        }

        /// <summary>
        /// Начало перетаскивания наконечника: тестовый вход стрелки.
        /// </summary>
        private void OnArrowTipPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_viewModel?.EditorVM.SelectedElement is not ArrowElement arrow) return;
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
            if (_viewModel?.EditorVM.SelectedElement is not ArrowElement arrow)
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
            if (_viewModel?.EditorVM.SelectedElement is ArrowElement arrow)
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
            if (_viewModel?.EditorVM.SelectedElement is not ArrowElement arrow)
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
            if (_viewModel?.EditorVM.SelectedElement is ArrowElement arrow && _arrowTipChanged)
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
            if (_viewModel?.EditorVM.SelectedElement == null) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            if (handle.Tag is not int handleIndex) return;

            _resizeHandleIndex = handleIndex;
            _resizeStartMouse = e.GetPosition(ElementsCanvas);
            
            var element = _viewModel.EditorVM.SelectedElement;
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
            if (_viewModel?.EditorVM.SelectedElement == null) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            var currentMouse = e.GetPosition(ElementsCanvas);
            var deltaX = currentMouse.X - _resizeStartMouse.X;
            var deltaY = currentMouse.Y - _resizeStartMouse.Y;

            var element = _viewModel.EditorVM.SelectedElement;
            if (element is ArrowElement arrowElement)
            {
                UpdateArrowResize(arrowElement, currentMouse, e.KeyModifiers);
                return;
            }

            if (element.Anchor != ElementAnchor.TopLeft) return;

            double theta = ElementVisualFactory.GetDisplayRotation(element) * Math.PI / 180.0;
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
    }
}
