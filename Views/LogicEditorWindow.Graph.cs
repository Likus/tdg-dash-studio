// ============================================================================
// LogicEditorWindow.axaml.Part2.cs
// ============================================================================
// Часть partial-класса LogicEditorWindow.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow : Window
    {
        private Element? ElementOf(LogicNode node)
        {
            if (node.ElementId is null)
                return null;

            return _vm.Editor.Elements.FirstOrDefault(element => element.Id == node.ElementId);
        }

        private static Border CreatePortMarker(IBrush brush, bool isInput) => new()
        {
            Width = PortSize,
            Height = PortSize,
            CornerRadius = isInput
                ? new CornerRadius(4)
                : new CornerRadius(PortSize / 2.0),
            Background = brush,
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(2),
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        private void SelectNode(LogicNode node, PointerPressedEventArgs e)
        {
            _selectedNode = node;
            GraphCanvas.Focus();
            e.Handled = true;
            Rebuild();
        }

        /// <summary>
        /// Обновляет рамку выбранной ноды без перестройки холста.
        /// Нужно для ПКМ, чтобы не закрыть контекстное меню.
        /// </summary>
        private void UpdateSelectionVisual()
        {
            foreach (var pair in _nodeGroups)
            {
                var node = _vm.Logic.FindNode(pair.Key);
                if (node is null ||
                    pair.Value.Children.Count == 0 ||
                    pair.Value.Children[0] is not Border border)
                {
                    continue;
                }

                bool isSelected = _selectedNode?.Id == node.Id;
                bool isSharedPeer = IsSharedPeer(node);

                border.BorderBrush = isSelected
                    ? SelectedBorder
                    : isSharedPeer
                        ? SharedBorder
                        : GetNodeBorder(node);
                border.Background = isSharedPeer
                    ? SharedBackground
                    : GetNodeBackground(node);
                border.BorderThickness = new Thickness(isSelected ? 3 : 2);
                border.BoxShadow = GetNodeGlow(isSelected, isSharedPeer);
            }
        }

        /// <summary>
        /// Рисует линии связей для нод, которые не стыкуются вплотную,
        /// и пунктирные связи между экземплярами выбранной группы.
        /// </summary>
        private void RedrawLinks()
        {
            if (_linkLayer is null)
                return;

            _linkLayer.Children.Clear();
            _linkLayer.Width = GraphCanvas.Width;
            _linkLayer.Height = GraphCanvas.Height;

            foreach (var connection in _vm.Logic.Connections)
            {
                var source = _vm.Logic.FindNode(connection.SourceNodeId);
                var target = _vm.Logic.FindNode(connection.TargetNodeId);

                if (source is null || target is null)
                    continue;

                int index = target.Inputs.FindIndex(port =>
                    port.Id == connection.TargetPortId);

                if (index < 0)
                    continue;

                var start = GetOutputPoint(source);
                var end = new Point(target.X, GetInputY(target, index));

                if (Distance(start, end) < LinkDistance)
                    continue;

                var port = source.Outputs.FirstOrDefault(item =>
                               item.Id == connection.SourcePortId)
                           ?? source.Outputs.FirstOrDefault();

                _linkLayer.Children.Add(CreateLinkPath(
                    start,
                    end,
                    port is null ? PortAny : GetPortBrush(port),
                    opacity: 0.55));
            }

            if (_selectedNode is null)
                return;

            var selectedCenter = GetNodeCenter(_selectedNode);

            foreach (var peer in _vm.Logic.Nodes.Where(node => IsSharedPeer(node)))
            {
                _linkLayer.Children.Add(CreateLinkPath(
                    selectedCenter,
                    GetNodeCenter(peer),
                    SharedBorder,
                    opacity: 0.9,
                    dash: new AvaloniaList<double> { 4, 3 }));
            }
        }

        /// <summary>
        /// Строит плавную S-образную линию между портами.
        /// Горизонтальные контрольные точки дают предсказуемую кривую
        /// и для прямых, и для обратных связей.
        /// </summary>
        private static Path CreateLinkPath(
            Point start,
            Point end,
            IBrush stroke,
            double opacity,
            AvaloniaList<double>? dash = null)
        {
            double curve = Math.Max(40.0, Math.Abs(end.X - start.X) * 0.5);

            var figure = new PathFigure
            {
                StartPoint = start,
                IsClosed = false,
                IsFilled = false
            };

            figure.Segments!.Add(new BezierSegment
            {
                Point1 = new Point(start.X + curve, start.Y),
                Point2 = new Point(end.X - curve, end.Y),
                Point3 = end
            });

            var geometry = new PathGeometry();
            geometry.Figures!.Add(figure);

            return new Path
            {
                Data = geometry,
                Stroke = stroke,
                StrokeThickness = 1.5,
                Opacity = opacity,
                StrokeDashArray = dash,
                IsHitTestVisible = false
            };
        }

        private static Point GetNodeCenter(LogicNode node) =>
            new(
                node.X + GetNodeWidth(node) / 2.0,
                node.Y + GetNodeHeight(node) / 2.0);

        /// <summary>
        /// Пересчитывает мини-карту: ноды, видимую область и её видимость.
        /// </summary>
        private void UpdateMiniMap()
        {
            if (MiniMapHost is null ||
                MiniMapCanvas is null ||
                GraphCanvas is null ||
                GraphScrollViewer is null)
            {
                return;
            }

            double contentWidth = Math.Max(MinCanvasWidth, GraphCanvas.Width);
            double contentHeight = Math.Max(MinCanvasHeight, GraphCanvas.Height);
            double viewWidth = Math.Max(1, GraphScrollViewer.Viewport.Width);
            double viewHeight = Math.Max(1, GraphScrollViewer.Viewport.Height);

            bool large = contentWidth > viewWidth * 1.5 ||
                         contentHeight > viewHeight * 1.5;
            bool always = MiniMapAlwaysCheckBox.IsChecked == true;

            MiniMapHost.IsVisible = large || always;

            if (!MiniMapHost.IsVisible)
            {
                _miniMapViewport = null;
                return;
            }

            _miniMapScaleX = MiniMapWidth / contentWidth;
            _miniMapScaleY = MiniMapHeight / contentHeight;
            _miniMapOffsetX = 0;
            _miniMapOffsetY = 0;

            MiniMapCanvas.Children.Clear();
            _miniMapViewport = null;

            foreach (var node in _vm.Logic.Nodes)
            {
                double width = GetNodeWidth(node);
                double height = GetNodeHeight(node);

                var rectangle = new Rectangle
                {
                    Width = Math.Max(2, width * _miniMapScaleX),
                    Height = Math.Max(1.5, height * _miniMapScaleY),
                    Fill = GetNodeBorder(node),
                    Opacity = 0.75,
                    IsHitTestVisible = false
                };

                Canvas.SetLeft(
                    rectangle,
                    _miniMapOffsetX + node.X * _miniMapScaleX);
                Canvas.SetTop(
                    rectangle,
                    _miniMapOffsetY + node.Y * _miniMapScaleY);
                MiniMapCanvas.Children.Add(rectangle);
            }

            var viewport = new Rectangle
            {
                Width = Math.Max(4, viewWidth * _miniMapScaleX),
                Height = Math.Max(4, viewHeight * _miniMapScaleY),
                Stroke = Brushes.White,
                StrokeThickness = 1,
                Fill = new SolidColorBrush(Color.Parse("#22FFFFFF")),
                IsHitTestVisible = false
            };

            _miniMapViewport = viewport;
            MiniMapCanvas.Children.Add(viewport);
            UpdateMiniMapViewport();
        }

        /// <summary>
        /// Двигает рамку видимой области без перерисовки нод.
        /// </summary>
        private void UpdateMiniMapViewport()
        {
            if (_miniMapViewport is null ||
                !MiniMapHost.IsVisible ||
                GraphScrollViewer is null)
            {
                return;
            }

            Canvas.SetLeft(
                _miniMapViewport,
                _miniMapOffsetX + GraphScrollViewer.Offset.X * _miniMapScaleX);
            Canvas.SetTop(
                _miniMapViewport,
                _miniMapOffsetY + GraphScrollViewer.Offset.Y * _miniMapScaleY);
        }

        private void OnMiniMapAlwaysChanged(object? sender, RoutedEventArgs e) =>
            UpdateMiniMap();

        private void OnMiniMapPointerPressed(
            object? sender,
            PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(MiniMapCanvas).Properties.IsLeftButtonPressed)
                return;

            _miniMapDragging = true;
            e.Pointer.Capture(MiniMapCanvas);
            NavigateFromMiniMap(e.GetPosition(MiniMapCanvas));
            e.Handled = true;
        }

        private void OnMiniMapPointerMoved(
            object? sender,
            PointerEventArgs e)
        {
            if (!_miniMapDragging)
                return;

            NavigateFromMiniMap(e.GetPosition(MiniMapCanvas));
            e.Handled = true;
        }

        private void OnMiniMapPointerReleased(
            object? sender,
            PointerReleasedEventArgs e)
        {
            _miniMapDragging = false;
            e.Pointer.Capture(null);
            e.Handled = true;
        }

        private void NavigateFromMiniMap(Point point)
        {
            if (_miniMapScaleX <= 0 || _miniMapScaleY <= 0)
                return;

            double contentX = (point.X - _miniMapOffsetX) / _miniMapScaleX;
            double contentY = (point.Y - _miniMapOffsetY) / _miniMapScaleY;

            GraphScrollViewer.Offset = new Vector(
                Math.Max(0, contentX - GraphScrollViewer.Viewport.Width / 2.0),
                Math.Max(0, contentY - GraphScrollViewer.Viewport.Height / 2.0));

            UpdateMiniMapViewport();
        }

        private void CenterOnNode(LogicNode node)
        {
            var center = GetNodeCenter(node);

            GraphScrollViewer.Offset = new Vector(
                Math.Max(0, center.X - GraphScrollViewer.Viewport.Width / 2.0),
                Math.Max(0, center.Y - GraphScrollViewer.Viewport.Height / 2.0));

            UpdateMiniMapViewport();
        }

        private void OnNodePressed(LogicNode node, PointerPressedEventArgs e)
        {
            var point = e.GetCurrentPoint(GraphCanvas);

            if (point.Properties.IsRightButtonPressed)
            {
                _selectedNode = node;
                GraphCanvas.Focus();
                UpdateInspector();
                UpdateSelectionVisual();
                RedrawLinks();
                return;
            }

            if (!point.Properties.IsLeftButtonPressed)
                return;

            if (IsDraggable(node))
            {
                _selectedNode = node;
                _draggedNode = node;
                _draggedGroup = _nodeGroups.TryGetValue(node.Id, out var group) ? group : null;
                _dragStartPointer = point.Position;
                _dragStartX = node.X;
                _dragStartY = node.Y;

                GraphCanvas.Focus();
                UpdateInspector();
                UpdateSelectionVisual();
                RedrawLinks();
                UpdatePortHighlights(GetNodeValueType(node));
                e.Pointer.Capture(GraphCanvas);
            }
            else
            {
                _selectedNode = node;
                GraphCanvas.Focus();
                Rebuild();
            }

            e.Handled = true;
        }

        /// <summary>
        /// Вешает на ноду контекстное меню: дублирование и удаление.
        /// Выходные ноды элементов изменить нельзя.
        /// </summary>
        /// <summary>
        /// Контекстное меню входного порта: отключить общий вход.
        /// </summary>
        private void AttachInputPortMenu(
            Border marker,
            LogicNode node,
            LogicPort port)
        {
            var menu = new ContextMenu();

            var disconnect = new MenuItem
            {
                Header = "Отключить вход",
                IsEnabled = _vm.Logic.HasSharedInput(node, port.Id)
            };

            disconnect.Click += (_, _) =>
            {
                if (_vm.Logic.DisconnectSharedInput(node, port.Id))
                    Rebuild();
            };

            menu.Items.Add(disconnect);
            marker.ContextMenu = menu;
        }

        private void AttachContextMenu(Border border, LogicNode node)
        {
            var menu = new ContextMenu();

            var duplicate = new MenuItem
            {
                Header = "Дублировать",
                IsEnabled = !node.IsFixed
            };
            duplicate.Click += (_, _) => DuplicateNode(node);
            menu.Items.Add(duplicate);

            var delete = new MenuItem
            {
                Header = "Удалить",
                IsEnabled = !node.IsFixed
            };
            delete.Click += (_, _) => DeleteNodeFromMenu(node);
            menu.Items.Add(delete);

            var reset = new MenuItem
            {
                Header = "Вернуть авто-раскладку",
                IsEnabled = node.HasManualPosition &&
                            (!node.IsFixed ||
                             node.Kind == LogicNodeKind.ElementSink)
            };
            reset.Click += (_, _) =>
            {
                node.HasManualPosition = false;
                node.X = 0;
                node.Y = 0;
                Rebuild();
            };
            menu.Items.Add(reset);

            border.ContextMenu = menu;
        }

        private void DuplicateNode(LogicNode node)
        {
            var copy = _vm.Logic.DuplicateNode(node);
            if (copy is null)
                return;

            _selectedNode = copy;
            Rebuild();
        }

        private void DeleteNodeFromMenu(LogicNode node)
        {
            if (_selectedNode?.Id == node.Id)
                _selectedNode = null;

            _vm.Logic.DeleteNode(node);
        }

        private bool IsDraggable(LogicNode node) =>
            !node.IsFixed || node.Kind == LogicNodeKind.ElementSink;

        private void BeginPaletteDrag(LogicNodeKind kind, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(GraphCanvas).Properties.IsLeftButtonPressed)
                return;

            _isPaletteDragging = true;
            _paletteKind = kind;
            _palettePreview = CreatePalettePreview(kind);

            GraphCanvas.Children.Add(_palettePreview);
            UpdatePalettePreview(e.GetPosition(GraphCanvas));
            UpdatePortHighlights(GetKindValueType(kind));

            e.Pointer.Capture(GraphCanvas);
            e.Handled = true;
        }

        private static Border CreatePalettePreview(LogicNodeKind kind)
        {
            string title = kind switch
            {
                LogicNodeKind.ConstantTrue => "HI",
                LogicNodeKind.ConstantFalse => "LO",
                LogicNodeKind.IgnitionSt => "IGNITION",
                LogicNodeKind.AlarmSignal => "ALARM",
                LogicNodeKind.Di => "DI",
                LogicNodeKind.Data => "DATA",
                LogicNodeKind.TimeHHMM => "TIME_HHMM",
                LogicNodeKind.TimeHHMMSS => "TIME_HHMMSS",
                LogicNodeKind.Gps => "GPS",
                LogicNodeKind.Dash => "DASH",
                LogicNodeKind.Can1Channel => "CAN1",
                LogicNodeKind.Can2Channel => "CAN2",
                LogicNodeKind.Axis => "AXIS",
                LogicNodeKind.Convert => "CONVERT",
                LogicNodeKind.Compare => "COMPARE",
                LogicNodeKind.And => "AND",
                LogicNodeKind.Or => "OR",
                LogicNodeKind.Not => "NOT",
                LogicNodeKind.CheckBit => "CHECK_BIT",
                LogicNodeKind.Timer => "TIM",
                LogicNodeKind.Counter => "COUNTER",
                LogicNodeKind.LoggerSetup => "LOG SETUP",
                LogicNodeKind.LoggerItem => "LOG ITEM",
                LogicNodeKind.Wifi => "WIFI",
                _ => "ADC"
            };

            return new Border
            {
                Width = GetKindWidth(kind),
                Height = InputNodeHeight,
                CornerRadius = new CornerRadius(4),
                Background = GetBackground(kind),
                BorderBrush = SelectedBorder,
                BorderThickness = new Thickness(2),
                Opacity = 0.9,
                IsHitTestVisible = false,
                Child = new TextBlock
                {
                    Text = title,
                    Foreground = Brushes.White,
                    FontWeight = FontWeight.SemiBold,
                    FontSize = 11,
                    Margin = new Thickness(8, 2, 8, 0)
                }
            };
        }

        private void UpdatePalettePreview(Point pointer)
        {
            if (_palettePreview is null)
                return;

            _palettePreviewX = Math.Max(
                0,
                pointer.X - GetKindWidth(_paletteKind) / 2.0);
            _palettePreviewY = Math.Max(0, pointer.Y - InputNodeHeight / 2.0);

            Canvas.SetLeft(_palettePreview, _palettePreviewX);
            Canvas.SetTop(_palettePreview, _palettePreviewY);
        }

        private void OnGraphPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_connectionDragSource is not null && _connectionDragPort is not null)
            {
                var previewPoint = e.GetPosition(GraphCanvas);
                UpdateConnectionPreview(previewPoint);
                UpdatePortHighlights(_connectionDragPort.ValueType);
                e.Handled = true;
                return;
            }

            if (_draggedNode is not null && _draggedGroup is not null)
            {
                var pointer = e.GetPosition(GraphCanvas);
                double newX = Math.Max(0, _dragStartX + pointer.X - _dragStartPointer.X);
                double newY = Math.Max(0, _dragStartY + pointer.Y - _dragStartPointer.Y);

                SnapToConnectedInput(_draggedNode, ref newX, ref newY);

                if (!_vm.Logic.Connections.Any(connection =>
                        connection.SourceNodeId == _draggedNode.Id))
                {
                    SnapToClosestInput(_draggedNode, ref newX, ref newY);
                }

                double dx = newX - _draggedNode.X;
                double dy = newY - _draggedNode.Y;

                _draggedNode.X = newX;
                _draggedNode.Y = newY;

                Canvas.SetLeft(_draggedGroup, _draggedNode.X);
                Canvas.SetTop(_draggedGroup, _draggedNode.Y);

                if (dx != 0 || dy != 0)
                {
                    _draggedNode.HasManualPosition = true;
                    MoveAttachedSources(_draggedNode, dx, dy);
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

        /// <summary>
        /// Примагничивает ноду к входу, к которому она подключена:
        /// выходная точка совпадает с входной.
        /// </summary>
        private void SnapToConnectedInput(
            LogicNode node,
            ref double x,
            ref double y)
        {
            if (node.Outputs.Count == 0)
                return;

            double bestDistance = MagnetDistance;
            double bestX = x;
            double bestY = y;

            foreach (var connection in _vm.Logic.Connections.Where(item =>
                         item.SourceNodeId == node.Id))
            {
                int outputIndex = node.Outputs.FindIndex(port =>
                    port.Id == connection.SourcePortId);

                if (outputIndex < 0)
                    outputIndex = 0;

                var target = _vm.Logic.FindNode(connection.TargetNodeId);
                if (target is null)
                    continue;

                int inputIndex = target.Inputs.FindIndex(port =>
                    port.Id == connection.TargetPortId);

                if (inputIndex < 0)
                    continue;

                var inputPoint = new Point(
                    target.X,
                    GetInputY(target, inputIndex));

                var outputPoint = new Point(
                    x + GetNodeWidth(node),
                    y + outputIndex * RowHeight + RowHeight / 2.0);

                double distance = Distance(outputPoint, inputPoint);
                if (distance > bestDistance)
                    continue;

                bestDistance = distance;
                bestX = inputPoint.X - GetNodeWidth(node);
                bestY = inputPoint.Y -
                        (outputIndex * RowHeight + RowHeight / 2.0);
            }

            foreach (var connection in _vm.Logic.Connections.Where(item =>
                         item.TargetNodeId == node.Id))
            {
                int inputIndex = node.Inputs.FindIndex(port =>
                    port.Id == connection.TargetPortId);

                if (inputIndex < 0)
                    continue;

                var source = _vm.Logic.FindNode(connection.SourceNodeId);
                if (source is null)
                    continue;

                int outputIndex = source.Outputs.FindIndex(port =>
                    port.Id == connection.SourcePortId);

                if (outputIndex < 0)
                    outputIndex = 0;

                var sourcePoint = new Point(
                    source.X + GetNodeWidth(source),
                    GetOutputY(source, outputIndex));

                int inputRow = Math.Max(1, node.Outputs.Count) + inputIndex;
                var inputPoint = new Point(
                    x,
                    y + inputRow * RowHeight + RowHeight / 2.0);

                double distance = Distance(inputPoint, sourcePoint);
                if (distance > bestDistance)
                    continue;

                bestDistance = distance;
                bestX = sourcePoint.X;
                bestY = sourcePoint.Y -
                        (inputRow * RowHeight + RowHeight / 2.0);
            }

            x = Math.Max(0, bestX);
            y = Math.Max(0, bestY);
        }

        /// <summary>
        /// Примагничивает свободную ноду к ближайшему совместимому входу,
        /// чтобы было видно, что связь будет создана.
        /// </summary>
        private void SnapToClosestInput(
            LogicNode node,
            ref double x,
            ref double y)
        {
            if (node.Outputs.Count == 0)
                return;

            var outputPoint = new Point(
                x + GetNodeWidth(node),
                y + RowHeight / 2.0);

            var target = FindClosestInput(
                outputPoint,
                node.Outputs[0].ValueType,
                CreateMagnetDistance);

            if (target.Node is null || target.Port is null)
                return;

            int inputIndex = target.Node.Inputs.IndexOf(target.Port);
            if (inputIndex < 0)
                return;

            x = Math.Max(0, target.Node.X - GetNodeWidth(node));
            y = Math.Max(0, GetInputY(target.Node, inputIndex) - RowHeight / 2.0);
        }

        /// <summary>
        /// Двигает источники вместе с перетаскиваемым приёмником,
        /// чтобы цепочка нод не распадалась до перестройки холста.
        /// </summary>
        private void MoveAttachedSources(
            LogicNode target,
            double dx,
            double dy,
            HashSet<string>? visited = null)
        {
            visited ??= new HashSet<string>();
            if (!visited.Add(target.Id))
                return;

            foreach (var connection in _vm.Logic.Connections
                         .Where(item => item.TargetNodeId == target.Id))
            {
                var source = _vm.Logic.FindNode(connection.SourceNodeId);
                if (source is null || source.HasManualPosition)
                    continue;

                source.X += dx;
                source.Y += dy;

                if (_nodeGroups.TryGetValue(source.Id, out var group))
                {
                    Canvas.SetLeft(group, source.X);
                    Canvas.SetTop(group, source.Y);
                }

                MoveAttachedSources(source, dx, dy, visited);
            }
        }

        private void OnGraphPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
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

                _draggedNode = null;
                _draggedGroup = null;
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
                else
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

            if (_draggedNode is not null || _isPaletteDragging)
                return;

            _selectedNode = null;
            GraphCanvas.Focus();
            Rebuild();
            e.Handled = true;
        }

        private void OnGraphPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            _draggedNode = null;
            _draggedGroup = null;
            _isPaletteDragging = false;
            CancelConnectionDrag();
            RemovePalettePreview();
            ClearPortHighlights();
        }

        private void RemovePalettePreview()
        {
            if (_palettePreview is null)
                return;

            GraphCanvas.Children.Remove(_palettePreview);
            _palettePreview = null;
        }

        private (LogicNode? Node, LogicPort? Port) FindInputAtPoint(
            Point point,
            double radius)
        {
            double bestDistance = radius;
            LogicNode? bestNode = null;
            LogicPort? bestPort = null;

            foreach (var item in _inputPorts)
            {
                double distance = Distance(point, item.Center);
                if (distance > bestDistance)
                    continue;

                bestDistance = distance;
                bestNode = item.Node;
                bestPort = item.Port;
            }

            return (bestNode, bestPort);
        }
    }
}
