// ============================================================================
// LogicEditorWindow.axaml.cs
// ============================================================================
// Часть partial-класса LogicEditorWindow.
//
// Автор: Likus
// 28.11.2026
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
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views
{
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

        private static readonly IBrush NodeBackground = new SolidColorBrush(Color.Parse("#405A5A66"));
        private static readonly IBrush SinkBackground = new SolidColorBrush(Color.Parse("#4039C6D6"));
        private static readonly IBrush TrueBackground = new SolidColorBrush(Color.Parse("#403CCB7F"));
        private static readonly IBrush FalseBackground = new SolidColorBrush(Color.Parse("#40E06C6C"));
        private static readonly IBrush DashBackground = new SolidColorBrush(Color.Parse("#40B58BFF"));
        private static readonly IBrush SharedBackground = new SolidColorBrush(Color.Parse("#40E0C8FF"));
        private static readonly IBrush AdcBackground = new SolidColorBrush(Color.Parse("#404A90E2"));
        private static readonly IBrush DiBackground = new SolidColorBrush(Color.Parse("#402FD3A6"));
        private static readonly IBrush SystemBackground = new SolidColorBrush(Color.Parse("#405AA9E6"));
        private static readonly IBrush GpsBackground = new SolidColorBrush(Color.Parse("#40A3D977"));
        private static readonly IBrush CanBackground = new SolidColorBrush(Color.Parse("#40E0A458"));
        private static readonly IBrush AxisBackground = new SolidColorBrush(Color.Parse("#406FC3D9"));
        private static readonly IBrush ConvertBackground = new SolidColorBrush(Color.Parse("#408C9EFF"));
        private static readonly IBrush TimerBackground = new SolidColorBrush(Color.Parse("#40E0B45A"));
        private static readonly IBrush CounterBackground = new SolidColorBrush(Color.Parse("#405FD3A6"));
        private static readonly IBrush GateBackground = new SolidColorBrush(Color.Parse("#40E07A9A"));
        private static readonly IBrush LoggerBackground = new SolidColorBrush(Color.Parse("#405FB88A"));
        private static readonly IBrush LoggerBorder = new SolidColorBrush(Color.Parse("#5FB88A"));
        private static readonly IBrush WifiBackground = new SolidColorBrush(Color.Parse("#408FA8FF"));
        private static readonly IBrush WifiBorder = new SolidColorBrush(Color.Parse("#8FA8FF"));
        private static readonly IBrush IgnitionBackground = new SolidColorBrush(Color.Parse("#40C7D96B"));
        private static readonly IBrush IgnitionBorder = new SolidColorBrush(Color.Parse("#C7D96B"));
        private static readonly IBrush AlarmBackground = new SolidColorBrush(Color.Parse("#40E0805A"));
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
        private static readonly IBrush TimerBorder = new SolidColorBrush(Color.Parse("#E0B45A"));
        private static readonly IBrush CounterBorder = new SolidColorBrush(Color.Parse("#5FD3A6"));
        private static readonly IBrush GateBorder = new SolidColorBrush(Color.Parse("#E07A9A"));
        private static readonly IBrush SelectedBorder = new SolidColorBrush(Color.Parse("#FFD166"));
        private static readonly IBrush PortLogical = new SolidColorBrush(Color.Parse("#3CCB7F"));
        private static readonly IBrush PortNumeric = new SolidColorBrush(Color.Parse("#4A90E2"));
        private static readonly IBrush PortText = new SolidColorBrush(Color.Parse("#E0A458"));
        private static readonly IBrush PortAxis = new SolidColorBrush(Color.Parse("#E879F9"));
        private static readonly IBrush PortAny = new SolidColorBrush(Color.Parse("#A8A8B4"));
        private static readonly IBrush PortCompatible = new SolidColorBrush(Color.Parse("#7CF0B0"));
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

            SubscribeToThemeChanges();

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
                _vm.Logic.Changed += OnLogicChangedForHistory;
                _vm.Project.ProjectLoaded += OnProjectLoadedForHistory;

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
                _history.Reset(_vm.Logic.ToDocument());
            };

            Closed += (_, _) =>
            {
                _vm.Logic.Refreshed -= OnLogicRefreshed;
                _vm.Logic.Changed -= OnLogicChangedForHistory;
                _vm.Project.ProjectLoaded -= OnProjectLoadedForHistory;
            };
        }

        private void OnLogicRefreshed(object? sender, EventArgs e) =>
            HandleLogicRefreshed();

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
                         LogicNodeKind.CheckBit,
                         LogicNodeKind.Timer,
                         LogicNodeKind.Counter,
                         LogicNodeKind.CanStream,
                         LogicNodeKind.Can1Out,
                         LogicNodeKind.Can2Out,
                         LogicNodeKind.Peak,
                         LogicNodeKind.Math,
                         LogicNodeKind.Memory
                     })
            {
                InputPalettePanel.Children.Add(CreatePaletteItem(kind));
            }

            InputPalettePanel.Children.Add(CreatePaletteSection("Служебные"));

            foreach (var kind in new[]
                     {
                         LogicNodeKind.LoggerSetup,
                         LogicNodeKind.LoggerItem,
                         LogicNodeKind.Wifi,
                         LogicNodeKind.Led,
                         LogicNodeKind.TvSetup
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
            Foreground = PanelMutedText,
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
                Foreground = UiTheme.Brush("UiTextPrimary", "#FFFFFF"),
                FontWeight = FontWeight.SemiBold,
                FontSize = 13
            };
            Grid.SetColumn(titleText, 0);
            Grid.SetRow(titleText, 0);
            content.Children.Add(titleText);

            var subtitleText = new TextBlock
            {
                Text = subtitle,
                Foreground = PanelMutedText,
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
                BorderBrush = UiTheme.Brush("UiTextPrimary", "#FFFFFF"),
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
            LogicNodeKind.Timer => ("TIM", "таймер"),
            LogicNodeKind.Counter => ("COUNTER", "счётчик"),
            LogicNodeKind.CanStream => ("CAN_STREAM", "сборка битов"),
            LogicNodeKind.Can1Out => ("CAN1_OUT", "отправка CAN 1"),
            LogicNodeKind.Can2Out => ("CAN2_OUT", "отправка CAN 2"),
            LogicNodeKind.Peak => ("PEAK", "пик сигнала"),
            LogicNodeKind.Math => ("MATH", "выражение"),
            LogicNodeKind.Memory => ("MEMORY", "память значения"),
            LogicNodeKind.Led => ("LED", "светодиод"),
            LogicNodeKind.TvSetup => ("TV_SETUP", "видеовыход"),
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

            PruneSelection();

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
                // Ручная позиция оставляет за собой пустой слот:
                // ноды ниже не подтягиваются вверх.
                if (sinks[i].HasManualPosition)
                    continue;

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
            bool isSelected = IsNodeSelected(node);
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
                Foreground = UiTheme.Brush("UiTextPrimary", "#FFFFFF"),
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
                        Foreground = PanelMutedText,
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
                        SelectSingleNode(node);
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
                marker.PointerPressed += (_, e) =>
                {
                    if (e.GetCurrentPoint(marker).Properties.IsRightButtonPressed)
                    {
                        OnNodePressed(node, e);
                        return;
                    }

                    BeginConnectionDrag(node, port, e);
                };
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
                LogicNodeKind.Timer => GetTimerSubtitle(node),
                LogicNodeKind.Counter => GetCounterSubtitle(node),
                LogicNodeKind.CanStream => GetCanStreamSubtitle(node),
                LogicNodeKind.Can1Out or LogicNodeKind.Can2Out =>
                    GetCanOutSubtitle(node),
                LogicNodeKind.Peak => GetPeakSubtitle(node),
                LogicNodeKind.Math => GetMathSubtitle(node),
                LogicNodeKind.Memory => GetMemorySubtitle(node),
                LogicNodeKind.Led => GetLedSubtitle(node),
                LogicNodeKind.TvSetup => GetTvSetupSubtitle(node),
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

        private string GetCanStreamSubtitle(LogicNode node)
        {
            int connected = node.Inputs.Count(port =>
                _vm.Logic.GetInputExpression(node, port.Id) is not null);

            return $"битов: {connected} из {node.Inputs.Count}";
        }

        private string GetCanOutSubtitle(LogicNode node)
        {
            string input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId) ?? "INPUT не подключён";

            return $"STD_ID {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.StdIdKey, "0x000")} · {input}";
        }

        private string GetPeakSubtitle(LogicNode node)
        {
            string input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId) ?? "INPUT не подключён";

            return $"{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.PeakTypeKey, "MAX")} · {input}";
        }

        private static string GetMathSubtitle(LogicNode node) =>
            ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.ExpressionKey, "");

        private string GetMemorySubtitle(LogicNode node)
        {
            string write = _vm.Logic.GetInputExpression(
                node,
                ExtraNodeCatalog.WritePortId) ?? "WRITE не подключён";
            string input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId) ?? "INPUT не подключён";

            return $"{write} · {input}";
        }

        private string GetLedSubtitle(LogicNode node)
        {
            string enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId) ?? "HI";

            return $"{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.ColorKey, "0x00FF00")} · {enable}";
        }

        private static string GetTvSetupSubtitle(LogicNode node) =>
            $"{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.TvTypeKey, "NTSC")} · " +
            $"{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.FlipKey, "VH")}";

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

        private string GetTimerSubtitle(LogicNode node)
        {
            string hi = TimerCatalog.GetValue(
                node,
                TimerCatalog.HighKey,
                TimerCatalog.DefaultHigh);
            string lo = TimerCatalog.GetValue(
                node,
                TimerCatalog.LowKey,
                TimerCatalog.DefaultLow);

            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            return $"HI {hi} · LO {lo} · " +
                   (enable is null ? "ENABLE не подключён" : $"ENABLE {enable}");
        }

        private string GetCounterSubtitle(LogicNode node)
        {
            string? up = _vm.Logic.GetInputExpression(node, LogicState.UpPortId);
            int min = CounterCatalog.GetInt(
                node,
                CounterCatalog.MinKey,
                CounterCatalog.DefaultMin);
            int max = CounterCatalog.GetInt(
                node,
                CounterCatalog.MaxKey,
                CounterCatalog.DefaultMax);

            return $"{(up is null ? "UP не подключён" : $"UP {up}")} · " +
                   $"{min}…{max} · {CounterCatalog.GetType(node)}";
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
    }
}
