// ============================================================================
// CanvasView.Selection.cs
// ============================================================================
// Часть partial-класса CanvasView: рамка выделения и групповое
// перетаскивание элементов.
//
// Автор: Likus
// 26.11.2026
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

namespace tdg_dash_studio.Views
{
    public partial class CanvasView : UserControl
    {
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

            var editor = _viewModel?.EditorVM;
            int page = _viewModel?.Editor.CurrentPage ?? 0;

            var selection = editor?.SelectedElements
                .Where(element => element.Page == page)
                .ToList() ?? new List<Element>();

            if (selection.Count == 0)
            {
                SelectionFrameControl.IsVisible = false;
                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                UpdateArrowGuide();
                return;
            }

            if (selection.Count > 1)
            {
                // Для группы рисуем общую рамку без маркеров изменения
                // размера: групповой resize пока не поддерживается.
                var groupBounds = GetUnionBounds(selection);

                SelectionFrameControl.IsVisible = true;
                Canvas.SetLeft(SelectionFrameControl, groupBounds.X);
                Canvas.SetTop(SelectionFrameControl, groupBounds.Y);
                SelectionFrameControl.UpdateCapabilities(false, false);
                SelectionFrameControl.UpdatePosition(
                    groupBounds.Width,
                    groupBounds.Height,
                    0);

                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                SetArrowGuideVisibility(false);
                return;
            }

            var selected = selection[0];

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

        private static Rect GetUnionBounds(IReadOnlyList<Element> elements)
        {
            double left = double.MaxValue;
            double top = double.MaxValue;
            double right = double.MinValue;
            double bottom = double.MinValue;

            foreach (var element in elements)
            {
                var bounds = ElementGeometry.GetBounds(element);

                left = Math.Min(left, bounds.X);
                top = Math.Min(top, bounds.Y);
                right = Math.Max(right, bounds.X + bounds.Width);
                bottom = Math.Max(bottom, bounds.Y + bounds.Height);
            }

            return new Rect(left, top, right - left, bottom - top);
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

            double offsetX = x - _dragStartX;
            double offsetY = y - _dragStartY;

            foreach (var item in _dragElements)
            {
                item.Element.X = item.StartX + offsetX;
                item.Element.Y = item.StartY + offsetY;
            }
        }

        /// <summary>
        /// Завершение перетаскивания элемента.
        /// </summary>
        private void OnElementDragEnded(PointerReleasedEventArgs e)
        {
            if (_draggedElement == null || _viewModel == null) return;

            bool moved = _dragElements.Any(item =>
                Math.Abs(item.Element.X - item.StartX) > 0.5 ||
                Math.Abs(item.Element.Y - item.StartY) > 0.5);

            if (moved)
            {
                var moves = _dragElements
                    .Select(item => (
                        item.Element,
                        item.StartX,
                        item.StartY,
                        item.Element.X,
                        item.Element.Y))
                    .ToList();

                _viewModel.Project.History.Execute(
                    new Services.Commands.MoveElements(moves));
            }

            _draggedElement = null;
            _dragElements.Clear();
            HideSnapGuides();
            e.Pointer.Capture(null);
        }
    }
}
