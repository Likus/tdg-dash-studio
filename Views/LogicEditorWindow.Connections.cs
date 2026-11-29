// ============================================================================
// LogicEditorWindow.Connections.cs
// ============================================================================
// Интерактивное соединение портов: тянем от выхода к входу.
// Прямое соединение пазлами при перетаскивании ноды остаётся.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow : Window
    {
        private LogicNode? _connectionDragSource;
        private LogicPort? _connectionDragPort;
        private Path? _connectionDragPreview;

        /// <summary>
        /// Начинает соединение с выходного порта.
        /// </summary>
        private void BeginConnectionDrag(
            LogicNode node,
            LogicPort port,
            PointerPressedEventArgs e)
        {
            CancelConnectionDrag();

            SelectSingleNode(node);
            _connectionDragSource = node;
            _connectionDragPort = port;

            _connectionDragPreview = new Path
            {
                Stroke = GetPortBrush(port),
                StrokeThickness = 1.5,
                Opacity = 0.9,
                IsHitTestVisible = false
            };

            GraphCanvas.Children.Add(_connectionDragPreview);

            GraphCanvas.Focus();
            UpdateInspector();
            UpdateSelectionVisual();
            RedrawLinks();
            UpdatePortHighlights(port.ValueType);
            UpdateConnectionPreview(e.GetPosition(GraphCanvas));

            e.Pointer.Capture(GraphCanvas);
            e.Handled = true;
        }

        private void UpdateConnectionPreview(Point pointer)
        {
            if (_connectionDragSource is null ||
                _connectionDragPort is null ||
                _connectionDragPreview is null)
            {
                return;
            }

            int index = _connectionDragSource.Outputs.IndexOf(_connectionDragPort);
            if (index < 0)
                index = 0;

            var start = new Point(
                _connectionDragSource.X + GetNodeWidth(_connectionDragSource),
                GetOutputY(_connectionDragSource, index));

            var preview = CreateLinkPath(
                start,
                pointer,
                GetPortBrush(_connectionDragPort),
                opacity: 0.9);

            _connectionDragPreview.Data = preview.Data;
        }

        /// <summary>
        /// Завершает соединение: ищет приёмник под указателем.
        /// </summary>
        private void FinishConnectionDrag(Point pointer)
        {
            var source = _connectionDragSource;
            var port = _connectionDragPort;

            CancelConnectionDrag();

            if (source is null || port is null)
                return;

            var target = FindSinkAtPoint(pointer, port.ValueType);

            if (target.Node is null ||
                target.Port is null ||
                target.Node.Id == source.Id)
            {
                _vm.Logic.NotifyChanged();
                return;
            }

            _vm.Logic.Connect(source, port, target.Node, target.Port);
        }

        private void CancelConnectionDrag()
        {
            if (_connectionDragPreview is not null)
                GraphCanvas.Children.Remove(_connectionDragPreview);

            _connectionDragPreview = null;
            _connectionDragSource = null;
            _connectionDragPort = null;
        }
    }
}
