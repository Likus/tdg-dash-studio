// ============================================================================
// LogicEditorWindow.axaml.Part3.cs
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
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow : Window
    {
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
                    or LogicNodeKind.Counter
                    or LogicNodeKind.CanStream
                    or LogicNodeKind.Peak
                    or LogicNodeKind.Math
                    or LogicNodeKind.Memory
                    ? LogicValueType.Numeric
                    : kind is LogicNodeKind.Can1Out
                        or LogicNodeKind.Can2Out
                        or LogicNodeKind.Led
                        or LogicNodeKind.TvSetup
                        ? LogicValueType.Any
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
                    Foreground = PanelMutedText,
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
            else if (_selectedNode.Kind == LogicNodeKind.Timer)
                AddTimerSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Counter)
                AddCounterSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.CanStream)
                AddCanStreamSummary(_selectedNode);
            else if (ExtraNodeCatalog.IsCanOutKind(_selectedNode.Kind))
                AddCanOutSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Peak)
                AddPeakSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Math)
                AddMathSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Memory)
                AddMemorySummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.Led)
                AddLedSummary(_selectedNode);
            else if (_selectedNode.Kind == LogicNodeKind.TvSetup)
                AddTvSetupSummary(_selectedNode);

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
            else if (_selectedNode.Kind == LogicNodeKind.Timer)
            {
                AddInfoText(
                    "Таймер TIM. Подключите логический ENABLE. HI и LO — " +
                    "миллисекунды или флаг R; R включает режим перевзвода.");
                AddInfoText(
                    "Выход логический: подключается к ENABLE и логическим входам.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Counter)
            {
                AddInfoText(
                    "Счётчик COUNTER. UP, DOWN и RESET срабатывают по фронту. " +
                    "Выход числовой: подключается к DIGT, COMPARE и другим " +
                    "числовым входам.");
                AddInfoText(
                    "TYPE OVER переполняет счётчик по кругу, LIMIT останавливает " +
                    "на границах MIN/MAX. REMEMBER зависит от прошивки.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.CanStream)
            {
                AddInfoText(
                    "CAN_STREAM собирает биты в пакет. Подключите нужные " +
                    "BIT_7…BIT_0; неподключённые биты не попадают в строку.");
            }
            else if (ExtraNodeCatalog.IsCanOutKind(_selectedNode.Kind))
            {
                AddInfoText(
                    "CAN1_OUT/CAN2_OUT отправляют поле в кадр. Ноды с одним " +
                    "номером образуют один кадр: заголовок берётся из первой " +
                    "ноды с подключённым INPUT.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Peak)
            {
                AddInfoText(
                    "PEAK запоминает максимум или минимум INPUT. RESET " +
                    "сбрасывает пик к RESET_VALUE.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Math)
            {
                AddInfoText(
                    "MATH — числовое выражение. Используйте сигналы и номера " +
                    "нод, например ADC.1+27*8.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Memory)
            {
                AddInfoText(
                    "MEMORY запоминает INPUT по фронту WRITE. Выход доступен " +
                    "другим числовым входам.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.Led)
            {
                AddInfoText(
                    "LED управляет цветом по ENABLE. Цвет задаётся в формате " +
                    "0xRRGGBB.");
            }
            else if (_selectedNode.Kind == LogicNodeKind.TvSetup)
            {
                AddInfoText(
                    "TV_SETUP настраивает видеовыход: стандарт и ориентацию. " +
                    "В экспорт попадает первая нода.");
            }

            var visibleFields = GetVisibleInspectorFields(node).ToList();

            foreach (var field in visibleFields)
                InspectorFieldsPanel.Children.Add(CreateFieldEditor(node, field));

            if (visibleFields.Count == 0)
            {
                InspectorFieldsPanel.Children.Add(new TextBlock
                {
                    Text = "Настраиваемых полей нет.",
                    Foreground = PanelMutedText,
                    FontSize = 11
                });
            }

            ApplyInspectorStatus();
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
            string? description = DescribeElement(node);

            if (!string.IsNullOrWhiteSpace(description))
                AddInfoText(description);

            var element = ElementOf(node);
            if (element is not null &&
                !string.IsNullOrWhiteSpace(element.Group))
            {
                AddInfoText($"Группа: {element.Group}.");
            }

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
    }
}
