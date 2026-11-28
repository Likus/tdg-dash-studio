// ============================================================================
// LogicEditorWindow.Drag.cs
// ============================================================================
// Выделение и перетаскивание нод в редакторе логики.
// Рамка на пустом месте выделяет ноды, Ctrl+рамка добавляет к выделению.
// Ctrl+клик добавляет или убирает ноду из выделения; групповое
// перетаскивание двигает все выбранные ноды на один шаг.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow
    {
        private bool _isMarqueeSelecting;
        private Point _marqueeStart;
        private Rectangle? _marqueeRect;
        private readonly HashSet<string> _marqueeBaseIds = new();
        private void OnNodePressed(LogicNode node, PointerPressedEventArgs e)
        {
            var point = e.GetCurrentPoint(GraphCanvas);

            if (point.Properties.IsRightButtonPressed)
            {
                SelectSingleNode(node);
                GraphCanvas.Focus();
                UpdateInspector();
                UpdateSelectionVisual();
                RedrawLinks();
                return;
            }

            if (!point.Properties.IsLeftButtonPressed)
                return;

            bool additive = (e.KeyModifiers & KeyModifiers.Control) != 0;

            if (additive)
            {
                ToggleNodeSelection(node);
                GraphCanvas.Focus();
                UpdateInspector();
                UpdateSelectionVisual();
                RedrawLinks();
                e.Handled = true;
                return;
            }

            if (!IsNodeSelected(node))
                SelectSingleNode(node);

            _selectedNode = node;

            if (!IsDraggable(node))
            {
                GraphCanvas.Focus();
                Rebuild();
                e.Handled = true;
                return;
            }

            _draggedNode = node;
            _draggedGroup = _nodeGroups.TryGetValue(node.Id, out var group)
                ? group
                : null;
            _dragStartPointer = point.Position;
            _dragStartX = node.X;
            _dragStartY = node.Y;

            _draggedNodes.Clear();

            foreach (var selected in _vm.Logic.Nodes.Where(item =>
                         IsNodeSelected(item) && IsDraggable(item)))
            {
                if (_nodeGroups.TryGetValue(selected.Id, out var selectedGroup))
                {
                    _draggedNodes.Add((
                        selected,
                        selectedGroup,
                        selected.X,
                        selected.Y));
                }
            }

            if (_draggedNodes.Count == 0 && _draggedGroup is not null)
                _draggedNodes.Add((node, _draggedGroup, node.X, node.Y));

            GraphCanvas.Focus();
            UpdateInspector();
            UpdateSelectionVisual();
            RedrawLinks();
            UpdatePortHighlights(GetNodeValueType(node));
            e.Pointer.Capture(GraphCanvas);
            e.Handled = true;
        }

        private bool IsDraggable(LogicNode node) =>
            !node.IsFixed || node.Kind == LogicNodeKind.ElementSink;

        private void OnGraphPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_isMarqueeSelecting)
            {
                UpdateMarquee(e.GetPosition(GraphCanvas));
                e.Handled = true;
                return;
            }

            if (_connectionDragSource is not null && _connectionDragPort is not null)
            {
                var previewPoint = e.GetPosition(GraphCanvas);
                UpdateConnectionPreview(previewPoint);
                UpdatePortHighlights(_connectionDragPort.ValueType);
                e.Handled = true;
                return;
            }

            if (_draggedNode is not null &&
                _draggedGroup is not null &&
                _draggedNodes.Count > 0)
            {
                var pointer = e.GetPosition(GraphCanvas);
                double newX = Math.Max(
                    0,
                    _dragStartX + pointer.X - _dragStartPointer.X);
                double newY = Math.Max(
                    0,
                    _dragStartY + pointer.Y - _dragStartPointer.Y);

                SnapToConnectedInput(_draggedNode, ref newX, ref newY);

                if (!_vm.Logic.Connections.Any(connection =>
                        connection.SourceNodeId == _draggedNode.Id))
                {
                    SnapToClosestInput(_draggedNode, ref newX, ref newY);
                }

                double deltaX = newX - _dragStartX;
                double deltaY = newY - _dragStartY;
                bool moved = Math.Abs(deltaX) > 0.01 ||
                             Math.Abs(deltaY) > 0.01;

                if (moved)
                {
                    double previousPrimaryX = _draggedNode.X;
                    double previousPrimaryY = _draggedNode.Y;

                    foreach (var item in _draggedNodes)
                    {
                        item.Node.X = Math.Max(0, item.X + deltaX);
                        item.Node.Y = Math.Max(0, item.Y + deltaY);
                        item.Node.HasManualPosition = true;

                        Canvas.SetLeft(item.Group, item.Node.X);
                        Canvas.SetTop(item.Group, item.Node.Y);
                    }

                    if (_draggedNodes.Count == 1)
                    {
                        MoveAttachedSources(
                            _draggedNode,
                            _draggedNode.X - previousPrimaryX,
                            _draggedNode.Y - previousPrimaryY);
                    }
                }

                GrowCanvasToContent();
                RedrawLinks();
                UpdateMiniMap();
                UpdatePortHighlights(GetNodeValueType(_draggedNode));
                return;
            }

            if (_isPaletteDragging)
            {
                UpdatePalettePreview(e.GetPosition(GraphCanvas));
                UpdatePortHighlights(GetKindValueType(_paletteKind));
            }
        }

        private void OnGraphPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_isMarqueeSelecting)
            {
                UpdateMarquee(e.GetPosition(GraphCanvas));
                FinishMarquee();
                e.Pointer.Capture(null);
                e.Handled = true;
                return;
            }

            if (_connectionDragSource is not null && _connectionDragPort is not null)
            {
                FinishConnectionDrag(e.GetPosition(GraphCanvas));
                e.Pointer.Capture(null);
                ClearPortHighlights();
                e.Handled = true;
                return;
            }

            if (_draggedNode is not null)
            {
                var draggedSource = _draggedNode;
                var sourcePort = draggedSource.Outputs.FirstOrDefault();
                var sourceType = sourcePort?.ValueType ?? LogicValueType.Any;
                var outputPoint = GetOutputPoint(draggedSource);
                var pointer = e.GetPosition(GraphCanvas);

                var dragTarget = FindSinkAtPoint(pointer, sourceType);
                if (dragTarget.Node is null || dragTarget.Port is null)
                    dragTarget = FindClosestInput(outputPoint, sourceType);

                bool moved = _draggedNodes.Any(item =>
                    Math.Abs(item.Node.X - item.X) > 0.01 ||
                    Math.Abs(item.Node.Y - item.Y) > 0.01);

                _draggedNode = null;
                _draggedGroup = null;
                _draggedNodes.Clear();
                e.Pointer.Capture(null);
                ClearPortHighlights();

                if (sourcePort is not null &&
                    dragTarget.Node is not null &&
                    dragTarget.Port is not null)
                {
                    _vm.Logic.Connect(
                        draggedSource,
                        sourcePort,
                        dragTarget.Node,
                        dragTarget.Port);
                }
                else if (moved)
                {
                    _vm.Logic.NotifyChanged();
                }

                e.Handled = true;
                return;
            }

            if (!_isPaletteDragging)
                return;

            var dropPoint = e.GetPosition(GraphCanvas);
            var areaPoint = e.GetPosition(GraphAreaBorder);
            bool validDrop =
                dropPoint.X >= 0 &&
                dropPoint.Y >= 0 &&
                areaPoint.X >= 0 &&
                areaPoint.Y >= 0 &&
                areaPoint.X <= GraphAreaBorder.Bounds.Width &&
                areaPoint.Y <= GraphAreaBorder.Bounds.Height;

            var paletteType = GetKindValueType(_paletteKind);
            var sourcePoint = new Point(
                _palettePreviewX + GetKindWidth(_paletteKind),
                _palettePreviewY + InputNodeHeight / 2.0);

            var target = FindSinkAtPoint(dropPoint, paletteType);
            if (target.Node is null || target.Port is null)
                target = FindClosestInput(sourcePoint, paletteType);

            double nodeX = _palettePreviewX;
            double nodeY = _palettePreviewY;

            RemovePalettePreview();
            _isPaletteDragging = false;
            e.Pointer.Capture(null);
            ClearPortHighlights();

            if (!validDrop)
            {
                e.Handled = true;
                return;
            }

            var rawInput = FindInputAtPoint(dropPoint, PortSize);
            if (rawInput.Node is not null &&
                rawInput.Port is not null &&
                _vm.Logic.IsInputBlockedByOtherInstance(
                    rawInput.Node,
                    rawInput.Port.Id))
            {
                _vm.ShowWarning(
                    "Этот вход уже занят. Отключите его через ПКМ по порту.");
                e.Handled = true;
                return;
            }

            var node = _vm.Logic.AddInputNode(_paletteKind, nodeX, nodeY);

            if (target.Node is not null &&
                target.Port is not null &&
                node.Outputs.Count > 0)
            {
                _vm.Logic.Connect(
                    node,
                    node.Outputs[0],
                    target.Node,
                    target.Port);
            }
            else
            {
                _vm.Logic.NotifyChanged();
            }

            e.Handled = true;
        }

        private void OnGraphPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(GraphCanvas).Properties.IsLeftButtonPressed)
                return;

            if (_draggedNode is not null ||
                _isPaletteDragging ||
                _connectionDragSource is not null)
            {
                return;
            }

            StartMarquee(e);
            e.Handled = true;
        }

        /// <summary>
        /// Начинает выделение нод рамкой. Ctrl добавляет к текущему выделению.
        /// </summary>
        private void StartMarquee(PointerPressedEventArgs e)
        {
            _isMarqueeSelecting = true;
            _marqueeStart = ClampToCanvas(e.GetPosition(GraphCanvas));
            _marqueeBaseIds.Clear();

            if ((e.KeyModifiers & KeyModifiers.Control) != 0)
            {
                foreach (string id in _selectedNodeIds)
                    _marqueeBaseIds.Add(id);
            }
            else
            {
                SelectSingleNode(null);
                UpdateSelectionVisual();
                RedrawLinks();
                UpdateInspector();
            }

            _marqueeRect = new Rectangle
            {
                Stroke = new SolidColorBrush(Color.Parse("#5AB0F2")),
                StrokeThickness = 1.5,
                Fill = new SolidColorBrush(Color.FromArgb(38, 90, 176, 242)),
                IsHitTestVisible = false,
                IsVisible = false
            };

            _marqueeRect.ZIndex = 10000;
            GraphCanvas.Children.Add(_marqueeRect);
            UpdateMarquee(_marqueeStart);
            GraphCanvas.Focus();
            e.Pointer.Capture(GraphCanvas);
        }

        private void UpdateMarquee(Point current)
        {
            if (_marqueeRect is null)
                return;

            Point end = ClampToCanvas(current);
            double x = Math.Min(_marqueeStart.X, end.X);
            double y = Math.Min(_marqueeStart.Y, end.Y);
            double width = Math.Abs(end.X - _marqueeStart.X);
            double height = Math.Abs(end.Y - _marqueeStart.Y);

            Canvas.SetLeft(_marqueeRect, x);
            Canvas.SetTop(_marqueeRect, y);
            _marqueeRect.Width = width;
            _marqueeRect.Height = height;
            _marqueeRect.IsVisible = width > 2 || height > 2;

            ApplyMarqueeSelection(new Rect(x, y, width, height));
        }

        private void ApplyMarqueeSelection(Rect area)
        {
            var ids = new HashSet<string>(_marqueeBaseIds);

            foreach (var node in _vm.Logic.Nodes)
            {
                var bounds = new Rect(
                    node.X,
                    node.Y,
                    GetNodeWidth(node),
                    GetNodeHeight(node));

                if (bounds.Intersects(area))
                    ids.Add(node.Id);
            }

            _selectedNodeIds.Clear();

            foreach (string id in ids)
                _selectedNodeIds.Add(id);

            _selectedNode = _vm.Logic.Nodes
                .FirstOrDefault(node => ids.Contains(node.Id));

            UpdateSelectionVisual();
            RedrawLinks();
            UpdateInspector();
        }

        private Point ClampToCanvas(Point point) => new(
            Math.Clamp(point.X, 0, Math.Max(1, GraphCanvas.Width)),
            Math.Clamp(point.Y, 0, Math.Max(1, GraphCanvas.Height)));

        private void FinishMarquee()
        {
            _isMarqueeSelecting = false;
            _marqueeBaseIds.Clear();

            if (_marqueeRect is not null)
            {
                GraphCanvas.Children.Remove(_marqueeRect);
                _marqueeRect = null;
            }
        }

        private void OnGraphPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            _draggedNode = null;
            _draggedGroup = null;
            _draggedNodes.Clear();
            _isPaletteDragging = false;
            FinishMarquee();
            CancelConnectionDrag();
            RemovePalettePreview();
            ClearPortHighlights();
        }
    }
}
