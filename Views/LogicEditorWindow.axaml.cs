// ============================================================================
// LogicEditorWindow.axaml.cs
// ============================================================================
// Окно графического редактора логики.
// Слева — палитра входных нод, справа — фиксированные выходные ноды
// элементов. Ноды цепляются друг к другу как пазлы, без линий связи.
// 
// Автор: Likus
// 15.11.2026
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
    /// <summary>
    /// Окно редактора логики на нодах.
    /// </summary>
    public partial class LogicEditorWindow : Window
    {
        private const double NodeWidth = 170;
        private const double InputNodeWidth = 140;
        private const double RowHeight = 22;
        private const double AutoRowHeight = 120;
        private const double CanvasMargin = 120;
        private const double MinCanvasWidth = 1160;
        private const double MinCanvasHeight = 700;
        private const double InputNodeHeight = RowHeight;
        private const double SnapDistance = 40;
        private const double MagnetDistance = 6;
        private const double CreateMagnetDistance = 18;
        private const double LinkDistance = 0.5;
        private const double SinkSpacing = 100;
        private const double PortSize = 14;
        private const double MiniMapWidth = 180;
        private const double MiniMapHeight = 120;

        private static readonly IBrush NodeBackground = new SolidColorBrush(Color.Parse("#252B33"));
        private static readonly IBrush SinkBackground = new SolidColorBrush(Color.Parse("#17313B"));
        private static readonly IBrush TrueBackground = new SolidColorBrush(Color.Parse("#173D2A"));
        private static readonly IBrush FalseBackground = new SolidColorBrush(Color.Parse("#3A2323"));
        private static readonly IBrush DashBackground = new SolidColorBrush(Color.Parse("#332457"));
        private static readonly IBrush SharedBackground = new SolidColorBrush(Color.Parse("#41306B"));
        private static readonly IBrush AdcBackground = new SolidColorBrush(Color.Parse("#1B2C45"));
        private static readonly IBrush DiBackground = new SolidColorBrush(Color.Parse("#163A36"));
        private static readonly IBrush SystemBackground = new SolidColorBrush(Color.Parse("#1D2B3A"));
        private static readonly IBrush GpsBackground = new SolidColorBrush(Color.Parse("#24351F"));
        private static readonly IBrush CanBackground = new SolidColorBrush(Color.Parse("#3A2E1B"));
        private static readonly IBrush AxisBackground = new SolidColorBrush(Color.Parse("#22333A"));
        private static readonly IBrush ConvertBackground = new SolidColorBrush(Color.Parse("#252A45"));
        private static readonly IBrush GateBackground = new SolidColorBrush(Color.Parse("#34232D"));
        private static readonly IBrush LoggerBackground = new SolidColorBrush(Color.Parse("#24352E"));
        private static readonly IBrush LoggerBorder = new SolidColorBrush(Color.Parse("#5FB88A"));
        private static readonly IBrush WifiBackground = new SolidColorBrush(Color.Parse("#232C3D"));
        private static readonly IBrush WifiBorder = new SolidColorBrush(Color.Parse("#8FA8FF"));
        private static readonly IBrush IgnitionBackground = new SolidColorBrush(Color.Parse("#2B3320"));
        private static readonly IBrush IgnitionBorder = new SolidColorBrush(Color.Parse("#C7D96B"));
        private static readonly IBrush AlarmBackground = new SolidColorBrush(Color.Parse("#3A2320"));
        private static readonly IBrush AlarmBorder = new SolidColorBrush(Color.Parse("#E0805A"));
        private static readonly IBrush NodeBorder = new SolidColorBrush(Color.Parse("#5A5A66"));
        private static readonly IBrush SinkBorder = new SolidColorBrush(Color.Parse("#39C6D6"));
        private static readonly IBrush TrueBorder = new SolidColorBrush(Color.Parse("#3CCB7F"));
        private static readonly IBrush FalseBorder = new SolidColorBrush(Color.Parse("#E06C6C"));
        private static readonly IBrush DashBorder = new SolidColorBrush(Color.Parse("#B58BFF"));
        private static readonly IBrush SharedBorder = new SolidColorBrush(Color.Parse("#E0C8FF"));
        private static readonly IBrush AdcBorder = new SolidColorBrush(Color.Parse("#4A90E2"));
        private static readonly IBrush DiBorder = new SolidColorBrush(Color.Parse("#2FD3A6"));
        private static readonly IBrush SystemBorder = new SolidColorBrush(Color.Parse("#5AA9E6"));
        private static readonly IBrush GpsBorder = new SolidColorBrush(Color.Parse("#A3D977"));
        private static readonly IBrush CanBorder = new SolidColorBrush(Color.Parse("#E0A458"));
        private static readonly IBrush AxisBorder = new SolidColorBrush(Color.Parse("#6FC3D9"));
        private static readonly IBrush ConvertBorder = new SolidColorBrush(Color.Parse("#8C9EFF"));
        private static readonly IBrush GateBorder = new SolidColorBrush(Color.Parse("#E07A9A"));
        private static readonly IBrush SelectedBorder = new SolidColorBrush(Color.Parse("#FFD166"));
        private static readonly IBrush PortLogical = new SolidColorBrush(Color.Parse("#3CCB7F"));
        private static readonly IBrush PortNumeric = new SolidColorBrush(Color.Parse("#4A90E2"));
        private static readonly IBrush PortText = new SolidColorBrush(Color.Parse("#E0A458"));
        private static readonly IBrush PortAxis = new SolidColorBrush(Color.Parse("#E879F9"));
        private static readonly IBrush PortAny = new SolidColorBrush(Color.Parse("#A8A8B4"));
        private static readonly IBrush PortCompatible = new SolidColorBrush(Color.Parse("#7CF0B0"));
        private static readonly IBrush MutedText = new SolidColorBrush(Color.Parse("#AAAAAA"));

        private readonly MainViewModel _vm;
        private readonly Dictionary<string, Canvas> _nodeGroups = new();
        private readonly List<(LogicNode Node, LogicPort Port, Point Center, Border Marker)> _inputPorts = new();

        private LogicNode? _selectedNode;
        private LogicNode? _draggedNode;
        private Canvas? _draggedGroup;
        private Point _dragStartPointer;
        private double _dragStartX;
        private double _dragStartY;
        private LogicValueType? _highlightedType;

        private bool _isPaletteDragging;
        private LogicNodeKind _paletteKind;
        private Border? _palettePreview;
        private double _palettePreviewX;
        private double _palettePreviewY;

        private Canvas? _linkLayer;
        private bool _miniMapDragging;
        private double _miniMapScaleX = 1;
        private double _miniMapScaleY = 1;
        private double _miniMapOffsetX;
        private double _miniMapOffsetY;
        private Rectangle? _miniMapViewport;
        private string _inspectorStatus = "";
        private DateTime _inspectorStatusUntil;
        private readonly DispatcherTimer _statusTimer = new()
        {
            Interval = TimeSpan.FromSeconds(1.4)
        };

        /// <summary>
        /// Создаёт окно без ViewModel. Нужен только XAML-загрузчику.
        /// </summary>
        public LogicEditorWindow()
        {
            InitializeComponent();
            _vm = null!;
        }

        /// <summary>
        /// Создаёт окно логики.
        /// </summary>
        public LogicEditorWindow(MainViewModel viewModel)
        {
            _vm = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            InitializeComponent();

            _statusTimer.Tick += (_, _) =>
            {
                _statusTimer.Stop();
                _inspectorStatus = "";
                _inspectorStatusUntil = default;
                InspectorStatus.IsVisible = false;
            };

            Opened += (_, _) =>
            {
                BuildInputPalette();
                _vm.Logic.Refreshed += OnLogicRefreshed;

                GraphScrollViewer.ScrollChanged += (_, _) => UpdateMiniMapViewport();
                GraphScrollViewer.SizeChanged += (_, _) => UpdateMiniMap();
                MiniMapCanvas.PointerPressed += OnMiniMapPointerPressed;
                MiniMapCanvas.PointerMoved += OnMiniMapPointerMoved;
                MiniMapCanvas.PointerReleased += OnMiniMapPointerReleased;
                InspectorTitle.PointerPressed += (_, _) =>
                {
                    if (_selectedNode is not null)
                        CenterOnNode(_selectedNode);
                };

                Rebuild();
            };

            Closed += (_, _) =>
            {
                _vm.Logic.Refreshed -= OnLogicRefreshed;
            };
        }

        private void OnLogicRefreshed(object? sender, EventArgs e) => Rebuild();

        /// <summary>
        /// Строит палитру доступных входных нод.
        /// </summary>
        private void BuildInputPalette()
        {
            InputPalettePanel.Children.Clear();

            foreach (var kind in new[]
                     {
                         LogicNodeKind.ConstantTrue,
                         LogicNodeKind.ConstantFalse,
                         LogicNodeKind.IgnitionSt,
                         LogicNodeKind.AlarmSignal,
                         LogicNodeKind.Adc,
                         LogicNodeKind.Di,
                         LogicNodeKind.Data,
                         LogicNodeKind.TimeHHMM,
                         LogicNodeKind.TimeHHMMSS,
                         LogicNodeKind.Gps,
                         LogicNodeKind.Dash
                     })
            {
                InputPalettePanel.Children.Add(CreatePaletteItem(kind));
            }

            InputPalettePanel.Children.Add(CreatePaletteSection("Промежуточные ноды"));

            foreach (var kind in new[]
                     {
                         LogicNodeKind.Can1Channel,
                         LogicNodeKind.Can2Channel,
                         LogicNodeKind.Axis,
                         LogicNodeKind.Convert,
                         LogicNodeKind.Compare,
                         LogicNodeKind.And,
                         LogicNodeKind.Or,
                         LogicNodeKind.Not,
                         LogicNodeKind.CheckBit
                     })
            {
                InputPalettePanel.Children.Add(CreatePaletteItem(kind));
            }

            InputPalettePanel.Children.Add(CreatePaletteSection("Служебные"));

            foreach (var kind in new[]
                     {
                         LogicNodeKind.LoggerSetup,
                         LogicNodeKind.LoggerItem,
                         LogicNodeKind.Wifi
                     })
            {
                InputPalettePanel.Children.Add(CreatePaletteItem(kind));
            }
        }

        /// <summary>
        /// Подпись раздела в левой палитре.
        /// </summary>
        private static TextBlock CreatePaletteSection(string text) => new()
        {
            Text = text,
            Foreground = MutedText,
            FontSize = 10,
            FontWeight = FontWeight.SemiBold,
            Margin = new Thickness(2, 8, 0, 0)
        };

        private Border CreatePaletteItem(LogicNodeKind kind)
        {
            var (title, subtitle) = DescribePaletteItem(kind);

            var content = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                RowDefinitions = new RowDefinitions("Auto,Auto")
            };

            var titleText = new TextBlock
            {
                Text = title,
                Foreground = Brushes.White,
                FontWeight = FontWeight.SemiBold,
                FontSize = 13
            };
            Grid.SetColumn(titleText, 0);
            Grid.SetRow(titleText, 0);
            content.Children.Add(titleText);

            var subtitleText = new TextBlock
            {
                Text = subtitle,
                Foreground = MutedText,
                FontSize = 10
            };
            Grid.SetColumn(subtitleText, 0);
            Grid.SetRow(subtitleText, 1);
            content.Children.Add(subtitleText);

            var plug = new Border
            {
                Width = 14,
                Height = 14,
                CornerRadius = new CornerRadius(7),
                Background = GetPortBrush(kind),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            Grid.SetColumn(plug, 1);
            Grid.SetRowSpan(plug, 2);
            content.Children.Add(plug);

            var item = new Border
            {
                Width = 190,
                Padding = new Thickness(8),
                CornerRadius = new CornerRadius(6),
                Background = GetBackground(kind),
                BorderBrush = GetBorder(kind),
                BorderThickness = new Thickness(1),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = content
            };

            ToolTip.SetTip(item, "Перетащите на холст");
            item.PointerPressed += (_, e) => BeginPaletteDrag(kind, e);
            return item;
        }

        /// <summary>
        /// Заголовок и подпись пункта палитры.
        /// </summary>
        private static (string Title, string Subtitle) DescribePaletteItem(
            LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.ConstantTrue => ("HI", "true"),
            LogicNodeKind.ConstantFalse => ("LO", "false"),
            LogicNodeKind.IgnitionSt => ("IGNITION_ST", "состояние зажигания"),
            LogicNodeKind.AlarmSignal => ("ALARM", "сигнал аварии"),
            LogicNodeKind.Di => ("DI", "цифровой вход 1…5"),
            LogicNodeKind.Data => ("DATA", "дата из системы"),
            LogicNodeKind.TimeHHMM => ("TIME_HHMM", "время ЧЧ:ММ"),
            LogicNodeKind.TimeHHMMSS => ("TIME_HHMMSS", "время ЧЧ:ММ:СС"),
            LogicNodeKind.Gps => ("GPS", "сигнал из списка"),
            LogicNodeKind.Dash => ("DASH", "системная переменная"),
            LogicNodeKind.Can1Channel => ("CAN1_CHANNEL", "приём CAN 1"),
            LogicNodeKind.Can2Channel => ("CAN2_CHANNEL", "приём CAN 2"),
            LogicNodeKind.Axis => ("AXIS", "таблица значений"),
            LogicNodeKind.Convert => ("CONVERT", "преобразование по осям"),
            LogicNodeKind.Compare => ("COMPARE", "сравнение чисел"),
            LogicNodeKind.And => ("AND", "логическое И"),
            LogicNodeKind.Or => ("OR", "логическое ИЛИ"),
            LogicNodeKind.Not => ("NOT", "логическое НЕ"),
            LogicNodeKind.CheckBit => ("CHECK_BIT", "проверка бита"),
            LogicNodeKind.LoggerSetup => ("LOGGER_SETUP", "включение логгера"),
            LogicNodeKind.LoggerItem => ("LOGGER_ITEM", "параметр логгера"),
            LogicNodeKind.Wifi => ("WIFI", "настройка Wi-Fi"),
            _ => ("ADC", "канал 1…8")
        };

        /// <summary>
        /// Перестраивает холст из текущего графа.
        /// </summary>
        private void Rebuild()
        {
            GraphCanvas.Children.Clear();
            _nodeGroups.Clear();
            _inputPorts.Clear();
            _palettePreview = null;
            _highlightedType = null;

            if (_selectedNode is not null &&
                !_vm.Logic.Nodes.Contains(_selectedNode))
            {
                _selectedNode = null;
            }

            var sinks = _vm.Logic.Nodes
                .Where(node => node.Kind == LogicNodeKind.ElementSink)
                .OrderBy(node => ElementOf(node)?.Page ?? int.MaxValue)
                .ThenBy(node => node.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();

            double canvasWidth = MinCanvasWidth;

            GraphCanvas.Width = MinCanvasWidth;
            GraphCanvas.Height = MinCanvasHeight;

            for (int i = 0; i < sinks.Count; i++)
            {
                sinks[i].X = canvasWidth - NodeWidth - 40;
                sinks[i].Y = 80 + i * SinkSpacing;
            }

            int autoIndex = 0;
            foreach (var node in _vm.Logic.Nodes.Where(node =>
                         !node.IsFixed && !node.HasManualPosition))
            {
                if (Math.Abs(node.X) < 0.01 && Math.Abs(node.Y) < 0.01)
                {
                    node.X = 300 + (autoIndex % 3) * (NodeWidth + 30);
                    node.Y = 100 + (autoIndex / 3) * AutoRowHeight;
                }

                autoIndex++;
            }

            LayoutGraphSources(sinks);
            UpdateCanvasSize();

            _linkLayer = new Canvas
            {
                Width = GraphCanvas.Width,
                Height = GraphCanvas.Height,
                IsHitTestVisible = false
            };
            GraphCanvas.Children.Add(_linkLayer);

            foreach (var node in _vm.Logic.Nodes)
                CreateNodeVisual(node);

            RedrawLinks();
            UpdateMiniMap();
            UpdateInspector();
            UpdateTextPreview();
        }

        /// <summary>
        /// Раскладывает источники слева от приёмников по цепочке.
        /// DASH и будущие промежуточные ноды тоже могут принимать вход,
        /// поэтому обход идёт рекурсивно.
        /// </summary>
        private void LayoutGraphSources(IReadOnlyList<LogicNode> sinks)
        {
            var visited = new HashSet<string>();

            foreach (var sink in sinks)
                LayoutSourcesFor(sink, visited);

            foreach (var node in _vm.Logic.Nodes)
                LayoutSourcesFor(node, visited);
        }

        private void LayoutSourcesFor(LogicNode target, HashSet<string> visited)
        {
            if (!visited.Add(target.Id))
                return;

            var connections = _vm.Logic.Connections
                .Where(item => item.TargetNodeId == target.Id)
                .Select(item => new
                {
                    Connection = item,
                    Index = target.Inputs.FindIndex(port =>
                        port.Id == item.TargetPortId)
                })
                .Where(item => item.Index >= 0)
                .OrderBy(item => item.Index)
                .ToList();

            foreach (var item in connections)
            {
                var source = _vm.Logic.FindNode(item.Connection.SourceNodeId);
                if (source is null)
                    continue;

                if (!source.HasManualPosition)
                {
                    double desiredY = GetInputY(target, item.Index) -
                                      GetOutputPortOffset(source);

                    double sourceWidth = GetNodeWidth(source);
                    source.X = Math.Max(0, target.X - sourceWidth);
                    source.Y = Math.Max(0, desiredY);
                }

                LayoutSourcesFor(source, visited);
            }
        }

        /// <summary>
        /// Подгоняет размер холста под все ноды, без фиксированного предела.
        /// </summary>
        private void UpdateCanvasSize()
        {
            double width = MinCanvasWidth;
            double height = MinCanvasHeight;

            foreach (var node in _vm.Logic.Nodes)
            {
                double nodeWidth = GetNodeWidth(node);
                double nodeHeight = GetNodeHeight(node);

                width = Math.Max(width, node.X + nodeWidth + CanvasMargin);
                height = Math.Max(height, node.Y + nodeHeight + CanvasMargin);
            }

            GraphCanvas.Width = width;
            GraphCanvas.Height = height;
        }

        /// <summary>
        /// Увеличивает холст, если нода вышла за текущие границы.
        /// </summary>
        private void GrowCanvasToContent()
        {
            double width = GraphCanvas.Width;
            double height = GraphCanvas.Height;

            foreach (var node in _vm.Logic.Nodes)
            {
                double nodeWidth = GetNodeWidth(node);
                double nodeHeight = GetNodeHeight(node);

                width = Math.Max(width, node.X + nodeWidth + CanvasMargin);
                height = Math.Max(height, node.Y + nodeHeight + CanvasMargin);
            }

            if (width > GraphCanvas.Width)
                GraphCanvas.Width = width;

            if (height > GraphCanvas.Height)
                GraphCanvas.Height = height;
        }

        /// <summary>
        /// Компактная нода без входов: сигналы, CAN-каналы и AXIS.
        /// У таких нод только заголовок и выходной порт.
        /// </summary>
        private static bool IsInputChip(LogicNode node) =>
            LogicState.IsInputSource(node) ||
            node.Kind is LogicNodeKind.Can1Channel
                or LogicNodeKind.Can2Channel
                or LogicNodeKind.Axis;

        private void CreateNodeVisual(LogicNode node)
        {
            double width = GetNodeWidth(node);
            double height = GetNodeHeight(node);
            bool isSelected = _selectedNode?.Id == node.Id;
            bool isSharedPeer = IsSharedPeer(node);
            bool hasDashBadge = node.Kind == LogicNodeKind.Dash;

            var group = new Canvas
            {
                Width = width,
                Height = height
            };

            var body = new Canvas
            {
                Width = width,
                Height = height,
                IsHitTestVisible = false
            };

            double titleWidth = width - 16 -
                                (node.Outputs.Count > 0 ? 12 : 0) -
                                (hasDashBadge ? 30 : 0);

            var title = new TextBlock
            {
                Text = LogicState.GetDisplayName(node),
                Foreground = Brushes.White,
                FontWeight = FontWeight.SemiBold,
                FontSize = 11,
                Width = Math.Max(24, titleWidth),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Canvas.SetLeft(title, 8);
            Canvas.SetTop(title, 3);
            body.Children.Add(title);

            var accent = new Border
            {
                Width = 3,
                Height = Math.Max(1, height - 4),
                CornerRadius = new CornerRadius(1.5),
                Background = GetNodeAccent(node)
            };
            Canvas.SetLeft(accent, 2);
            Canvas.SetTop(accent, 2);
            body.Children.Add(accent);

            if (hasDashBadge)
            {
                int count = _vm.Logic.CountDashInstances(
                    LogicState.GetDashSignal(node));

                var badge = new Border
                {
                    Background = DashBorder,
                    CornerRadius = new CornerRadius(8),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(5, 0, 5, 0),
                    Child = new TextBlock
                    {
                        Text = $"×{count}",
                        Foreground = Brushes.White,
                        FontSize = 10,
                        FontWeight = FontWeight.SemiBold
                    }
                };

                Canvas.SetLeft(badge, width - 44);
                Canvas.SetTop(badge, 2);
                body.Children.Add(badge);
            }

            var border = new Border
            {
                Width = width,
                Height = height,
                CornerRadius = new CornerRadius(6),
                Background = isSharedPeer
                    ? SharedBackground
                    : GetNodeBackground(node),
                BorderBrush = isSelected
                    ? SelectedBorder
                    : isSharedPeer
                        ? SharedBorder
                        : GetNodeBorder(node),
                BorderThickness = new Thickness(isSelected ? 3 : 2),
                BoxShadow = GetNodeGlow(isSelected, isSharedPeer),
                Child = body,
                Cursor = new Cursor(StandardCursorType.Hand)
            };

            Canvas.SetLeft(border, 0);
            Canvas.SetTop(border, 0);
            border.PointerPressed += (_, e) => OnNodePressed(node, e);
            AttachContextMenu(border, node);
            ToolTip.SetTip(border, GetNodeTooltip(node));
            group.Children.Add(border);

            for (int i = 0; i < node.Inputs.Count; i++)
            {
                var port = node.Inputs[i];
                bool shared = _vm.Logic.HasSharedInput(node, port.Id);
                bool direct = _vm.Logic.HasDirectInput(node, port.Id);

                if (!string.IsNullOrWhiteSpace(port.Name))
                {
                    var inputLabel = new TextBlock
                    {
                        Text = port.Name,
                        Foreground = MutedText,
                        FontSize = 9,
                        Width = width - 20,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    Canvas.SetLeft(inputLabel, 10);
                    Canvas.SetTop(
                        inputLabel,
                        GetInputY(node, i) - node.Y - 7);
                    body.Children.Add(inputLabel);
                }

                var marker = CreatePortMarker(GetPortBrush(port), isInput: true);
                Canvas.SetLeft(marker, -PortSize / 2.0);
                Canvas.SetTop(marker, GetInputY(node, i) - node.Y - PortSize / 2.0);

                if (shared && !direct)
                    marker.Opacity = 0.45;

                ToolTip.SetTip(marker, shared
                    ? direct
                        ? $"{port.Name}: подключено (ПКМ — отключить)"
                        : $"{port.Name}: занято общим входом (ПКМ — отключить)"
                    : port.Name);

                AttachInputPortMenu(marker, node, port);
                marker.PointerPressed += (_, e) =>
                {
                    if (e.GetCurrentPoint(marker).Properties.IsRightButtonPressed)
                    {
                        _selectedNode = node;
                        GraphCanvas.Focus();
                        UpdateInspector();
                        UpdateSelectionVisual();
                        return;
                    }

                    SelectNode(node, e);
                };
                group.Children.Add(marker);
                _inputPorts.Add((
                    node,
                    port,
                    new Point(node.X, GetInputY(node, i)),
                    marker));
            }

            for (int i = 0; i < node.Outputs.Count; i++)
            {
                var port = node.Outputs[i];
                var marker = CreatePortMarker(GetPortBrush(port), isInput: false);
                Canvas.SetLeft(marker, width - PortSize / 2.0);
                Canvas.SetTop(marker, GetOutputY(node, i) - node.Y - PortSize / 2.0);
                ToolTip.SetTip(marker, string.IsNullOrWhiteSpace(port.Name) ? "Выход" : port.Name);
                marker.PointerPressed += (_, e) => OnNodePressed(node, e);
                group.Children.Add(marker);
            }

            Canvas.SetLeft(group, node.X);
            Canvas.SetTop(group, node.Y);
            GraphCanvas.Children.Add(group);
            _nodeGroups[node.Id] = group;
        }

        private static string GetAdcSubtitle(LogicNode node)
        {
            int channel = LogicState.GetAdcChannel(node);
            return channel == 8
                ? "Напряжение бортсети"
                : $"Канал {channel}";
        }

        private string GetNodeTooltip(LogicNode node)
        {
            string name = LogicState.GetDisplayName(node);
            var lines = new List<string> { name };

            if (!string.IsNullOrWhiteSpace(node.Title) &&
                !string.Equals(node.Title, name, StringComparison.Ordinal))
            {
                lines.Add(node.Title);
            }

            string? details = node.Kind switch
            {
                LogicNodeKind.Adc => GetAdcSubtitle(node),
                LogicNodeKind.Dash => GetDashSubtitle(node),
                LogicNodeKind.Gps => GpsSignalCatalog.GetDescription(
                    LogicState.GetGpsSignal(node)),
                LogicNodeKind.AlarmSignal => NativeSignalCatalog.GetAlarmDescription(
                    LogicState.GetAlarmSignal(node)),
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel =>
                    GetCanSubtitle(node),
                LogicNodeKind.Axis => AxisCatalog.Describe(
                    LogicState.GetAxisValues(node)),
                LogicNodeKind.Convert => GetConvertSubtitle(node),
                LogicNodeKind.Compare or LogicNodeKind.And or
                    LogicNodeKind.Or or LogicNodeKind.Not or
                    LogicNodeKind.CheckBit =>
                    GetGateSubtitle(node),
                LogicNodeKind.LoggerSetup => GetLoggerSetupSubtitle(node),
                LogicNodeKind.LoggerItem => GetLoggerItemSubtitle(node),
                LogicNodeKind.ElementSink => DescribeElement(node),
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(details) &&
                !lines.Contains(details!))
            {
                lines.Add(details!);
            }

            return string.Join(Environment.NewLine, lines);
        }

        private static string GetCanSubtitle(LogicNode node)
        {
            string stdId = GetCanField(node, CanChannelCatalog.StdIdKey);
            string dataType = GetCanField(node, CanChannelCatalog.DataTypeKey);
            return $"STD_ID {stdId} · {dataType}";
        }

        private static string GetCanField(LogicNode node, string key)
        {
            var definition = CanChannelCatalog.FindField(key);
            return definition is null
                ? ""
                : CanChannelCatalog.GetValue(node, definition);
        }

        private string GetConvertSubtitle(LogicNode node)
        {
            ConvertBinding binding = _vm.Logic.GetConvertBinding(node);

            return binding.IsComplete
                ? $"{binding.InputExpression} · AXIS.{binding.AxisXNumber} → " +
                  $"AXIS.{binding.AxisYNumber}"
                : "настройте INPUT и оси";
        }

        private string GetGateSubtitle(LogicNode node)
        {
            if (node.Kind == LogicNodeKind.Compare)
            {
                GateBinding binding = _vm.Logic.GetGateBinding(node);

                return binding.IsComplete
                    ? $"{binding.LeftExpression} {binding.Operator} " +
                      $"{binding.RightExpression}"
                    : "сравнение";
            }

            if (node.Kind == LogicNodeKind.CheckBit)
            {
                GateBinding binding = _vm.Logic.GetGateBinding(node);

                return binding.IsComplete
                    ? $"{binding.Inputs[0]} · бит {binding.Bit}"
                    : $"бит {LogicState.GetCheckBitBit(node)}";
            }

            if (node.Kind == LogicNodeKind.Not)
                return "НЕ";

            return $"входов: {LogicState.GetGateInputCount(node)}";
        }

        private string GetLoggerSetupSubtitle(LogicNode node)
        {
            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            return enable is null
                ? "ENABLE не подключён"
                : $"ENABLE: {enable}";
        }

        private string GetLoggerItemSubtitle(LogicNode node)
        {
            string? input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId);
            string rate = node.Fields
                .FirstOrDefault(field => field.Key == LoggerCatalog.RateKey)
                ?.Value ?? LoggerCatalog.DefaultRate.ToString();

            return input is null
                ? $"{rate} Гц · INPUT не подключён"
                : $"{rate} Гц · {input}";
        }

        private string GetDashSubtitle(LogicNode node)
        {
            string signal = LogicState.GetDashSignal(node);
            int count = _vm.Logic.CountDashInstances(signal);
            string? source = _vm.Logic.GetDashWriterExpression(signal);

            return source is null
                ? $"общая · {count} экз. · от дисплея"
                : $"общая · {count} экз. · {source}";
        }

        /// <summary>
        /// Является ли нода другим экземпляром той же логической группы.
        /// </summary>
        private bool IsSharedPeer(LogicNode node) =>
            _selectedNode is { } selected &&
            node.Id != selected.Id &&
            LogicState.AreSameLogicalNode(selected, node);

        private string? DescribeElement(LogicNode node)
        {
            var element = ElementOf(node);
            if (element is null)
                return null;

            var descriptor = _vm.TypeRegistry.GetDescriptor(element.Type);
            return $"{descriptor.DisplayName} · стр. {element.Page}";
        }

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

                _linkLayer.Children.Add(new Line
                {
                    StartPoint = start,
                    EndPoint = end,
                    Stroke = port is null ? PortAny : GetPortBrush(port),
                    StrokeThickness = 1.5,
                    Opacity = 0.55,
                    IsHitTestVisible = false
                });
            }

            if (_selectedNode is null)
                return;

            var selectedCenter = GetNodeCenter(_selectedNode);

            foreach (var peer in _vm.Logic.Nodes.Where(node => IsSharedPeer(node)))
            {
                _linkLayer.Children.Add(new Line
                {
                    StartPoint = selectedCenter,
                    EndPoint = GetNodeCenter(peer),
                    Stroke = SharedBorder,
                    StrokeThickness = 1.5,
                    StrokeDashArray = new AvaloniaList<double> { 4, 3 },
                    Opacity = 0.9,
                    IsHitTestVisible = false
                });
            }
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
                IsEnabled = !node.IsFixed && node.HasManualPosition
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

        private bool IsDraggable(LogicNode node) => !node.IsFixed;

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

        private (LogicNode? Node, LogicPort? Port) FindClosestInput(
            Point point,
            LogicValueType sourceType,
            double maxDistance = SnapDistance)
        {
            double bestDistance = maxDistance;
            LogicNode? bestNode = null;
            LogicPort? bestPort = null;

            foreach (var node in _vm.Logic.Nodes)
            {
                if (_draggedNode is not null &&
                    (node.Id == _draggedNode.Id ||
                     LogicState.AreSameLogicalNode(_draggedNode, node)))
                {
                    continue;
                }

                for (int index = 0; index < node.Inputs.Count; index++)
                {
                    var port = node.Inputs[index];

                    if (!LogicState.CanConnect(sourceType, port.ValueType) ||
                        _vm.Logic.IsInputBlockedByOtherInstance(
                            node,
                            port.Id))
                    {
                        continue;
                    }

                    var center = new Point(node.X, GetInputY(node, index));
                    double distance = Distance(point, center);
                    if (distance > bestDistance)
                        continue;

                    bestDistance = distance;
                    bestNode = node;
                    bestPort = port;
                }
            }

            return (bestNode, bestPort);
        }

        /// <summary>
        /// Ищет приёмник под указателем: выходную ноду элемента,
        /// ноду DASH или уже подключённую к ним входную ноду.
        /// </summary>
        private (LogicNode? Node, LogicPort? Port) FindSinkAtPoint(
            Point point,
            LogicValueType sourceType)
        {
            foreach (var sink in _vm.Logic.Nodes
                         .Where(node => node.Kind is
                             LogicNodeKind.ElementSink or LogicNodeKind.Dash))
            {
                if (_draggedNode is not null &&
                    (sink.Id == _draggedNode.Id ||
                     LogicState.AreSameLogicalNode(_draggedNode, sink)))
                {
                    continue;
                }

                foreach (var connection in _vm.Logic.Connections
                             .Where(item => item.TargetNodeId == sink.Id))
                {
                    var source = _vm.Logic.FindNode(connection.SourceNodeId);
                    if (source is null || !IsPointInsideNode(source, point))
                        continue;

                    var attachedPort = sink.Inputs.FirstOrDefault(port =>
                        port.Id == connection.TargetPortId);

                    if (attachedPort is not null &&
                        LogicState.CanConnect(sourceType, attachedPort.ValueType) &&
                        !_vm.Logic.IsInputBlockedByOtherInstance(
                            sink,
                            attachedPort.Id))
                    {
                        return (sink, attachedPort);
                    }

                    return (null, null);
                }

                if (!IsPointInsideNode(sink, point))
                    continue;

                var compatiblePort = sink.Inputs
                    .Where(port =>
                        LogicState.CanConnect(sourceType, port.ValueType) &&
                        !_vm.Logic.IsInputBlockedByOtherInstance(sink, port.Id))
                    .OrderBy(port =>
                    {
                        int index = sink.Inputs.IndexOf(port);
                        return Math.Abs(GetInputY(sink, index) - point.Y);
                    })
                    .FirstOrDefault();

                if (compatiblePort is not null)
                    return (sink, compatiblePort);
            }

            return (null, null);
        }

        private static bool IsPointInsideNode(LogicNode node, Point point)
        {
            const double margin = 12;
            double width = GetNodeWidth(node);
            double height = GetNodeHeight(node);

            return point.X >= node.X - margin &&
                   point.X <= node.X + width + margin &&
                   point.Y >= node.Y - margin &&
                   point.Y <= node.Y + height + margin;
        }

        private static double GetKindWidth(LogicNodeKind kind) =>
            kind is LogicNodeKind.ConstantTrue
                or LogicNodeKind.ConstantFalse
                or LogicNodeKind.IgnitionSt
                or LogicNodeKind.AlarmSignal
                or LogicNodeKind.Adc
                or LogicNodeKind.Di
                or LogicNodeKind.Data
                or LogicNodeKind.TimeHHMM
                or LogicNodeKind.TimeHHMMSS
                or LogicNodeKind.Gps
                or LogicNodeKind.Laptime
                or LogicNodeKind.Can1Channel
                or LogicNodeKind.Can2Channel
                or LogicNodeKind.Axis
                ? InputNodeWidth
                : NodeWidth;

        private static LogicValueType GetKindValueType(LogicNodeKind kind) =>
            kind == LogicNodeKind.Axis
                ? LogicValueType.Axis
                : kind is LogicNodeKind.Adc
                    or LogicNodeKind.Dash
                    or LogicNodeKind.Data
                    or LogicNodeKind.TimeHHMM
                    or LogicNodeKind.TimeHHMMSS
                    or LogicNodeKind.Gps
                    or LogicNodeKind.Can1Channel
                    or LogicNodeKind.Can2Channel
                    or LogicNodeKind.Convert
                    ? LogicValueType.Numeric
                    : LogicValueType.Logical;

        private static LogicValueType GetNodeValueType(LogicNode node) =>
            node.Outputs.FirstOrDefault()?.ValueType ?? LogicValueType.Any;

        /// <summary>
        /// Подсвечивает входные порты, совместимые с перетаскиваемым типом.
        /// Несовместимые приглушаются.
        /// </summary>
        private void UpdatePortHighlights(LogicValueType sourceType)
        {
            if (_highlightedType == sourceType)
                return;

            _highlightedType = sourceType;

            foreach (var item in _inputPorts)
            {
                bool occupied = _vm.Logic.IsInputBlockedByOtherInstance(
                    item.Node,
                    item.Port.Id);
                bool compatible =
                    !occupied &&
                    LogicState.CanConnect(sourceType, item.Port.ValueType);

                item.Marker.Opacity = compatible ? 1.0 : occupied ? 0.45 : 0.35;
                item.Marker.BorderBrush = compatible
                    ? PortCompatible
                    : FalseBorder;
                item.Marker.BorderThickness = new Thickness(compatible ? 3 : 2);
            }
        }

        /// <summary>
        /// Возвращает портам обычный вид.
        /// </summary>
        private void ClearPortHighlights()
        {
            if (_highlightedType is null)
                return;

            _highlightedType = null;

            foreach (var item in _inputPorts)
            {
                bool shared = _vm.Logic.HasSharedInput(item.Node, item.Port.Id);
                bool direct = _vm.Logic.HasDirectInput(item.Node, item.Port.Id);

                item.Marker.Opacity = shared && !direct ? 0.45 : 1.0;
                item.Marker.BorderBrush = Brushes.White;
                item.Marker.BorderThickness = new Thickness(2);
            }
        }

        private static Point GetOutputPoint(LogicNode node) =>
            new(node.X + GetNodeWidth(node), GetOutputY(node, 0));

        private void UpdateInspector()
        {
            InspectorFieldsPanel.Children.Clear();
            InspectorInfoPanel.Children.Clear();

            if (_selectedNode is null)
            {
                InspectorTitle.Text = "Выберите ноду";
                InspectorSubtitle.Text = "Кликните по ноде, чтобы увидеть её свойства.";
                InspectorFieldsPanel.Children.Add(new TextBlock
                {
                    Text = "Параметры появятся после выбора ноды.",
                    Foreground = MutedText,
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap
                });
                ApplyInspectorStatus();
                return;
            }

            var node = _selectedNode;
            InspectorTitle.Text = LogicState.GetDisplayName(node);
            InspectorSubtitle.Text = $"{node.Title} · {DescribeNodeKind(node)}";

            InspectorFieldsPanel.Children.Add(CreateNameEditor(node));

            if (_selectedNode.Kind == LogicNodeKind.ElementSink)
                AddConnectionSummary(_selectedNode);
            else if (LogicState.IsInputSource(_selectedNode))
                AddSourceSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Dash)
                AddDashSummary(_selectedNode);
            else if (CanChannelCatalog.IsCanKind(_selectedNode.Kind))
                AddCanSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Axis)
                AddAxisSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Convert)
                AddConvertSummary(_selectedNode);
            else if (GateCatalog.IsGateKind(_selectedNode.Kind))
                AddGateSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.LoggerSetup)
                AddLoggerSetupSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.LoggerItem)
                AddLoggerItemSummary(_selectedNode);

            if (_selectedNode.Kind == LogicNodeKind.Adc)
            {
                AddInfoText("Канал 8 — напряжение бортовой сети.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Di)
            {
                AddInfoText(
                    "Цифровой вход дисплея. Только чтение: назначить значение из логики нельзя.");
                AddInfoText(
                    $"Всего цифровых входов: {LogicState.DiChannelCount} " +
                    $"(DI.1–DI.{LogicState.DiChannelCount}).");
            }
            else if (_selectedNode.Kind == LogicNodeKind.IgnitionSt)
            {
                AddInfoText(
                    "Состояние зажигания панели. Логический выход: " +
                    "подключается к ENABLE и логическим входам.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.AlarmSignal)
            {
                AddInfoText(NativeSignalCatalog.GetAlarmDescription(
                    LogicState.GetAlarmSignal(_selectedNode)));
                AddInfoText(
                    "Сигнал аварии панели. Логический выход: " +
                    "подключается к ENABLE и логическим входам.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Laptime)
            {
                AddInfoText(
                    "Сигнал времени круга панели. Нода числовая: " +
                    "подключается к числовому Input.");
            }
            else if (_selectedNode.Kind is
                     LogicNodeKind.Data or
                     LogicNodeKind.TimeHHMM or
                     LogicNodeKind.TimeHHMMSS)
            {
                AddInfoText(
                    "Значение берётся из системных часов дисплея. " +
                    "Нода числовая: подключается к любому числовому Input.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Gps)
            {
                AddInfoText(GpsSignalCatalog.GetDescription(
                    LogicState.GetGpsSignal(_selectedNode)));
                AddInfoText(
                    "GPS-сигнал только для чтения. Нода числовая: " +
                    "подключается к любому числовому Input.");
            }
            else if (CanChannelCatalog.IsCanKind(_selectedNode.Kind))
            {
                AddInfoText(
                    "Приём CAN. Нода читает значение из кадра и выдаёт число: " +
                    "подключается к любому числовому Input.");
                AddInfoText(
                    "STD_ID — стандартный 11-битный ID (0x000…0x7FF). " +
                    "DIVIDER не может быть нулём.");
                AddInfoText(
                    "Номер канала может повторяться: при вводе существующего " +
                    "номера настройки копируются, а изменения синхронизируются.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Axis)
            {
                AddInfoText(
                    "Таблица значений для CONVERT. От 2 до 32 точек, " +
                    "по одной в строке. Дробная часть — через точку.");
                AddInfoText(
                    "Номер оси может повторяться: при вводе существующего " +
                    "номера таблица копируется, а изменения синхронизируются.");

                int points = AxisCatalog.CountPoints(
                    LogicState.GetAxisValues(_selectedNode));
                AddInfoText($"Точек: {points}.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Convert)
            {
                AddInfoText(
                    "Преобразование по двум осям AXIS. Подключите INPUT, " +
                    "AXIS_X и AXIS_Y. Оси должны иметь одинаковое число точек.");
            }
            else if (GateCatalog.IsGateKind(_selectedNode.Kind))
            {
                AddInfoText(_selectedNode.Kind switch
                {
                    LogicNodeKind.Compare =>
                        "Сравнение чисел. LEFT и RIGHT можно подключить " +
                        "или оставить числовыми значениями. Оператор >, <, =; " +
                        $"знаков после запятой — 0…{GateCatalog.MaxDecimals}.",
                    LogicNodeKind.And =>
                        $"Логическое И. Входов — {GateCatalog.MinInputs}…" +
                        $"{GateCatalog.MaxInputs}; подключите минимум " +
                        $"{GateCatalog.MinInputs}.",
                    LogicNodeKind.Or =>
                        $"Логическое ИЛИ. Входов — {GateCatalog.MinInputs}…" +
                        $"{GateCatalog.MaxInputs}; подключите минимум " +
                        $"{GateCatalog.MinInputs}.",
                    LogicNodeKind.CheckBit =>
                        "Проверка бита. На числовой INPUT можно подать " +
                        "CAN-канал или любое число. BIT — от " +
                        $"{GateCatalog.MinBit} до {GateCatalog.MaxBit}; " +
                        "выход логический.",
                    _ =>
                        "Логическое НЕ. Один вход."
                });
            }
            else if (_selectedNode.Kind == LogicNodeKind.LoggerSetup)
            {
                AddInfoText(
                    "Включает запись логов. Подключите логический ENABLE; " +
                    "логгер пишет только на карту в папку Log.");
                AddInfoText(
                    "Перед выключением питания логгер нужно выключить, " +
                    "иначе файл может остаться недописанным.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.LoggerItem)
            {
                AddInfoText(
                    "Записываемый параметр. INPUT — числовой сигнал, " +
                    $"RATE — частота из списка {string.Join(", ", LoggerCatalog.Rates)} Гц.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Wifi)
            {
                AddInfoText(
                    "Настройка Wi-Fi панели: точка доступа и клиентская сеть. " +
                    "В экспорт попадает одной строкой WIFI_SETUP; " +
                    "используется первая нода, если их несколько.");
            }

            var visibleFields = GetVisibleInspectorFields(node).ToList();

            foreach (var field in visibleFields)
                InspectorFieldsPanel.Children.Add(CreateFieldEditor(node, field));

            if (visibleFields.Count == 0)
            {
                InspectorFieldsPanel.Children.Add(new TextBlock
                {
                    Text = "Настраиваемых полей нет.",
                    Foreground = MutedText,
                    FontSize = 11
                });
            }

            ApplyInspectorStatus();
        }

        /// <summary>
        /// Поле с редактируемым именем ноды.
        /// </summary>
        private Control CreateNameEditor(LogicNode node)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("150,240,Auto"),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
            };

            var label = new TextBlock
            {
                Text = "Имя ноды",
                Foreground = MutedText,
                FontSize = 11,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);
            grid.Children.Add(label);

            var textBox = new TextBox
            {
                Text = LogicState.GetDisplayName(node),
                PlaceholderText = "автоматическое имя",
                Background = new SolidColorBrush(Color.Parse("#1E1E1E")),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.Parse("#3F3F46"))
            };
            Grid.SetColumn(textBox, 1);
            grid.Children.Add(textBox);

            void Commit()
            {
                string value = textBox.Text ?? "";

                if (string.Equals(
                        value.Trim(),
                        (node.DisplayName ?? "").Trim(),
                        StringComparison.Ordinal))
                {
                    return;
                }

                _vm.Logic.SetDisplayName(node, value);
                ShowInspectorStatus("Имя сохранено");
            }

            textBox.LostFocus += (_, _) => Commit();
            textBox.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter)
                    return;

                Commit();
                e.Handled = true;
            };

            var autoButton = new Button
            {
                Content = "Авто",
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            autoButton.Click += (_, _) =>
            {
                _vm.Logic.SetDisplayName(node, "");
                ShowInspectorStatus("Автоматическое имя");
            };
            Grid.SetColumn(autoButton, 2);
            grid.Children.Add(autoButton);

            var hint = new TextBlock
            {
                Text = $"Пустое поле — авто: " +
                       $"{LogicState.GetDefaultDisplayName(node)}",
                Foreground = MutedText,
                FontSize = 10,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(150, 2, 0, 0)
            };

            return new StackPanel
            {
                Spacing = 2,
                Children = { grid, hint }
            };
        }

        private void ShowInspectorStatus(string text)
        {
            _inspectorStatus = text;
            _inspectorStatusUntil = DateTime.UtcNow.AddSeconds(1.4);
            ApplyInspectorStatus();
            _statusTimer.Stop();
            _statusTimer.Start();
        }

        private void ApplyInspectorStatus()
        {
            bool visible = _inspectorStatus.Length > 0 &&
                           _inspectorStatusUntil > DateTime.UtcNow;

            InspectorStatus.Text = visible ? _inspectorStatus : "";
            InspectorStatus.IsVisible = visible;
        }

        private void RefreshInspector(LogicNode? node)
        {
            if (node is not null && _selectedNode?.Id == node.Id)
                UpdateInspector();
        }

        /// <summary>
        /// Поля, которые видны в инспекторе. У CAN-канала расширенные
        /// поля скрыты, пока не включён соответствующий флаг.
        /// </summary>
        private static IEnumerable<LogicField> GetVisibleInspectorFields(
            LogicNode node)
        {
            if (!CanChannelCatalog.IsCanKind(node.Kind))
                return node.Fields;

            bool advanced = LogicState.IsCanAdvanced(node);

            return node.Fields.Where(field =>
                advanced || !CanChannelCatalog.IsAdvancedField(field.Key));
        }

        /// <summary>
        /// Обновляет вкладку «Текст»: логический блок и привязки элементов.
        /// </summary>
        private void UpdateTextPreview()
        {
            LogicTextPreview.Text = LogicTextGenerator.BuildPreview(
                _vm.Logic,
                _vm.Editor.Elements);
        }

        private void OnRefreshTextClick(object? sender, RoutedEventArgs e)
        {
            UpdateTextPreview();
        }

        private async void OnCopyTextClick(object? sender, RoutedEventArgs e)
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is null)
                return;

            await clipboard.SetTextAsync(LogicTextPreview.Text ?? "");
        }

        private void AddConnectionSummary(LogicNode node)
        {
            foreach (var port in node.Inputs)
            {
                var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                    item.TargetNodeId == node.Id &&
                    item.TargetPortId == port.Id);

                var source = connection is null
                    ? null
                    : _vm.Logic.FindNode(connection.SourceNodeId);

                if (source is not null)
                {
                    AddInfoLink($"{port.Name}: {source.Title}", source);
                    continue;
                }

                var element = ElementOf(node);
                string expression = port.Id == LogicState.EnablePortId
                    ? element?.EnableExpression?.Trim() ?? ""
                    : element is ISignalInput signalInput
                        ? (signalInput.Input ?? "").Trim()
                        : "";

                AddInfoText(string.IsNullOrWhiteSpace(expression)
                    ? $"{port.Name}: не подключено"
                    : $"{port.Name}: {expression} (значение из проекта)");
            }
        }

        private void AddSourceSummary(LogicNode node)
        {
            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText("Свободная нода. Перетащите к совместимому входу.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is null)
                AddInfoText("Подключена");
            else
                AddInfoLink($"Подключена к: {target.Title}", target);
        }

        /// <summary>
        /// Сводка по системной переменной: сколько экземпляров,
        /// кто задаёт значение и куда подключён выход.
        /// </summary>
        private void AddDashSummary(LogicNode node)
        {
            string signal = LogicState.GetDashSignal(node);
            int count = _vm.Logic.CountDashInstances(signal);
            string? source = _vm.Logic.GetDashWriterExpression(signal);

            AddInfoText(DashSignalCatalog.GetDescription(signal));
            AddInfoText($"Экземпляров: {count}. Значение общее для всех.");
            AddInfoText(source is null
                ? "Значение задаёт дисплей."
                : $"Значение задаёт логика: {source}.");

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is not null)
            {
                var target = _vm.Logic.FindNode(connection.TargetNodeId);
                if (target is not null)
                    AddInfoLink($"Выход подключён к: {target.Title}", target);
            }
        }

        /// <summary>
        /// Сводка по CAN-каналу: шина, номер, занятость и подключение.
        /// </summary>
        private void AddCanSummary(LogicNode node)
        {
            int bus = CanChannelCatalog.GetBusNumber(node.Kind);
            int channel = LogicState.GetCanChannel(node);
            int count = _vm.Logic.CountCanChannelInstances(node.Kind, channel);

            AddInfoText($"Шина CAN{bus}, канал {channel}.");

            if (count > 1)
            {
                AddInfoText(
                    $"Канал используется {count} нодами: можно подключить " +
                    $"к {count} входам.");

                bool mismatch = _vm.Logic.Nodes.Any(other =>
                    other.Id != node.Id &&
                    other.Kind == node.Kind &&
                    LogicState.GetCanChannel(other) == channel &&
                    !LogicState.HaveSameCanSettings(node, other));

                if (mismatch)
                {
                    AddInfoText(
                        "Внимание: настройки экземпляров канала различаются.");
                }
            }
            else
            {
                AddInfoText("Один экземпляр канала.");
            }

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText(
                    "Свободная нода. Перетащите к числовому Input.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        /// <summary>
        /// Сводка по оси AXIS: номер, количество экземпляров и подключение.
        /// </summary>
        private void AddAxisSummary(LogicNode node)
        {
            int number = LogicState.GetAxisNumber(node);
            int count = _vm.Logic.CountAxisInstances(number);

            AddInfoText($"Ось AXIS.{number}.");

            if (count > 1)
            {
                AddInfoText(
                    $"Ось используется {count} нодами: можно подключить " +
                    $"к {count} входам CONVERT.");

                bool mismatch = _vm.Logic.Nodes.Any(other =>
                    other.Id != node.Id &&
                    other.Kind == LogicNodeKind.Axis &&
                    LogicState.GetAxisNumber(other) == number &&
                    !LogicState.HaveSameAxisSettings(node, other));

                if (mismatch)
                {
                    AddInfoText(
                        "Внимание: таблицы экземпляров оси различаются.");
                }
            }
            else
            {
                AddInfoText("Один экземпляр оси.");
            }

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText(
                    "Свободная нода. Подключите к входу CONVERT.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        /// <summary>
        /// Сводка по CONVERT: текущие входы, оси, ошибки и подключение.
        /// </summary>
        private void AddConvertSummary(LogicNode node)
        {
            int number = LogicState.GetConvertNumber(node);
            ConvertBinding binding = _vm.Logic.GetConvertBinding(node);
            int count = _vm.Logic.CountConvertInstances(number);

            AddInfoText($"CONVERT.{number}.");

            AddInfoText(binding.InputExpression is null
                ? "INPUT: не подключён"
                : $"INPUT: {binding.InputExpression}");

            AddInfoText(binding.AxisXNumber is null
                ? "AXIS_X: не подключён"
                : $"AXIS_X: AXIS.{binding.AxisXNumber} " +
                  $"({binding.AxisXPoints} точек)");

            AddInfoText(binding.AxisYNumber is null
                ? "AXIS_Y: не подключён"
                : $"AXIS_Y: AXIS.{binding.AxisYNumber} " +
                  $"({binding.AxisYPoints} точек)");

            if (binding.Error is not null)
                AddInfoText($"Ошибка: {binding.Error}");
            else
                AddInfoText("Готово к сборке.");

            if (count > 1)
            {
                AddInfoText(
                    $"Номер используется {count} нодами: можно подключить " +
                    $"к {count} входам элементов.");

                bool mismatch = _vm.Logic.Nodes.Any(other =>
                    other.Id != node.Id &&
                    other.Kind == LogicNodeKind.Convert &&
                    LogicState.GetConvertNumber(other) == number &&
                    !ConvertCatalog.HaveSameBindings(
                        binding,
                        _vm.Logic.GetConvertBinding(other)));

                if (mismatch)
                {
                    AddInfoText(
                        "Внимание: привязки экземпляров CONVERT различаются.");
                }
            }

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText(
                    "Свободная нода. Перетащите к числовому Input.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        /// <summary>
        /// Сводка по логической ноде.
        /// </summary>
        private void AddGateSummary(LogicNode node)
        {
            int number = LogicState.GetGateNumber(node);
            int count = _vm.Logic.CountGateInstances(node.Kind, number);
            GateBinding binding = _vm.Logic.GetGateBinding(node);

            AddInfoText($"{GateCatalog.FormatNodeName(node.Kind, number)}.");

            if (node.Kind == LogicNodeKind.CheckBit)
            {
                AddInfoText(binding.Inputs.Count > 0
                    ? $"INPUT: {binding.Inputs[0]}"
                    : "INPUT: не подключён");
                AddInfoText($"BIT: {binding.Bit}");
            }
            else if (node.Kind == LogicNodeKind.Compare)
            {
                AddInfoText($"LEFT: {binding.LeftExpression}");
                AddInfoText($"RIGHT: {binding.RightExpression}");
                AddInfoText(
                    $"Оператор: {binding.Operator}, знаков: {binding.Decimals}");
            }
            else if (GateCatalog.UsesInputCount(node.Kind))
            {
                for (int index = 0; index < binding.Inputs.Count; index++)
                    AddInfoText($"IN{index + 1}: {binding.Inputs[index]}");

                AddInfoText(
                    $"Подключено входов: {binding.Inputs.Count} " +
                    $"из {LogicState.GetGateInputCount(node)}.");
            }
            else
            {
                AddInfoText(binding.Inputs.Count > 0
                    ? $"INPUT: {binding.Inputs[0]}"
                    : "INPUT: не подключён");
            }

            if (binding.Error is not null)
                AddInfoText($"Ошибка: {binding.Error}");
            else
                AddInfoText("Готово к сборке.");

            if (count > 1)
            {
                AddInfoText(
                    $"Номер используется {count} нодами.");

                bool mismatch = _vm.Logic.Nodes.Any(other =>
                    other.Id != node.Id &&
                    other.Kind == node.Kind &&
                    LogicState.GetGateNumber(other) == number &&
                    (!GateCatalog.HaveSameSettings(node, other) ||
                     !GateCatalog.HaveSameBindings(
                         binding,
                         _vm.Logic.GetGateBinding(other))));

                if (mismatch)
                {
                    AddInfoText(
                        "Внимание: привязки экземпляров различаются.");
                }
            }

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText(
                    "Свободная нода. Подключите выход к логическому входу.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        private void AddLoggerSetupSummary(LogicNode node)
        {
            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            AddInfoText("LOGGER_SETUP.");
            AddInfoText(enable is null
                ? "ENABLE: не подключён"
                : $"ENABLE: {enable}");

            int count = _vm.Logic.Nodes.Count(item =>
                item.Kind == LogicNodeKind.LoggerSetup);

            if (count > 1)
                AddInfoText(
                    $"В графе {count} нод LOGGER_SETUP: экспортируется первая.");
        }

        private void AddLoggerItemSummary(LogicNode node)
        {
            string? input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId);
            string name = GetLoggerFieldValue(
                node,
                LoggerCatalog.NameKey,
                LoggerCatalog.DefaultName);
            string unit = GetLoggerFieldValue(
                node,
                LoggerCatalog.UnitKey,
                LoggerCatalog.DefaultUnit);
            string rate = GetLoggerFieldValue(
                node,
                LoggerCatalog.RateKey,
                LoggerCatalog.DefaultRate.ToString());
            string dataType = GetLoggerFieldValue(
                node,
                LoggerCatalog.DataTypeKey,
                LoggerCatalog.DefaultDataType);
            string decimals = GetLoggerFieldValue(
                node,
                LoggerCatalog.DecimalKey,
                LoggerCatalog.DefaultDecimal.ToString());
            string min = GetLoggerFieldValue(
                node,
                LoggerCatalog.MinKey,
                LoggerCatalog.DefaultMin.ToString());
            string max = GetLoggerFieldValue(
                node,
                LoggerCatalog.MaxKey,
                LoggerCatalog.DefaultMax.ToString());

            AddInfoText($"LOGGER_ITEM: {name}" +
                             (unit.Length == 0 ? "" : $" [{unit}]"));
            AddInfoText(input is null
                ? "INPUT: не подключён"
                : $"INPUT: {input}");
            AddInfoText(
                $"RATE: {rate} Гц · DATA_TYPE: {dataType} · DECIMAL: {decimals}");
            AddInfoText($"MIN: {min} · MAX: {max}");
            AddInfoText(input is null
                ? "Не готов к сборке."
                : "Готово к сборке.");
        }

        private static string GetLoggerFieldValue(
            LogicNode node,
            string key,
            string fallback)
        {
            string value = node.Fields
                .FirstOrDefault(field => field.Key == key)
                ?.Value ?? "";

            return value.Length == 0 ? fallback : value;
        }

        private void AddInfoText(string text)
        {
            InspectorInfoPanel.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = MutedText,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap
            });
        }

        /// <summary>
        /// Строка информации со ссылкой на ноду: клик выбирает ноду
        /// и центрирует вид на ней.
        /// </summary>
        private void AddInfoLink(string text, LogicNode? target)
        {
            var block = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(Color.Parse("#7FB6FF")),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Cursor = new Cursor(StandardCursorType.Hand)
            };

            if (target is not null)
            {
                block.PointerPressed += (_, e) =>
                {
                    _selectedNode = target;
                    Rebuild();
                    CenterOnNode(target);
                    e.Handled = true;
                };
            }

            InspectorInfoPanel.Children.Add(block);
        }

        private string DescribeNodeKind(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => "Входная нода · true",
            LogicNodeKind.ConstantFalse => "Входная нода · false",
            LogicNodeKind.IgnitionSt => "Входная нода · зажигание",
            LogicNodeKind.AlarmSignal => "Входная нода · сигнал аварии",
            LogicNodeKind.Laptime => "Входная нода · время круга",
            LogicNodeKind.Adc => "Входная нода · АЦП",
            LogicNodeKind.Di => "Входная нода · цифровой вход",
            LogicNodeKind.Data => "Входная нода · дата из системы",
            LogicNodeKind.TimeHHMM => "Входная нода · время ЧЧ:ММ",
            LogicNodeKind.TimeHHMMSS => "Входная нода · время ЧЧ:ММ:СС",
            LogicNodeKind.Gps => "Входная нода · GPS",
            LogicNodeKind.Dash => "Системная переменная дисплея",
            LogicNodeKind.Can1Channel => "Промежуточная нода · приём CAN 1",
            LogicNodeKind.Can2Channel => "Промежуточная нода · приём CAN 2",
            LogicNodeKind.Axis => "Промежуточная нода · таблица AXIS",
            LogicNodeKind.Convert => "Промежуточная нода · преобразование по осям",
            LogicNodeKind.Compare => "Логическая нода · сравнение",
            LogicNodeKind.And => "Логическая нода · И",
            LogicNodeKind.Or => "Логическая нода · ИЛИ",
            LogicNodeKind.Not => "Логическая нода · НЕ",
            LogicNodeKind.CheckBit => "Логическая нода · проверка бита",
            LogicNodeKind.LoggerSetup => "Служебная нода · включение логгера",
            LogicNodeKind.LoggerItem => "Служебная нода · параметр логгера",
            LogicNodeKind.Wifi => "Служебная нода · настройка Wi-Fi",
            LogicNodeKind.ElementSink => "Выходная нода элемента",
            _ => node.Kind.ToString()
        };

        private Control CreateFieldEditor(LogicNode? node, LogicField field)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("150,300"),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
            };

            var label = new TextBlock
            {
                Text = field.Label,
                Foreground = MutedText,
                FontSize = 11,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);
            grid.Children.Add(label);

            Control editor = field.FieldType switch
            {
                LogicFieldType.Boolean => CreateBooleanEditor(node, field),
                LogicFieldType.Enum => CreateEnumEditor(node, field),
                LogicFieldType.Number => CreateTextEditor(node, field, true),
                LogicFieldType.Table => CreateTableEditor(node, field),
                _ => CreateTextEditor(node, field, false)
            };

            Grid.SetColumn(editor, 1);
            grid.Children.Add(editor);
            return grid;
        }

        private Control CreateBooleanEditor(LogicNode? node, LogicField field)
        {
            var checkBox = new CheckBox
            {
                IsChecked = field.BoolValue,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            checkBox.Click += (_, _) =>
                CommitField(node, field, checkBox.IsChecked == true ? "1" : "0");

            return checkBox;
        }

        private Control CreateEnumEditor(LogicNode? node, LogicField field)
        {
            var options = field.Options.ToList();
            int selectedIndex = options.IndexOf(field.Value);
            if (selectedIndex < 0)
                selectedIndex = 0;

            var comboBox = new ComboBox
            {
                ItemsSource = options,
                SelectedIndex = selectedIndex,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
            };

            comboBox.SelectionChanged += (_, _) =>
            {
                if (comboBox.SelectedItem is string value)
                    CommitField(node, field, value);
            };

            return comboBox;
        }

        private Control CreateTextEditor(
            LogicNode? node,
            LogicField field,
            bool isNumber)
        {
            var textBox = new TextBox
            {
                Text = field.Value,
                Background = new SolidColorBrush(Color.Parse("#1E1E1E")),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.Parse("#3F3F46")),
                TextAlignment = isNumber
                    ? Avalonia.Media.TextAlignment.Right
                    : Avalonia.Media.TextAlignment.Left
            };

            void Commit()
            {
                string value = textBox.Text ?? "";

                if (isNumber &&
                    !double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                {
                    textBox.Text = field.Value;
                    return;
                }

                CommitField(node, field, value);
            }

            textBox.LostFocus += (_, _) => Commit();
            textBox.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter)
                    return;

                Commit();
                e.Handled = true;
            };

            return textBox;
        }

        /// <summary>
        /// Редактор таблицы AXIS: значения по одному в строке.
        /// </summary>
        private Control CreateTableEditor(LogicNode? node, LogicField field)
        {
            var textBox = new TextBox
            {
                Text = AxisCatalog.FormatForEditor(field.Value),
                AcceptsReturn = true,
                TextWrapping = TextWrapping.NoWrap,
                MinHeight = 110,
                MaxHeight = 240,
                Background = new SolidColorBrush(Color.Parse("#1E1E1E")),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.Parse("#3F3F46"))
            };

            ScrollViewer.SetVerticalScrollBarVisibility(
                textBox,
                ScrollBarVisibility.Auto);
            ScrollViewer.SetHorizontalScrollBarVisibility(
                textBox,
                ScrollBarVisibility.Auto);

            textBox.LostFocus += (_, _) =>
                CommitAxisTable(node, field, textBox.Text ?? "");

            textBox.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter ||
                    !e.KeyModifiers.HasFlag(KeyModifiers.Control))
                {
                    return;
                }

                CommitAxisTable(node, field, textBox.Text ?? "");
                e.Handled = true;
            };

            return new StackPanel
            {
                Children =
                {
                    textBox,
                    new TextBlock
                    {
                        Text = "2–32 значения, по одному в строке.",
                        Foreground = MutedText,
                        FontSize = 10,
                        Margin = new Thickness(0, 3, 0, 0)
                    }
                }
            };
        }

        private void CommitAxisTable(
            LogicNode? node,
            LogicField field,
            string text)
        {
            if (node is not { Kind: LogicNodeKind.Axis } axis)
                return;

            if (!_vm.Logic.TrySetAxisField(axis, field, text, out string error))
            {
                _vm.ShowWarning(error);
                RefreshInspector(node);
                return;
            }

            ShowInspectorStatus("Таблица применена");
        }

        private void CommitField(
            LogicNode? node,
            LogicField field,
            string value)
        {
            if (node is { } gate &&
                GateCatalog.IsGateKind(gate.Kind))
            {
                if (field.Value == value &&
                    field.Key != GateCatalog.NumberKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetGateField(
                        gate,
                        field,
                        value,
                        out string gateError))
                {
                    _vm.ShowWarning(gateError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Convert } convert)
            {
                if (field.Value == value)
                    return;

                if (!_vm.Logic.TrySetConvertField(
                        convert,
                        field,
                        value,
                        out string convertError))
                {
                    _vm.ShowWarning(convertError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Axis } axis)
            {
                if (field.Value == value &&
                    field.Key != AxisCatalog.NumberKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetAxisField(axis, field, value, out string error))
                {
                    _vm.ShowWarning(error);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { } canNode &&
                CanChannelCatalog.IsCanKind(canNode.Kind))
            {
                if (field.Value == value &&
                    field.Key != CanChannelCatalog.ChannelKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetCanField(
                        canNode,
                        field,
                        value,
                        out string error))
                {
                    _vm.ShowWarning(error);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.LoggerItem } loggerItem)
            {
                if (field.Value == value)
                    return;

                if (!_vm.Logic.TrySetLoggerField(
                        loggerItem,
                        field,
                        value,
                        out string loggerError))
                {
                    _vm.ShowWarning(loggerError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Dash } dash &&
                field.Key == LogicState.DashSignalFieldKey)
            {
                _vm.Logic.SetDashSignal(dash, value);
                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Gps } gps &&
                field.Key == LogicState.GpsSignalFieldKey)
            {
                _vm.Logic.SetGpsSignal(gps, value);
                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.AlarmSignal } alarm &&
                field.Key == LogicState.AlarmSignalFieldKey)
            {
                _vm.Logic.SetAlarmSignal(alarm, value);
                ShowInspectorStatus("Применено");
                return;
            }

            if (field.Value == value)
                return;

            field.Value = value;

            if (node is { Kind: LogicNodeKind.Adc } adc &&
                field.Key == LogicState.AdcChannelFieldKey)
            {
                adc.Title = $"ADC.{value}";
            }
            else if (node is { Kind: LogicNodeKind.Di } di &&
                     field.Key == LogicState.DiChannelFieldKey)
            {
                di.Title = $"DI.{value}";
            }

            _vm.Logic.NotifyChanged();
            ShowInspectorStatus("Применено");
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Key != Key.Delete)
                return;

            if (e.Source is TextBox or ComboBox)
                return;

            if (_selectedNode is null || _selectedNode.IsFixed)
                return;

            var node = _selectedNode;
            _selectedNode = null;

            if (_vm.Logic.DeleteNode(node))
                e.Handled = true;
        }

        private static double GetNodeWidth(LogicNode node) =>
            IsInputChip(node) ? InputNodeWidth : NodeWidth;

        private static double GetNodeHeight(LogicNode node)
        {
            int outputRows = node.Outputs.Count;
            int inputStart = Math.Max(1, outputRows);

            return RowHeight * Math.Max(
                1,
                Math.Max(outputRows, inputStart + node.Inputs.Count));
        }

        private static double GetOutputY(LogicNode node, int index) =>
            node.Y + index * RowHeight + RowHeight / 2.0;

        private static double GetInputY(LogicNode node, int index) =>
            node.Y +
            (Math.Max(1, node.Outputs.Count) + index) * RowHeight +
            RowHeight / 2.0;

        private static double GetOutputPortOffset(LogicNode node) => RowHeight / 2.0;

        private static double Distance(Point a, Point b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Цвет порта по типу значения.
        /// </summary>
        private static IBrush GetPortBrush(LogicPort port) => port.ValueType switch
        {
            LogicValueType.Logical => PortLogical,
            LogicValueType.Numeric => PortNumeric,
            LogicValueType.Text => PortText,
            LogicValueType.Axis => PortAxis,
            _ => PortAny
        };

        private static IBrush GetNodeBackground(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBackground,
            LogicNodeKind.ConstantFalse => FalseBackground,
            LogicNodeKind.IgnitionSt => IgnitionBackground,
            LogicNodeKind.AlarmSignal => AlarmBackground,
            LogicNodeKind.Adc => AdcBackground,
            LogicNodeKind.Di => DiBackground,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBackground,
            LogicNodeKind.Dash => DashBackground,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBackground,
            LogicNodeKind.Axis => AxisBackground,
            LogicNodeKind.Convert => ConvertBackground,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBackground,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBackground,
            LogicNodeKind.Wifi => WifiBackground,
            LogicNodeKind.ElementSink => SinkBackground,
            _ => node.Kind == LogicNodeKind.Gps ? GpsBackground : NodeBackground
        };

        private static IBrush GetNodeBorder(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBorder,
            LogicNodeKind.ConstantFalse => FalseBorder,
            LogicNodeKind.IgnitionSt => IgnitionBorder,
            LogicNodeKind.AlarmSignal => AlarmBorder,
            LogicNodeKind.Adc => AdcBorder,
            LogicNodeKind.Di => DiBorder,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBorder,
            LogicNodeKind.Dash => DashBorder,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
            LogicNodeKind.Axis => AxisBorder,
            LogicNodeKind.Convert => ConvertBorder,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBorder,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBorder,
            LogicNodeKind.Wifi => WifiBorder,
            LogicNodeKind.ElementSink => SinkBorder,
            _ => node.Kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
        };

        private static IBrush GetNodeAccent(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => PortLogical,
            LogicNodeKind.ConstantFalse => FalseBorder,
            LogicNodeKind.IgnitionSt => IgnitionBorder,
            LogicNodeKind.AlarmSignal => AlarmBorder,
            LogicNodeKind.Adc => AdcBorder,
            LogicNodeKind.Di => DiBorder,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBorder,
            LogicNodeKind.Dash => DashBorder,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
            LogicNodeKind.Axis => AxisBorder,
            LogicNodeKind.Convert => ConvertBorder,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBorder,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBorder,
            LogicNodeKind.Wifi => WifiBorder,
            LogicNodeKind.ElementSink => SinkBorder,
            _ => node.Kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
        };

        /// <summary>
        /// Свечение выбранной ноды и связанных экземпляров DASH.
        /// </summary>
        private static BoxShadows GetNodeGlow(bool isSelected, bool isSharedPeer)
        {
            if (isSelected)
            {
                return new BoxShadows(new BoxShadow
                {
                    Blur = 14,
                    Spread = 2,
                    Color = Color.Parse("#AAFFD166")
                });
            }

            if (isSharedPeer)
            {
                return new BoxShadows(new BoxShadow
                {
                    Blur = 10,
                    Spread = 1,
                    Color = Color.Parse("#66E0C8FF")
                });
            }

            return default;
        }

        private static IBrush GetBackground(LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBackground,
            LogicNodeKind.ConstantFalse => FalseBackground,
            LogicNodeKind.IgnitionSt => IgnitionBackground,
            LogicNodeKind.AlarmSignal => AlarmBackground,
            LogicNodeKind.Adc => AdcBackground,
            LogicNodeKind.Di => DiBackground,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBackground,
            LogicNodeKind.Dash => DashBackground,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBackground,
            LogicNodeKind.Axis => AxisBackground,
            LogicNodeKind.Convert => ConvertBackground,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBackground,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBackground,
            LogicNodeKind.Wifi => WifiBackground,
            _ => kind == LogicNodeKind.Gps ? GpsBackground : NodeBackground
        };

        private static IBrush GetBorder(LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBorder,
            LogicNodeKind.ConstantFalse => FalseBorder,
            LogicNodeKind.IgnitionSt => IgnitionBorder,
            LogicNodeKind.AlarmSignal => AlarmBorder,
            LogicNodeKind.Adc => AdcBorder,
            LogicNodeKind.Di => DiBorder,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBorder,
            LogicNodeKind.Dash => DashBorder,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
            LogicNodeKind.Axis => AxisBorder,
            LogicNodeKind.Convert => ConvertBorder,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBorder,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBorder,
            LogicNodeKind.Wifi => WifiBorder,
            _ => kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
        };

        private static IBrush GetPortBrush(LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.ConstantTrue => PortLogical,
            LogicNodeKind.ConstantFalse => PortLogical,
            LogicNodeKind.IgnitionSt => PortLogical,
            LogicNodeKind.AlarmSignal => PortLogical,
            LogicNodeKind.Laptime => PortNumeric,
            LogicNodeKind.Wifi => PortAny,
            LogicNodeKind.Adc => PortNumeric,
            LogicNodeKind.Di => PortLogical,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                PortNumeric,
            LogicNodeKind.Dash => PortNumeric,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => PortNumeric,
            LogicNodeKind.Axis => PortAxis,
            LogicNodeKind.Convert => PortNumeric,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => PortLogical,
            LogicNodeKind.LoggerSetup => PortLogical,
            LogicNodeKind.LoggerItem => PortNumeric,
            _ => kind == LogicNodeKind.Gps ? PortNumeric : PortAny
        };
    }
}
