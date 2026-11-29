// ============================================================================
// CanvasView.axaml.Part3.cs
// ============================================================================
// Часть partial-класса CanvasView.
//
// Автор: Likus
// 28.11.2026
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
        /// Привязка края при изменении размера. Для неповёрнутых
        /// элементов работает по осям холста, для повёрнутых —
        /// по мировому положению перетаскиваемого маркера.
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

            double rotation = NormalizeRotation(ElementVisualFactory.GetDisplayRotation(element));
            double threshold = SnapThresholdScreen / Math.Max(_zoom, 0.01);

            if (rotation > 0.5 && rotation < 359.5)
            {
                ApplyRotatedResizeSnapping(
                    element,
                    ref newWidth,
                    ref newHeight,
                    sx,
                    sy,
                    rotation,
                    threshold);
                return;
            }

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

        /// <summary>
        /// Привязка маркера повёрнутого элемента к ближайшей
        /// вертикальной или горизонтальной направляющей.
        /// Ширина и высота меняются так, чтобы мировая точка маркера
        /// попала на линию.
        /// </summary>
        private void ApplyRotatedResizeSnapping(
            Element element,
            ref double newWidth,
            ref double newHeight,
            int sx,
            int sy,
            double rotation,
            double threshold)
        {
            if (sx == 0 && sy == 0)
                return;

            const double minSize = 10.0;
            const double maxHandleShift = 2.0;

            double theta = rotation * Math.PI / 180.0;
            double cos = Math.Cos(theta);
            double sin = Math.Sin(theta);

            double startCenterX = _resizeStartX + _resizeStartWidth / 2.0;
            double startCenterY = _resizeStartY + _resizeStartHeight / 2.0;

            double anchorLocalX = sx > 0
                ? -_resizeStartWidth / 2.0
                : (sx < 0 ? _resizeStartWidth / 2.0 : 0);
            double anchorLocalY = sy > 0
                ? -_resizeStartHeight / 2.0
                : (sy < 0 ? _resizeStartHeight / 2.0 : 0);

            double anchorWorldX = startCenterX +
                                  anchorLocalX * cos -
                                  anchorLocalY * sin;
            double anchorWorldY = startCenterY +
                                  anchorLocalX * sin +
                                  anchorLocalY * cos;

            double handleX = anchorWorldX +
                             sx * newWidth * cos -
                             sy * newHeight * sin;
            double handleY = anchorWorldY +
                             sx * newWidth * sin +
                             sy * newHeight * cos;

            double nearestX = FindNearestTarget(
                BuildSnapTargets(element, horizontal: true),
                handleX,
                threshold);
            double nearestY = FindNearestTarget(
                BuildSnapTargets(element, horizontal: false),
                handleY,
                threshold);

            double distanceX = double.IsNaN(nearestX)
                ? double.MaxValue
                : Math.Abs(nearestX - handleX);
            double distanceY = double.IsNaN(nearestY)
                ? double.MaxValue
                : Math.Abs(nearestY - handleY);

            if (distanceX <= distanceY)
            {
                if (double.IsNaN(nearestX))
                    return;

                double delta = nearestX - handleX;

                // По X обычно двигает ширину; если ширина почти
                // перпендикулярна X, пробуем высоту.
                if (TryAdjustResizedDimension(
                        delta,
                        sx * cos,
                        ref newWidth,
                        threshold * maxHandleShift,
                        minSize) ||
                    TryAdjustResizedDimension(
                        delta,
                        -sy * sin,
                        ref newHeight,
                        threshold * maxHandleShift,
                        minSize))
                {
                    ShowSnapGuideX(nearestX);
                }

                return;
            }

            if (double.IsNaN(nearestY))
                return;

            double deltaY = nearestY - handleY;

            if (TryAdjustResizedDimension(
                    deltaY,
                    sy * cos,
                    ref newHeight,
                    threshold * maxHandleShift,
                    minSize) ||
                TryAdjustResizedDimension(
                    deltaY,
                    sx * sin,
                    ref newWidth,
                    threshold * maxHandleShift,
                    minSize))
            {
                ShowSnapGuideY(nearestY);
            }
        }

        /// <summary>
        /// Меняет размер на величину, которая сдвигает маркер на
        /// <paramref name="delta"/> по нужной оси. Слишком косое
        /// направление пропускается, чтобы маркер не прыгал.
        /// </summary>
        private static bool TryAdjustResizedDimension(
            double delta,
            double direction,
            ref double dimension,
            double maxChange,
            double minSize)
        {
            const double minDirection = 0.15;

            if (Math.Abs(direction) < minDirection)
                return false;

            double change = delta / direction;

            if (Math.Abs(change) > maxChange)
                return false;

            double candidate = Math.Max(minSize, dimension + change);

            if (Math.Abs(candidate - dimension) < 0.001)
                return false;

            dimension = candidate;
            return true;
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

            double theta = ElementVisualFactory.GetDisplayRotation(arrow) * Math.PI / 180.0;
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
            if (_resizeHandleIndex < 0 || _viewModel?.EditorVM.SelectedElement == null) return;

            var element = _viewModel.EditorVM.SelectedElement;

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
            if (_viewModel?.EditorVM.SelectedElement is not BarLElement barL) return;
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
            if (_viewModel?.EditorVM.SelectedElement is not BarLElement barL) return;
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
                _viewModel?.EditorVM.SelectedElement is not BarLElement barL)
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
            if (_viewModel?.EditorVM.SelectedElement is not BarTElement barT) return;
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
            if (_viewModel?.EditorVM.SelectedElement is not BarTElement barT) return;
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
                _viewModel?.EditorVM.SelectedElement is not BarTElement barT)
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
            if (_viewModel?.EditorVM.SelectedElement is not BarTElement barT) return;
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
                _viewModel?.EditorVM.SelectedElement is not BarTElement barT)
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
                _viewModel?.EditorVM.SelectedElement is not BarTElement barT)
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
            if (_viewModel?.EditorVM.SelectedElement is not IRotatable rotatable) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            _isRotating = true;
            _rotateStartAngle = rotatable.Rotation;
            _rotateStartPointerAngle = GetPointerAngle(
                _viewModel.EditorVM.SelectedElement!,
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
            if (!_isRotating || _viewModel?.EditorVM.SelectedElement is not IRotatable rotatable) return;
            if (!e.GetCurrentPoint(ElementsCanvas).Properties.IsLeftButtonPressed) return;

            var element = _viewModel.EditorVM.SelectedElement;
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
            if (!_isRotating || _viewModel?.EditorVM.SelectedElement is not IRotatable rotatable) return;

            var element = _viewModel.EditorVM.SelectedElement;
            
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
    }
}
