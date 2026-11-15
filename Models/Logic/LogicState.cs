// ============================================================================
// LogicState.cs
// ============================================================================
// Состояние графа логики: входные ноды-источники, выходные ноды элементов
// и связи между ними.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Хранит граф логики и синхронизирует его с элементами проекта.
    /// </summary>
    public sealed class LogicState
    {
        /// <summary>Префикс ID выходной ноды элемента.</summary>
        public const string ElementNodePrefix = "element:";

        /// <summary>ID порта ENABLE.</summary>
        public const string EnablePortId = "enable";

        /// <summary>ID порта INPUT.</summary>
        public const string InputPortId = "input";

        /// <summary>ID выходного порта источника.</summary>
        public const string ValuePortId = "value";

        /// <summary>ID входного порта AXIS_X.</summary>
        public const string AxisXPortId = "axis_x";

        /// <summary>ID входного порта AXIS_Y.</summary>
        public const string AxisYPortId = "axis_y";

        /// <summary>ID левого входа COMPARE.</summary>
        public const string LeftPortId = "left";

        /// <summary>ID правого входа COMPARE.</summary>
        public const string RightPortId = "right";

        /// <summary>ID входного порта AND/OR по номеру 1…10.</summary>
        public static string GetGateInputPortId(int index) => $"in{index}";

        /// <summary>Ключ поля канала ADC.</summary>
        public const string AdcChannelFieldKey = "channel";

        /// <summary>Ключ поля канала цифрового входа DI.</summary>
        public const string DiChannelFieldKey = "channel";

        /// <summary>Количество цифровых входов DI.</summary>
        public const int DiChannelCount = 5;

        /// <summary>Ключ поля системной переменной DASH_*.</summary>
        public const string DashSignalFieldKey = "signal";

        /// <summary>Ключ поля GPS-сигнала.</summary>
        public const string GpsSignalFieldKey = "signal";

        /// <summary>Ключ поля сигнала аварии ALARM_*.</summary>
        public const string AlarmSignalFieldKey = "signal";

        private readonly Dictionary<string, Element> _elementsById = new();
        private bool _suppressChanged;
        private bool _suspendReconcile;

        /// <summary>
        /// Все ноды графа.
        /// </summary>
        public ObservableCollection<LogicNode> Nodes { get; } = new();

        /// <summary>
        /// Все связи графа.
        /// </summary>
        public ObservableCollection<LogicConnection> Connections { get; } = new();

        /// <summary>
        /// Пользовательские изменения графа: связи, перемещение, поля.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Изменение состава нод: добавлен/удалён элемент, изменено имя.
        /// </summary>
        public event EventHandler? Refreshed;

        /// <summary>
        /// Находит ноду по ID.
        /// </summary>
        public LogicNode? FindNode(string id) =>
            Nodes.FirstOrDefault(node => node.Id == id);

        /// <summary>
        /// Находит выходную ноду элемента.
        /// </summary>
        public LogicNode? FindElementNode(string elementId) =>
            Nodes.FirstOrDefault(node =>
                node.Kind == LogicNodeKind.ElementSink &&
                node.ElementId == elementId);

        /// <summary>
        /// Создаёт ноду-источник (входную или промежуточную)
        /// и добавляет её на холст.
        /// </summary>
        public LogicNode AddInputNode(LogicNodeKind kind, double x, double y)
        {
            var node = CreateInputNode(kind, x, y, 1);
            Nodes.Add(node);
            return node;
        }

        /// <summary>
        /// Удаляет ноду и все её связи. Выходные ноды элементов не удаляются.
        /// </summary>
        public bool DeleteNode(LogicNode node)
        {
            if (node.IsFixed)
                return false;

            LogicNode? dashReplacement = null;

            if (node.Kind == LogicNodeKind.Dash)
            {
                string signal = GetDashSignal(node);

                dashReplacement = Nodes.FirstOrDefault(other =>
                    other.Id != node.Id &&
                    other.Kind == LogicNodeKind.Dash &&
                    GetDashSignal(other) == signal);

                var inputConnection = Connections.FirstOrDefault(connection =>
                    connection.TargetNodeId == node.Id &&
                    connection.TargetPortId == InputPortId);

                if (dashReplacement is not null &&
                    inputConnection is not null &&
                    !HasConnection(dashReplacement.Id, InputPortId))
                {
                    inputConnection.TargetNodeId = dashReplacement.Id;
                    inputConnection.TargetPortId = InputPortId;
                }
            }

            if (dashReplacement is not null)
            {
                var outgoing = Connections
                    .Where(connection => connection.SourceNodeId == node.Id)
                    .ToList();

                bool replacementBusy = Connections.Any(connection =>
                    connection.SourceNodeId == dashReplacement.Id);

                if (!replacementBusy &&
                    outgoing.Count > 0 &&
                    dashReplacement.Outputs.Count > 0)
                {
                    outgoing[0].SourceNodeId = dashReplacement.Id;
                    outgoing[0].SourcePortId = dashReplacement.Outputs[0].Id;
                }
            }

            foreach (var connection in Connections
                         .Where(item => item.SourceNodeId == node.Id)
                         .ToList())
            {
                var target = FindNode(connection.TargetNodeId);
                if (target is null || target.ElementId is null ||
                    !_elementsById.TryGetValue(target.ElementId, out var element))
                {
                    continue;
                }

                if (connection.TargetPortId == EnablePortId)
                {
                    element.EnableExpression = "HI";
                }
                else if (connection.TargetPortId == InputPortId &&
                         element is ISignalInput signalInput)
                {
                    signalInput.Input = "";
                }
            }

            if (node.Kind != LogicNodeKind.Dash)
            {
                var replacement = Nodes.FirstOrDefault(other =>
                    AreSameLogicalNode(node, other));

                if (replacement is not null)
                {
                    var groupIds = GetSharedGroupIds(node);

                    foreach (var connection in Connections
                                 .Where(item => item.TargetNodeId == node.Id)
                                 .ToList())
                    {
                        bool busy = Connections.Any(other =>
                            other.Id != connection.Id &&
                            other.TargetPortId == connection.TargetPortId &&
                            other.TargetNodeId != node.Id &&
                            groupIds.Contains(other.TargetNodeId));

                        if (busy)
                            Connections.Remove(connection);
                        else
                            connection.TargetNodeId = replacement.Id;
                    }
                }
            }

            RemoveConnectionsForNode(node.Id);
            Nodes.Remove(node);
            NotifyChanged();
            return true;
        }

        /// <summary>
        /// Создаёт копию ноды со смещением и без связей.
        /// Входы дубликата общие с остальными нодами того же идентификатора.
        /// </summary>
        public LogicNode? DuplicateNode(LogicNode node)
        {
            if (node.IsFixed)
                return null;

            var copy = CloneNode(node);
            Nodes.Add(copy);
            NotifyChanged();
            return copy;
        }

        private static LogicNode CloneNode(LogicNode node)
        {
            var copy = new LogicNode
            {
                Kind = node.Kind,
                Title = node.Title,
                X = node.X + 24,
                Y = node.Y + 24,
                HasManualPosition = node.HasManualPosition,
                IsFixed = false
            };

            foreach (var port in node.Inputs)
            {
                copy.Inputs.Add(new LogicPort
                {
                    Id = port.Id,
                    Name = port.Name,
                    ValueType = port.ValueType
                });
            }

            foreach (var port in node.Outputs)
            {
                copy.Outputs.Add(new LogicPort
                {
                    Id = port.Id,
                    Name = port.Name,
                    ValueType = port.ValueType
                });
            }

            foreach (var field in node.Fields)
            {
                copy.Fields.Add(new LogicField
                {
                    Key = field.Key,
                    Label = field.Label,
                    FieldType = field.FieldType,
                    Value = field.Value,
                    Options = field.Options.ToList()
                });
            }

            return copy;
        }

        /// <summary>
        /// Связывает выходной порт источника с входным портом приёмника.
        /// Один выходной порт подключается только к одному входу.
        /// </summary>
        public void Connect(
            LogicNode source,
            LogicPort sourcePort,
            LogicNode target,
            LogicPort targetPort)
        {
            if (!source.Outputs.Contains(sourcePort) ||
                !target.Inputs.Contains(targetPort))
            {
                return;
            }

            if (!CanConnect(sourcePort.ValueType, targetPort.ValueType))
                return;

            if (target.Kind == LogicNodeKind.Dash &&
                source.Kind == LogicNodeKind.Dash &&
                GetDashSignal(source) == GetDashSignal(target))
            {
                return;
            }

            if (WouldCreateCycle(source, target))
                return;

            if (IsInputBlockedByOtherInstance(target, targetPort.Id))
                return;

            var targetGroupIds = GetSharedGroupIds(target);

            var oldTargetConnections = Connections
                .Where(connection =>
                    targetGroupIds.Contains(connection.TargetNodeId) &&
                    connection.TargetPortId == targetPort.Id)
                .ToList();

            var oldSources = oldTargetConnections
                .Select(connection => FindNode(connection.SourceNodeId))
                .Where(node => node is not null)
                .Cast<LogicNode>()
                .Distinct()
                .ToList();

            foreach (var connection in oldTargetConnections)
                Connections.Remove(connection);

            if (target.Kind == LogicNodeKind.Dash)
            {
                string signal = GetDashSignal(target);

                var otherWriters = Connections
                    .Where(connection =>
                    {
                        if (connection.TargetPortId != InputPortId)
                            return false;

                        var otherTarget = FindNode(connection.TargetNodeId);
                        return otherTarget is { Kind: LogicNodeKind.Dash } &&
                               GetDashSignal(otherTarget) == signal;
                    })
                    .ToList();

                oldSources.AddRange(otherWriters
                    .Select(connection => FindNode(connection.SourceNodeId))
                    .Where(node => node is not null)
                    .Cast<LogicNode>()
                    .Distinct());

                foreach (var connection in otherWriters)
                    Connections.Remove(connection);
            }

            // Входной источник (HI, ADC, DASH, ALARM и т.п.) — общий:
            // один и тот же сигнал может питать несколько входов.
            // Служебные ноды логгера остаются «один выход — один вход».
            if (!CanShareOutput(source))
            {
                var sourceConnections = Connections
                    .Where(connection =>
                        connection.SourceNodeId == source.Id &&
                        connection.SourcePortId == sourcePort.Id)
                    .ToList();

                foreach (var connection in sourceConnections)
                    Connections.Remove(connection);
            }

            Connections.Add(new LogicConnection
            {
                SourceNodeId = source.Id,
                SourcePortId = sourcePort.Id,
                TargetNodeId = target.Id,
                TargetPortId = targetPort.Id
            });

            foreach (var oldSource in oldSources.Distinct())
            {
                if (oldSource.Id == source.Id)
                    continue;

                if (IsInputSource(oldSource) &&
                    !Connections.Any(connection => connection.SourceNodeId == oldSource.Id))
                {
                    Nodes.Remove(oldSource);
                }
            }

            NotifyChanged();
        }

        /// <summary>
        /// Проверяет, не создаст ли новое ребро source → target цикл.
        /// </summary>
        private bool WouldCreateCycle(LogicNode source, LogicNode target)
        {
            var stack = new Stack<LogicNode>();
            var visited = new HashSet<string>();
            var sourceGroupIds = GetSharedGroupIds(source);
            stack.Push(target);

            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (!visited.Add(node.Id))
                    continue;

                if (sourceGroupIds.Contains(node.Id))
                    return true;

                var nodeGroupIds = GetSharedGroupIds(node);

                foreach (var connection in Connections.Where(item =>
                             nodeGroupIds.Contains(item.SourceNodeId)))
                {
                    var next = FindNode(connection.TargetNodeId);
                    if (next is not null)
                        stack.Push(next);
                }
            }

            return false;
        }

        /// <summary>
        /// Проверяет совместимость типов портов.
        /// </summary>
        public static bool CanConnect(LogicValueType source, LogicValueType target) =>
            source == target ||
            source == LogicValueType.Any ||
            target == LogicValueType.Any;

        /// <summary>
        /// Является ли нода входным источником HI/LO/ADC/DI/DATA/TIME/GPS.
        /// </summary>
        public static bool IsInputSource(LogicNode node) =>
            node.Kind is LogicNodeKind.ConstantTrue
                or LogicNodeKind.ConstantFalse
                or LogicNodeKind.Adc
                or LogicNodeKind.Di
                or LogicNodeKind.Data
                or LogicNodeKind.TimeHHMM
                or LogicNodeKind.TimeHHMMSS
                or LogicNodeKind.Gps
                or LogicNodeKind.IgnitionSt
                or LogicNodeKind.AlarmSignal
                or LogicNodeKind.Laptime;

        /// <summary>
        /// Может ли выход этой ноды питать несколько входов сразу.
        /// Сигналы, таблицы и вычисляемые значения общие; исключение —
        /// служебные ноды логгера и выходные ноды элементов.
        /// </summary>
        public static bool CanShareOutput(LogicNode node) =>
            node.Kind is not (LogicNodeKind.ElementSink or
                LogicNodeKind.LoggerSetup or
                LogicNodeKind.LoggerItem);

        /// <summary>
        /// Канал ADC (1–8). Если поле некорректно, возвращает 1.
        /// </summary>
        public static int GetAdcChannel(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == AdcChannelFieldKey);

            if (int.TryParse(field?.Value, out int channel) &&
                channel >= 1 &&
                channel <= 8)
            {
                return channel;
            }

            return TryParseChannelFromTitle(node.Title, "ADC.", 8) ?? 1;
        }

        /// <summary>
        /// Канал цифрового входа DI (1–5). Если поле некорректно, возвращает 1.
        /// </summary>
        public static int GetDiChannel(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == DiChannelFieldKey);

            if (int.TryParse(field?.Value, out int channel) &&
                channel >= 1 &&
                channel <= DiChannelCount)
            {
                return channel;
            }

            return TryParseChannelFromTitle(node.Title, "DI.", DiChannelCount) ?? 1;
        }

        private static int? TryParseChannelFromTitle(
            string? title,
            string prefix,
            int maxChannel)
        {
            if (string.IsNullOrWhiteSpace(title) ||
                !title.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return int.TryParse(title.Substring(prefix.Length), out int channel) &&
                   channel >= 1 &&
                   channel <= maxChannel
                ? channel
                : null;
        }

        /// <summary>
        /// Номер канала CAN (1–999). Если поле некорректно,
        /// номер восстанавливается из заголовка ноды.
        /// </summary>
        public static int GetCanChannel(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == CanChannelCatalog.ChannelKey);

            if (CanChannelCatalog.TryParseChannel(field?.Value, out int channel))
                return channel;

            return CanChannelCatalog.TryParseNodeName(node.Title, node.Kind, out channel)
                ? channel
                : 1;
        }

        /// <summary>
        /// Включены ли расширенные поля CAN-канала.
        /// </summary>
        public static bool IsCanAdvanced(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == CanChannelCatalog.AdvancedKey);

            return field?.BoolValue == true;
        }

        /// <summary>
        /// Сколько нод используют этот канал на выбранной шине.
        /// </summary>
        public int CountCanChannelInstances(LogicNodeKind kind, int channel) =>
            Nodes.Count(node =>
                node.Kind == kind &&
                GetCanChannel(node) == channel);

        /// <summary>
        /// Следующий свободный номер канала на выбранной шине.
        /// </summary>
        public int NextFreeCanChannel(LogicNodeKind kind)
        {
            var used = Nodes
                .Where(node => node.Kind == kind)
                .Select(GetCanChannel)
                .ToHashSet();

            for (int channel = 1; channel <= CanChannelCatalog.MaxChannel; channel++)
            {
                if (!used.Contains(channel))
                    return channel;
            }

            return CanChannelCatalog.MaxChannel;
        }

        /// <summary>
        /// Проверяет и сохраняет поле CAN-канала. При ошибке поле
        /// остаётся прежним, а текст ошибки возвращается в error.
        /// </summary>
        public bool TrySetCanField(
            LogicNode node,
            LogicField field,
            string value,
            out string error)
        {
            error = "";

            if (!CanChannelCatalog.IsCanKind(node.Kind))
            {
                error = "Нода не является CAN-каналом.";
                return false;
            }

            var actualField = node.Fields.FirstOrDefault(item =>
                item.Key == field.Key);

            if (actualField is null)
            {
                error = "Поле CAN-канала не найдено.";
                return false;
            }

            field = actualField;

            if (field.Key == CanChannelCatalog.ChannelKey)
            {
                if (!CanChannelCatalog.TryParseChannel(value, out int channel))
                {
                    error = $"Канал должен быть целым числом " +
                            $"от 1 до {CanChannelCatalog.MaxChannel}.";
                    return false;
                }

                var existing = Nodes.FirstOrDefault(other =>
                    other.Id != node.Id &&
                    other.Kind == node.Kind &&
                    GetCanChannel(other) == channel);

                field.Value = channel.ToString(CultureInfo.InvariantCulture);
                node.Title = CanChannelCatalog.FormatNodeName(node.Kind, channel);

                if (existing is not null)
                    CopyCanSettings(existing, node);

                NotifyChanged();
                return true;
            }

            var definition = CanChannelCatalog.FindField(field.Key);
            if (definition is null)
            {
                error = "Неизвестное поле CAN-канала.";
                return false;
            }

            if (!CanChannelCatalog.TryNormalizeValue(
                    definition,
                    value,
                    out string normalized,
                    out error))
            {
                return false;
            }

            field.Value = normalized;
            CopyCanFieldToSharedNodes(node, field.Key, normalized);
            NotifyChanged();
            return true;
        }

        /// <summary>
        /// Копирует настройки CAN-канала из существующей ноды.
        /// Номер канала не копируется: он уже задан у приёмника.
        /// </summary>
        private static void CopyCanSettings(LogicNode source, LogicNode target)
        {
            foreach (var definition in CanChannelCatalog.BaseFields
                         .Concat(new[] { CanChannelCatalog.AdvancedField })
                         .Concat(CanChannelCatalog.AdvancedFields))
            {
                string value = CanChannelCatalog.GetValue(source, definition);

                if (!CanChannelCatalog.TryNormalizeValue(
                        definition,
                        value,
                        out string normalized,
                        out _))
                {
                    normalized = definition.DefaultValue;
                }

                var targetField = target.Fields.FirstOrDefault(field =>
                    field.Key == definition.Key);

                if (targetField is not null)
                    targetField.Value = normalized;
            }
        }

        /// <summary>
        /// Повторяет значение поля во всех нодах того же канала,
        /// чтобы экземпляры одного канала не расходились.
        /// </summary>
        private void CopyCanFieldToSharedNodes(
            LogicNode node,
            string key,
            string value)
        {
            int channel = GetCanChannel(node);

            foreach (var other in Nodes.Where(other =>
                         other.Id != node.Id &&
                         other.Kind == node.Kind &&
                         GetCanChannel(other) == channel))
            {
                if (key == CanChannelCatalog.AdvancedKey)
                {
                    CopyCanSettings(node, other);
                    continue;
                }

                var field = other.Fields.FirstOrDefault(item =>
                    item.Key == key);

                if (field is not null)
                    field.Value = value;
            }
        }

        /// <summary>
        /// Совпадают ли настройки двух нод одного CAN-канала.
        /// </summary>
        public static bool HaveSameCanSettings(LogicNode left, LogicNode right)
        {
            foreach (var definition in CanChannelCatalog.BaseFields
                         .Concat(new[] { CanChannelCatalog.AdvancedField })
                         .Concat(CanChannelCatalog.AdvancedFields))
            {
                string leftValue = CanChannelCatalog.GetValue(left, definition);
                string rightValue = CanChannelCatalog.GetValue(right, definition);

                if (!string.Equals(leftValue, rightValue, StringComparison.Ordinal))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Номер оси AXIS. Если поле некорректно, номер
        /// восстанавливается из заголовка ноды.
        /// </summary>
        public static int GetAxisNumber(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == AxisCatalog.NumberKey);

            if (AxisCatalog.TryParseNumber(field?.Value, out int number))
                return number;

            return AxisCatalog.TryParseNodeName(node.Title, out number)
                ? number
                : 1;
        }

        /// <summary>
        /// Значения оси AXIS в нативном виде через |.
        /// </summary>
        public static string GetAxisValues(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == AxisCatalog.ValuesKey);

            return field?.Value ?? AxisCatalog.DefaultValues;
        }

        /// <summary>
        /// Сколько нод используют этот номер оси.
        /// </summary>
        public int CountAxisInstances(int number) =>
            Nodes.Count(node =>
                node.Kind == LogicNodeKind.Axis &&
                GetAxisNumber(node) == number);

        /// <summary>
        /// Следующий свободный номер оси.
        /// </summary>
        public int NextFreeAxisNumber()
        {
            var used = Nodes
                .Where(node => node.Kind == LogicNodeKind.Axis)
                .Select(GetAxisNumber)
                .ToHashSet();

            for (int number = 1; number <= AxisCatalog.MaxNumber; number++)
            {
                if (!used.Contains(number))
                    return number;
            }

            return AxisCatalog.MaxNumber;
        }

        /// <summary>
        /// Проверяет и сохраняет поле AXIS. При ошибке поле
        /// остаётся прежним, а текст ошибки возвращается в error.
        /// </summary>
        public bool TrySetAxisField(
            LogicNode node,
            LogicField field,
            string value,
            out string error)
        {
            error = "";

            if (node.Kind != LogicNodeKind.Axis)
            {
                error = "Нода не является таблицей AXIS.";
                return false;
            }

            var actualField = node.Fields.FirstOrDefault(item =>
                item.Key == field.Key);

            if (actualField is null)
            {
                error = "Поле AXIS не найдено.";
                return false;
            }

            field = actualField;

            if (field.Key == AxisCatalog.NumberKey)
            {
                if (!AxisCatalog.TryParseNumber(value, out int number))
                {
                    error = $"Номер оси должен быть целым числом " +
                            $"от 1 до {AxisCatalog.MaxNumber}.";
                    return false;
                }

                var existing = Nodes.FirstOrDefault(other =>
                    other.Id != node.Id &&
                    other.Kind == LogicNodeKind.Axis &&
                    GetAxisNumber(other) == number);

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                node.Title = AxisCatalog.FormatNodeName(number);

                if (existing is not null)
                    CopyAxisSettings(existing, node);

                NotifyChanged();
                return true;
            }

            if (field.Key == AxisCatalog.ValuesKey)
            {
                if (!AxisCatalog.TryParseValues(
                        value,
                        out List<double> values,
                        out error))
                {
                    return false;
                }

                field.Value = AxisCatalog.FormatValues(values);
                CopyAxisValuesToSharedNodes(node, field.Value);
                NotifyChanged();
                return true;
            }

            error = "Неизвестное поле AXIS.";
            return false;
        }

        /// <summary>
        /// Копирует таблицу оси из существующей ноды.
        /// Номер оси не копируется: он уже задан у приёмника.
        /// </summary>
        private static void CopyAxisSettings(LogicNode source, LogicNode target)
        {
            string values = GetAxisValues(source);

            if (!AxisCatalog.TryParseValues(values, out List<double> parsed, out _))
                parsed = new List<double> { 0, 1 };

            var targetField = target.Fields.FirstOrDefault(field =>
                field.Key == AxisCatalog.ValuesKey);

            if (targetField is not null)
                targetField.Value = AxisCatalog.FormatValues(parsed);
        }

        /// <summary>
        /// Повторяет таблицу оси во всех нодах того же номера.
        /// </summary>
        private void CopyAxisValuesToSharedNodes(LogicNode node, string values)
        {
            int number = GetAxisNumber(node);

            foreach (var other in Nodes.Where(other =>
                         other.Id != node.Id &&
                         other.Kind == LogicNodeKind.Axis &&
                         GetAxisNumber(other) == number))
            {
                var field = other.Fields.FirstOrDefault(item =>
                    item.Key == AxisCatalog.ValuesKey);

                if (field is not null)
                    field.Value = values;
            }
        }

        /// <summary>
        /// Совпадают ли таблицы двух нод одной оси.
        /// </summary>
        public static bool HaveSameAxisSettings(LogicNode left, LogicNode right) =>
            string.Equals(
                GetAxisValues(left),
                GetAxisValues(right),
                StringComparison.Ordinal);

        /// <summary>
        /// Номер CONVERT. Если поле некорректно, номер
        /// восстанавливается из заголовка ноды.
        /// </summary>
        public static int GetConvertNumber(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == ConvertCatalog.NumberKey);

            if (ConvertCatalog.TryParseNumber(field?.Value, out int number))
                return number;

            return ConvertCatalog.TryParseNodeName(node.Title, out number)
                ? number
                : 1;
        }

        /// <summary>
        /// Сколько нод используют этот номер CONVERT.
        /// </summary>
        public int CountConvertInstances(int number) =>
            Nodes.Count(node =>
                node.Kind == LogicNodeKind.Convert &&
                GetConvertNumber(node) == number);

        /// <summary>
        /// Следующий свободный номер CONVERT.
        /// </summary>
        public int NextFreeConvertNumber()
        {
            var used = Nodes
                .Where(node => node.Kind == LogicNodeKind.Convert)
                .Select(GetConvertNumber)
                .ToHashSet();

            for (int number = 1; number <= ConvertCatalog.MaxNumber; number++)
            {
                if (!used.Contains(number))
                    return number;
            }

            return ConvertCatalog.MaxNumber;
        }

        /// <summary>
        /// Проверяет и сохраняет номер CONVERT.
        /// </summary>
        public bool TrySetConvertField(
            LogicNode node,
            LogicField field,
            string value,
            out string error)
        {
            error = "";

            if (node.Kind != LogicNodeKind.Convert)
            {
                error = "Нода не является CONVERT.";
                return false;
            }

            var actualField = node.Fields.FirstOrDefault(item =>
                item.Key == field.Key);

            if (actualField is null)
            {
                error = "Поле CONVERT не найдено.";
                return false;
            }

            if (actualField.Key != ConvertCatalog.NumberKey)
            {
                error = "Неизвестное поле CONVERT.";
                return false;
            }

            if (!ConvertCatalog.TryParseNumber(value, out int number))
            {
                error = $"Номер CONVERT должен быть целым числом " +
                        $"от 1 до {ConvertCatalog.MaxNumber}.";
                return false;
            }

            if (GetConvertNumber(node) != number)
                DetachInputsForGroupChange(node);

            actualField.Value = number.ToString(CultureInfo.InvariantCulture);
            node.Title = ConvertCatalog.FormatNodeName(number);
            NotifyChanged();
            return true;
        }

        /// <summary>
        /// Разбирает текущие привязки CONVERT и проверяет оси.
        /// </summary>
        public ConvertBinding GetConvertBinding(LogicNode node)
        {
            if (node.Kind != LogicNodeKind.Convert)
            {
                return new ConvertBinding
                {
                    Error = "Нода не является CONVERT."
                };
            }

            var inputSource = GetConnectionSource(node.Id, InputPortId);
            var axisXSource = GetConnectionSource(node.Id, AxisXPortId);
            var axisYSource = GetConnectionSource(node.Id, AxisYPortId);

            string? inputExpression = inputSource is null
                ? null
                : GetSourceExpression(inputSource);

            int? axisXNumber = axisXSource is { Kind: LogicNodeKind.Axis }
                ? GetAxisNumber(axisXSource)
                : null;

            int? axisYNumber = axisYSource is { Kind: LogicNodeKind.Axis }
                ? GetAxisNumber(axisYSource)
                : null;

            int axisXPoints = axisXSource is { Kind: LogicNodeKind.Axis }
                ? AxisCatalog.CountPoints(GetAxisValues(axisXSource))
                : 0;

            int axisYPoints = axisYSource is { Kind: LogicNodeKind.Axis }
                ? AxisCatalog.CountPoints(GetAxisValues(axisYSource))
                : 0;

            string? error = null;

            if (inputSource is null)
                error = "INPUT не подключён.";
            else if (inputSource is { Kind: LogicNodeKind.Convert } &&
                     GetConvertNumber(inputSource) == GetConvertNumber(node))
            {
                error = "CONVERT не может ссылаться на самого себя.";
            }
            else if (axisXSource is null)
                error = "AXIS_X не подключён.";
            else if (axisYSource is null)
                error = "AXIS_Y не подключён.";
            else if (axisXPoints < AxisCatalog.MinPoints ||
                     axisYPoints < AxisCatalog.MinPoints)
            {
                error = "Оси должны содержать от 2 до 32 точек.";
            }
            else if (axisXPoints != axisYPoints)
            {
                error = $"Количество точек не совпадает: " +
                        $"AXIS_X — {axisXPoints}, AXIS_Y — {axisYPoints}.";
            }

            return new ConvertBinding
            {
                InputExpression = inputExpression,
                AxisXNumber = axisXNumber,
                AxisYNumber = axisYNumber,
                AxisXPoints = axisXPoints,
                AxisYPoints = axisYPoints,
                Error = error
            };
        }

        private LogicNode? GetConnectionSource(string nodeId, string portId)
        {
            var node = FindNode(nodeId);
            if (node is null)
                return null;

            var groupIds = GetSharedGroupIds(node);
            var connection = Connections.FirstOrDefault(item =>
                groupIds.Contains(item.TargetNodeId) &&
                item.TargetPortId == portId);

            return connection is null
                ? null
                : FindNode(connection.SourceNodeId);
        }

        /// <summary>
        /// Выражение источника, подключённого к входному порту ноды.
        /// Возвращает null, если порт свободен.
        /// </summary>
        public string? GetInputExpression(LogicNode node, string portId)
        {
            var source = GetConnectionSource(node.Id, portId);
            return source is null ? null : GetSourceExpression(source);
        }

        /// <summary>
        /// Находит существующую ноду-источник по выражению или создаёт
        /// стандартную ноду для известного сигнала. Нужно для импорта
        /// элементов, у которых ENABLE/INPUT заданы текстом.
        /// </summary>
        public LogicNode? EnsureSourceNodeForExpression(
            string? expression,
            double x = 0,
            double y = 0)
        {
            string value = (expression ?? "").Trim();
            if (value.Length == 0)
                return null;

            var existing = FindSourceNodeByExpression(value);
            if (existing is not null)
                return existing;

            var node = CreateSourceNodeForExpression(value, x, y);
            if (node is null)
                return null;

            Nodes.Add(node);
            return node;
        }

        private LogicNode? FindSourceNodeByExpression(string expression) =>
            Nodes.FirstOrDefault(node =>
                !node.IsFixed &&
                node.Kind != LogicNodeKind.ElementSink &&
                node.Outputs.Count > 0 &&
                string.Equals(
                    GetSourceExpression(node),
                    expression,
                    StringComparison.OrdinalIgnoreCase));

        private LogicNode? CreateSourceNodeForExpression(
            string expression,
            double x,
            double y)
        {
            if (string.Equals(expression, "HI", StringComparison.OrdinalIgnoreCase))
                return CreateInputNode(LogicNodeKind.ConstantTrue, x, y, 1);

            if (string.Equals(expression, "LO", StringComparison.OrdinalIgnoreCase))
                return CreateInputNode(LogicNodeKind.ConstantFalse, x, y, 1);

            if (string.Equals(expression, "IGNITION_ST", StringComparison.OrdinalIgnoreCase))
                return CreateInputNode(LogicNodeKind.IgnitionSt, x, y, 1);

            if (NativeSignalCatalog.IsAlarm(expression))
                return CreateAlarmNode(x, y, NativeSignalCatalog.Normalize(expression));

            if (NativeSignalCatalog.IsLaptime(expression))
            {
                return CreateNativeSignalNode(
                    LogicNodeKind.Laptime,
                    NativeSignalCatalog.Normalize(expression),
                    LogicValueType.Numeric,
                    x,
                    y);
            }

            if (TryParseChannelExpression(expression, "ADC.", 1, 8, out int adc))
                return CreateInputNode(LogicNodeKind.Adc, x, y, adc);

            if (TryParseChannelExpression(expression, "DI.", 1, DiChannelCount, out int di))
                return CreateDiNode(x, y, di);

            if (string.Equals(expression, SystemSignalCatalog.Data, StringComparison.OrdinalIgnoreCase))
                return CreateReadOnlyValueNode(LogicNodeKind.Data, SystemSignalCatalog.Data, x, y);

            if (string.Equals(expression, SystemSignalCatalog.TimeHHMM, StringComparison.OrdinalIgnoreCase))
                return CreateReadOnlyValueNode(LogicNodeKind.TimeHHMM, SystemSignalCatalog.TimeHHMM, x, y);

            if (string.Equals(expression, SystemSignalCatalog.TimeHHMMSS, StringComparison.OrdinalIgnoreCase))
                return CreateReadOnlyValueNode(LogicNodeKind.TimeHHMMSS, SystemSignalCatalog.TimeHHMMSS, x, y);

            if (GpsSignalCatalog.IsKnown(expression))
                return CreateGpsNode(x, y, GpsSignalCatalog.Normalize(expression));

            if (DashSignalCatalog.IsKnown(expression))
                return CreateDashNode(x, y, DashSignalCatalog.Normalize(expression));

            if (CanChannelCatalog.TryParseNodeName(
                    expression,
                    LogicNodeKind.Can1Channel,
                    out int can1))
            {
                var node = CreateCanChannelNode(LogicNodeKind.Can1Channel, x, y);
                SetCanChannelNumber(node, can1);
                return node;
            }

            if (CanChannelCatalog.TryParseNodeName(
                    expression,
                    LogicNodeKind.Can2Channel,
                    out int can2))
            {
                var node = CreateCanChannelNode(LogicNodeKind.Can2Channel, x, y);
                SetCanChannelNumber(node, can2);
                return node;
            }

            if (AxisCatalog.TryParseNodeName(expression, out int axis))
            {
                var node = CreateAxisNode(x, y);
                SetNumberField(node, AxisCatalog.NumberKey, axis);
                NormalizeNodeSettings(node);
                return node;
            }

            if (ConvertCatalog.TryParseNodeName(expression, out int convert))
            {
                var node = CreateConvertNode(x, y);
                SetNumberField(node, ConvertCatalog.NumberKey, convert);
                NormalizeNodeSettings(node);
                return node;
            }

            foreach (var kind in new[]
                     {
                         LogicNodeKind.Compare,
                         LogicNodeKind.And,
                         LogicNodeKind.Or,
                         LogicNodeKind.Not,
                         LogicNodeKind.CheckBit
                     })
            {
                if (!GateCatalog.TryParseNodeName(kind, expression, out int gate))
                    continue;

                var node = CreateGateNode(kind, x, y);
                SetNumberField(node, GateCatalog.NumberKey, gate);
                NormalizeNodeSettings(node);
                return node;
            }

            return null;
        }

        private static bool TryParseChannelExpression(
            string expression,
            string prefix,
            int min,
            int max,
            out int channel)
        {
            channel = 0;

            if (!expression.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            return int.TryParse(
                       expression[prefix.Length..],
                       out channel) &&
                   channel >= min &&
                   channel <= max;
        }

        private static void SetNumberField(
            LogicNode node,
            string key,
            int number)
        {
            var field = node.Fields.FirstOrDefault(item => item.Key == key);
            if (field is not null)
                field.Value = number.ToString(CultureInfo.InvariantCulture);
        }

        private static void SetCanChannelNumber(LogicNode node, int channel)
        {
            SetNumberField(node, CanChannelCatalog.ChannelKey, channel);
            node.Title = CanChannelCatalog.FormatNodeName(node.Kind, channel);
        }

        /// <summary>
        /// Относятся ли ноды к одной логической группе:
        /// одинаковый тип и одинаковый идентификатор.
        /// DASH обрабатывается отдельно.
        /// </summary>
        public static bool AreSameLogicalNode(LogicNode left, LogicNode right)
        {
            if (left.Id == right.Id)
                return false;

            if (left.Kind != right.Kind)
                return false;

            if (left.Kind == LogicNodeKind.Dash)
            {
                return string.Equals(
                    GetDashSignal(left),
                    GetDashSignal(right),
                    StringComparison.Ordinal);
            }

            if (CanChannelCatalog.IsCanKind(left.Kind))
                return GetCanChannel(left) == GetCanChannel(right);

            if (left.Kind == LogicNodeKind.Axis)
                return GetAxisNumber(left) == GetAxisNumber(right);

            if (left.Kind == LogicNodeKind.Convert)
                return GetConvertNumber(left) == GetConvertNumber(right);

            if (GateCatalog.IsGateKind(left.Kind))
                return GetGateNumber(left) == GetGateNumber(right);

            return false;
        }

        private HashSet<string> GetSharedGroupIds(LogicNode node) =>
            Nodes
                .Where(other =>
                    other.Id == node.Id ||
                    AreSameLogicalNode(node, other))
                .Select(other => other.Id)
                .ToHashSet();

        /// <summary>
        /// При смене идентификатора нода покидает старую группу.
        /// Её прямые входы остаются у соседнего экземпляра, если он есть;
        /// иначе снимаются.
        /// </summary>
        private void DetachInputsForGroupChange(LogicNode node)
        {
            var siblings = Nodes
                .Where(other => AreSameLogicalNode(node, other))
                .ToList();

            if (siblings.Count == 0)
            {
                foreach (var connection in Connections
                             .Where(item => item.TargetNodeId == node.Id)
                             .ToList())
                {
                    Connections.Remove(connection);
                }

                return;
            }

            var siblingIds = siblings
                .Select(sibling => sibling.Id)
                .ToHashSet();
            var replacement = siblings[0];

            foreach (var connection in Connections
                         .Where(item => item.TargetNodeId == node.Id)
                         .ToList())
            {
                bool busy = Connections.Any(other =>
                    other.Id != connection.Id &&
                    other.TargetPortId == connection.TargetPortId &&
                    siblingIds.Contains(other.TargetNodeId));

                if (busy)
                    Connections.Remove(connection);
                else
                    connection.TargetNodeId = replacement.Id;
            }
        }

        private LogicConnection? GetSharedInputConnection(
            LogicNode node,
            string portId)
        {
            var groupIds = GetSharedGroupIds(node);

            return Connections.FirstOrDefault(connection =>
                groupIds.Contains(connection.TargetNodeId) &&
                connection.TargetPortId == portId);
        }

        /// <summary>
        /// Есть ли у группы подключение к этому входному порту.
        /// </summary>
        public bool HasSharedInput(LogicNode node, string portId) =>
            GetSharedInputConnection(node, portId) is not null;

        /// <summary>
        /// Подключён ли порт именно у этой ноды.
        /// </summary>
        public bool HasDirectInput(LogicNode node, string portId) =>
            Connections.Any(connection =>
                connection.TargetNodeId == node.Id &&
                connection.TargetPortId == portId);

        /// <summary>
        /// Занят ли вход другим экземпляром логической группы.
        /// Собственное подключение ноды не блокирует замену источника.
        /// </summary>
        public bool IsInputBlockedByOtherInstance(
            LogicNode node,
            string portId)
        {
            var connection = GetSharedInputConnection(node, portId);
            return connection is not null &&
                   connection.TargetNodeId != node.Id;
        }

        /// <summary>
        /// Отключает вход у всей логической группы.
        /// </summary>
        public bool DisconnectSharedInput(LogicNode node, string portId)
        {
            var groupIds = GetSharedGroupIds(node);

            var connections = Connections
                .Where(connection =>
                    groupIds.Contains(connection.TargetNodeId) &&
                    connection.TargetPortId == portId)
                .ToList();

            if (connections.Count == 0)
                return false;

            var sources = connections
                .Select(connection => FindNode(connection.SourceNodeId))
                .Where(source => source is not null)
                .Cast<LogicNode>()
                .Distinct()
                .ToList();

            ClearDisconnectedElementExpression(node, portId);

            foreach (var connection in connections)
                Connections.Remove(connection);

            foreach (var source in sources)
            {
                if (IsInputSource(source) &&
                    !Connections.Any(connection =>
                        connection.SourceNodeId == source.Id))
                {
                    Nodes.Remove(source);
                }
            }

            NotifyChanged();
            return true;
        }

        private void ClearDisconnectedElementExpression(
            LogicNode node,
            string portId)
        {
            if (node.Kind != LogicNodeKind.ElementSink ||
                node.ElementId is null ||
                !_elementsById.TryGetValue(node.ElementId, out var element))
            {
                return;
            }

            if (portId == EnablePortId)
            {
                element.EnableExpression = "HI";
            }
            else if (portId == InputPortId &&
                     element is ISignalInput signalInput)
            {
                signalInput.Input = "";
            }
        }

        /// <summary>
        /// Номер логической ноды. Если поле некорректно, номер
        /// восстанавливается из заголовка.
        /// </summary>
        public static int GetGateNumber(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.NumberKey);

            if (GateCatalog.TryParseNumber(field?.Value, out int number))
                return number;

            return GateCatalog.TryParseNodeName(node.Kind, node.Title, out number)
                ? number
                : 1;
        }

        /// <summary>
        /// Номер проверяемого бита CHECK_BIT.
        /// </summary>
        public static int GetCheckBitBit(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.BitKey);

            return GateCatalog.TryParseBit(field?.Value, out int bit)
                ? bit
                : GateCatalog.DefaultBit;
        }

        /// <summary>
        /// Количество входов AND/OR.
        /// </summary>
        public static int GetGateInputCount(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.InputCountKey);

            return GateCatalog.TryParseInputCount(field?.Value, out int count)
                ? count
                : GateCatalog.DefaultInputCount;
        }

        /// <summary>
        /// Сколько нод используют этот номер и тип.
        /// </summary>
        public int CountGateInstances(LogicNodeKind kind, int number) =>
            Nodes.Count(node =>
                node.Kind == kind &&
                GetGateNumber(node) == number);

        /// <summary>
        /// Следующий свободный номер для логической ноды.
        /// </summary>
        public int NextFreeGateNumber(LogicNodeKind kind)
        {
            var used = Nodes
                .Where(node => node.Kind == kind)
                .Select(GetGateNumber)
                .ToHashSet();

            for (int number = 1; number <= GateCatalog.MaxNumber; number++)
            {
                if (!used.Contains(number))
                    return number;
            }

            return GateCatalog.MaxNumber;
        }

        /// <summary>
        /// Проверяет и сохраняет поле логической ноды.
        /// </summary>
        public bool TrySetGateField(
            LogicNode node,
            LogicField field,
            string value,
            out string error)
        {
            error = "";

            if (!GateCatalog.IsGateKind(node.Kind))
            {
                error = "Нода не является логической.";
                return false;
            }

            var actualField = node.Fields.FirstOrDefault(item =>
                item.Key == field.Key);

            if (actualField is null)
            {
                error = "Поле логической ноды не найдено.";
                return false;
            }

            field = actualField;

            if (field.Key == GateCatalog.NumberKey)
            {
                if (!GateCatalog.TryParseNumber(value, out int number))
                {
                    error = $"Номер должен быть целым числом " +
                            $"от 1 до {GateCatalog.MaxNumber}.";
                    return false;
                }

                var existing = Nodes
                    .Where(other =>
                        other.Id != node.Id &&
                        other.Kind == node.Kind &&
                        GetGateNumber(other) == number)
                    .OrderByDescending(other => GetGateBinding(other).IsComplete)
                    .FirstOrDefault();

                if (GetGateNumber(node) != number)
                    DetachInputsForGroupChange(node);

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                node.Title = GateCatalog.FormatNodeName(node.Kind, number);

                if (existing is not null)
                    CopyGateSettings(existing, node);

                NotifyChanged();
                return true;
            }

            if (node.Kind == LogicNodeKind.Compare)
            {
                if (field.Key == GateCatalog.OperatorKey)
                {
                    if (!GateCatalog.TryNormalizeOperator(
                            value,
                            out string normalized))
                    {
                        error = "Оператор должен быть >, < или =.";
                        return false;
                    }

                    field.Value = normalized;
                    SyncGateField(node, field.Key, normalized);
                    NotifyChanged();
                    return true;
                }

                if (field.Key is GateCatalog.LeftValueKey or
                    GateCatalog.RightValueKey)
                {
                    if (!GateCatalog.TryParseValue(value, out double number))
                    {
                        error = "Значение должно быть числом.";
                        return false;
                    }

                    string normalized = GateCatalog.FormatNumber(number);
                    field.Value = normalized;
                    SyncGateField(node, field.Key, normalized);
                    NotifyChanged();
                    return true;
                }

                if (field.Key == GateCatalog.DecimalsKey)
                {
                    if (!GateCatalog.TryParseDecimals(value, out int decimals))
                    {
                        error = $"Количество знаков — от 0 до " +
                                $"{GateCatalog.MaxDecimals}.";
                        return false;
                    }

                    string normalized = decimals.ToString(CultureInfo.InvariantCulture);
                    field.Value = normalized;
                    SyncGateField(node, field.Key, normalized);
                    NotifyChanged();
                    return true;
                }
            }

            if (node.Kind == LogicNodeKind.CheckBit &&
                field.Key == GateCatalog.BitKey)
            {
                if (!GateCatalog.TryParseBit(value, out int bit))
                {
                    error = $"Бит должен быть целым числом от " +
                            $"{GateCatalog.MinBit} до {GateCatalog.MaxBit}.";
                    return false;
                }

                string normalized = bit.ToString(CultureInfo.InvariantCulture);
                field.Value = normalized;
                SyncGateField(node, field.Key, normalized);
                NotifyChanged();
                return true;
            }

            if (GateCatalog.UsesInputCount(node.Kind) &&
                field.Key == GateCatalog.InputCountKey)
            {
                if (!GateCatalog.TryParseInputCount(value, out int count))
                {
                    error = $"Количество входов — от {GateCatalog.MinInputs} " +
                            $"до {GateCatalog.MaxInputs}.";
                    return false;
                }

                int number = GetGateNumber(node);

                foreach (var other in Nodes.Where(other =>
                             other.Kind == node.Kind &&
                             GetGateNumber(other) == number))
                {
                    ApplyGateInputCount(other, count);
                }

                NotifyChanged();
                return true;
            }

            error = "Неизвестное поле логической ноды.";
            return false;
        }

        /// <summary>
        /// Проверяет и сохраняет поле параметра логгера.
        /// </summary>
        public bool TrySetLoggerField(
            LogicNode node,
            LogicField field,
            string value,
            out string error)
        {
            error = "";

            if (node.Kind != LogicNodeKind.LoggerItem)
            {
                error = "Нода не является параметром логгера.";
                return false;
            }

            var actualField = node.Fields.FirstOrDefault(item =>
                item.Key == field.Key);

            if (actualField is null)
            {
                error = "Поле параметра логгера не найдено.";
                return false;
            }

            field = actualField;

            if (field.Key == LoggerCatalog.NameKey)
            {
                string name = (value ?? "").Trim();
                field.Value = name.Length == 0
                    ? LoggerCatalog.DefaultName
                    : name;
                UpdateLoggerItemTitle(node);
                NotifyChanged();
                return true;
            }

            if (field.Key == LoggerCatalog.UnitKey)
            {
                field.Value = (value ?? "").Trim();
                NotifyChanged();
                return true;
            }

            if (field.Key == LoggerCatalog.RateKey)
            {
                if (!LoggerCatalog.TryParseRate(value, out int rate))
                {
                    error = "RATE должен быть одним из: " +
                            string.Join(", ", LoggerCatalog.Rates) + " Гц.";
                    return false;
                }

                field.Value = rate.ToString(CultureInfo.InvariantCulture);
                NotifyChanged();
                return true;
            }

            if (field.Key == LoggerCatalog.DataTypeKey)
            {
                string dataType = (value ?? "").Trim().ToUpperInvariant();

                if (!LoggerCatalog.DataTypes.Contains(dataType))
                {
                    error = "DATA_TYPE: " +
                            string.Join(", ", LoggerCatalog.DataTypes) + ".";
                    return false;
                }

                field.Value = dataType;
                NotifyChanged();
                return true;
            }

            if (field.Key == LoggerCatalog.DecimalKey)
            {
                if (!LoggerCatalog.TryParseDecimal(value, out int decimals))
                {
                    error = $"DECIMAL — целое число от 0 до " +
                            $"{LoggerCatalog.MaxDecimal}.";
                    return false;
                }

                field.Value = decimals.ToString(CultureInfo.InvariantCulture);
                NotifyChanged();
                return true;
            }

            if (field.Key is LoggerCatalog.MinKey or LoggerCatalog.MaxKey)
            {
                if (!LoggerCatalog.TryParseValue(value, out double number))
                {
                    error = "MIN и MAX должны быть числами.";
                    return false;
                }

                field.Value = LoggerCatalog.FormatNumber(number);
                NotifyChanged();
                return true;
            }

            error = "Неизвестное поле параметра логгера.";
            return false;
        }

        /// <summary>
        /// Обновляет заголовок параметра логгера по имени.
        /// </summary>
        private static void UpdateLoggerItemTitle(LogicNode node)
        {
            string name = node.Fields
                .FirstOrDefault(field => field.Key == LoggerCatalog.NameKey)
                ?.Value ?? "";

            node.Title = string.IsNullOrWhiteSpace(name)
                ? LoggerCatalog.ItemTitle
                : name.Trim();
        }

        /// <summary>
        /// Разбирает текущие привязки логической ноды.
        /// </summary>
        public GateBinding GetGateBinding(LogicNode node)
        {
            if (!GateCatalog.IsGateKind(node.Kind))
            {
                return new GateBinding
                {
                    Error = "Нода не является логической."
                };
            }

            if (node.Kind == LogicNodeKind.Compare)
                return GetCompareBinding(node);

            if (node.Kind == LogicNodeKind.CheckBit)
                return GetCheckBitBinding(node);

            if (GateCatalog.UsesInputCount(node.Kind))
                return GetMultiInputBinding(node);

            return GetNotBinding(node);
        }

        private GateBinding GetCompareBinding(LogicNode node)
        {
            var leftSource = GetConnectionSource(node.Id, LeftPortId);
            var rightSource = GetConnectionSource(node.Id, RightPortId);

            string left = leftSource is not null
                ? GetSourceExpression(leftSource)
                : GetGateNumberField(node, GateCatalog.LeftValueKey,
                    GateCatalog.DefaultLeftValue);

            string right = rightSource is not null
                ? GetSourceExpression(rightSource)
                : GetGateNumberField(node, GateCatalog.RightValueKey,
                    GateCatalog.DefaultRightValue);

            string operatorValue = node.Fields
                .FirstOrDefault(field => field.Key == GateCatalog.OperatorKey)
                ?.Value ?? GateCatalog.DefaultOperator;

            if (!GateCatalog.TryNormalizeOperator(
                    operatorValue,
                    out string op))
            {
                op = GateCatalog.DefaultOperator;
            }

            var decimalsField = node.Fields.FirstOrDefault(field =>
                field.Key == GateCatalog.DecimalsKey);

            int decimals = decimalsField is not null &&
                           GateCatalog.TryParseDecimals(
                               decimalsField.Value,
                               out int parsed)
                ? parsed
                : GateCatalog.DefaultDecimals;

            return new GateBinding
            {
                LeftExpression = left,
                RightExpression = right,
                Operator = op,
                Decimals = decimals
            };
        }

        private GateBinding GetMultiInputBinding(LogicNode node)
        {
            var inputs = new List<string>();

            foreach (var port in node.Inputs)
            {
                var source = GetConnectionSource(node.Id, port.Id);
                if (source is not null)
                    inputs.Add(GetSourceExpression(source));
            }

            if (inputs.Count < GateCatalog.MinInputs)
            {
                return new GateBinding
                {
                    Error = $"Нужно минимум {GateCatalog.MinInputs} входа, " +
                            $"подключено {inputs.Count}."
                };
            }

            var binding = new GateBinding();
            binding.Inputs.AddRange(inputs);
            return binding;
        }

        /// <summary>
        /// Привязки CHECK_BIT: числовой INPUT и номер бита.
        /// </summary>
        private GateBinding GetCheckBitBinding(LogicNode node)
        {
            var bitField = node.Fields.FirstOrDefault(field =>
                field.Key == GateCatalog.BitKey);
            bool hasBit = GateCatalog.TryParseBit(bitField?.Value, out int bit);
            int effectiveBit = hasBit ? bit : GateCatalog.DefaultBit;

            var source = GetConnectionSource(node.Id, InputPortId);

            if (source is null)
            {
                return new GateBinding
                {
                    Bit = effectiveBit,
                    Error = "INPUT не подключён."
                };
            }

            if (!hasBit)
            {
                return new GateBinding
                {
                    Bit = effectiveBit,
                    Error = $"Бит должен быть от {GateCatalog.MinBit} " +
                            $"до {GateCatalog.MaxBit}."
                };
            }

            var binding = new GateBinding { Bit = bit };
            binding.Inputs.Add(GetSourceExpression(source));
            return binding;
        }

        private GateBinding GetNotBinding(LogicNode node)
        {
            var source = GetConnectionSource(node.Id, InputPortId);

            if (source is null)
            {
                return new GateBinding
                {
                    Error = "INPUT не подключён."
                };
            }

            var binding = new GateBinding();
            binding.Inputs.Add(GetSourceExpression(source));
            return binding;
        }

        private static string GetGateNumberField(
            LogicNode node,
            string key,
            string fallback)
        {
            string value = node.Fields
                .FirstOrDefault(field => field.Key == key)?.Value ?? fallback;

            if (!GateCatalog.TryParseValue(value, out double number))
                number = 0;

            return GateCatalog.FormatNumber(number);
        }

        /// <summary>
        /// Копирует настройки логической ноды, кроме номера.
        /// </summary>
        private void CopyGateSettings(LogicNode source, LogicNode target)
        {
            foreach (var key in new[]
                     {
                         GateCatalog.OperatorKey,
                         GateCatalog.LeftValueKey,
                         GateCatalog.RightValueKey,
                         GateCatalog.DecimalsKey,
                         GateCatalog.InputCountKey,
                         GateCatalog.BitKey
                     })
            {
                var sourceField = source.Fields.FirstOrDefault(field =>
                    field.Key == key);

                if (sourceField is null)
                    continue;

                var targetField = target.Fields.FirstOrDefault(field =>
                    field.Key == key);

                if (targetField is not null)
                    targetField.Value = sourceField.Value;
            }

            if (GateCatalog.UsesInputCount(target.Kind))
            {
                int count = GetGateInputCount(source);
                int number = GetGateNumber(target);

                foreach (var other in Nodes
                             .Where(other =>
                                 other.Kind == target.Kind &&
                                 GetGateNumber(other) == number)
                             .ToList())
                {
                    ApplyGateInputCount(other, count);
                }
            }
        }

        /// <summary>
        /// Повторяет значение поля во всех экземплярах с тем же номером.
        /// </summary>
        private void SyncGateField(LogicNode node, string key, string value)
        {
            int number = GetGateNumber(node);

            foreach (var other in Nodes.Where(other =>
                         other.Id != node.Id &&
                         other.Kind == node.Kind &&
                         GetGateNumber(other) == number))
            {
                var field = other.Fields.FirstOrDefault(item =>
                    item.Key == key);

                if (field is not null)
                    field.Value = value;
            }
        }

        /// <summary>
        /// Меняет количество входов AND/OR и пересобирает порты.
        /// </summary>
        private void ApplyGateInputCount(LogicNode node, int count)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.InputCountKey);

            if (field is not null)
                field.Value = count.ToString(CultureInfo.InvariantCulture);

            EnsureAndOrPorts(node, count);
        }

        /// <summary>
        /// Системная переменная DASH_* ноды.
        /// </summary>
        public static string GetDashSignal(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == DashSignalFieldKey);

            if (DashSignalCatalog.IsKnown(field?.Value))
                return DashSignalCatalog.Normalize(field!.Value);

            if (DashSignalCatalog.IsKnown(node.Title))
                return DashSignalCatalog.Normalize(node.Title);

            return DashSignalCatalog.DefaultSignal;
        }

        /// <summary>
        /// GPS-сигнал ноды.
        /// </summary>
        public static string GetGpsSignal(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GpsSignalFieldKey);

            if (GpsSignalCatalog.IsKnown(field?.Value))
                return GpsSignalCatalog.Normalize(field!.Value);

            if (GpsSignalCatalog.IsKnown(node.Title))
                return GpsSignalCatalog.Normalize(node.Title);

            return GpsSignalCatalog.DefaultSignal;
        }

        /// <summary>
        /// Меняет GPS-сигнал ноды.
        /// </summary>
        public void SetGpsSignal(LogicNode node, string signal)
        {
            if (node.Kind != LogicNodeKind.Gps)
                return;

            string normalized = GpsSignalCatalog.Normalize(signal);

            EnsureEnumField(
                node,
                GpsSignalFieldKey,
                "Сигнал",
                normalized,
                GpsSignalCatalog.Names.ToList());

            node.Title = normalized;
            NotifyChanged();
        }

        /// <summary>
        /// Сигнал аварии ноды.
        /// </summary>
        public static string GetAlarmSignal(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == AlarmSignalFieldKey);

            if (NativeSignalCatalog.IsAlarm(field?.Value))
                return NativeSignalCatalog.Normalize(field!.Value);

            if (NativeSignalCatalog.IsAlarm(node.Title))
                return NativeSignalCatalog.Normalize(node.Title);

            return NativeSignalCatalog.DefaultAlarm;
        }

        /// <summary>
        /// Меняет сигнал аварии ноды.
        /// </summary>
        public void SetAlarmSignal(LogicNode node, string signal)
        {
            if (node.Kind != LogicNodeKind.AlarmSignal)
                return;

            string normalized = NativeSignalCatalog.NormalizeAlarm(signal);

            EnsureEnumField(
                node,
                AlarmSignalFieldKey,
                "Сигнал",
                normalized,
                NativeSignalCatalog.GetAlarmOptions(normalized));

            node.Title = normalized;
            NotifyChanged();
        }

        /// <summary>
        /// Меняет системную переменную ноды. Экземпляры одной переменной
        /// делят значение, поэтому вторая запись в ту же переменную
        /// не создаётся: приоритет остаётся у уже назначенного источника.
        /// </summary>
        public void SetDashSignal(LogicNode node, string signal)
        {
            if (node.Kind != LogicNodeKind.Dash)
                return;

            string normalized = DashSignalCatalog.Normalize(signal);
            string current = GetDashSignal(node);
            if (current == normalized)
                return;

            if (HasConnection(node.Id, InputPortId))
            {
                var oldReplacement = Nodes.FirstOrDefault(other =>
                    other.Id != node.Id &&
                    other.Kind == LogicNodeKind.Dash &&
                    GetDashSignal(other) == current &&
                    !HasConnection(other.Id, InputPortId));

                var connection = Connections.FirstOrDefault(item =>
                    item.TargetNodeId == node.Id &&
                    item.TargetPortId == InputPortId);

                if (oldReplacement is not null && connection is not null)
                {
                    connection.TargetNodeId = oldReplacement.Id;
                    connection.TargetPortId = InputPortId;
                }
            }

            var field = node.Fields.FirstOrDefault(item =>
                item.Key == DashSignalFieldKey);

            if (field is null)
            {
                field = new LogicField
                {
                    Key = DashSignalFieldKey,
                    Label = "Сигнал",
                    FieldType = LogicFieldType.Enum,
                    Options = DashSignalCatalog.Names.ToList()
                };
                node.Fields.Add(field);
            }

            field.Value = normalized;
            node.Title = normalized;

            bool hasExistingWriter = Nodes.Any(other =>
                other.Id != node.Id &&
                other.Kind == LogicNodeKind.Dash &&
                GetDashSignal(other) == normalized &&
                HasConnection(other.Id, InputPortId));

            if (hasExistingWriter)
                DetachInputConnection(node);

            NotifyChanged();
        }

        /// <summary>
        /// Количество экземпляров переменной DASH_*.
        /// </summary>
        public int CountDashInstances(string signal)
        {
            string normalized = DashSignalCatalog.Normalize(signal);
            return Nodes.Count(node =>
                node.Kind == LogicNodeKind.Dash &&
                GetDashSignal(node) == normalized);
        }

        /// <summary>
        /// Источник, назначенный переменной DASH_*, или null.
        /// </summary>
        public LogicNode? FindDashWriter(string signal)
        {
            string normalized = DashSignalCatalog.Normalize(signal);

            var writer = Nodes.FirstOrDefault(node =>
                node.Kind == LogicNodeKind.Dash &&
                GetDashSignal(node) == normalized &&
                HasConnection(node.Id, InputPortId));

            if (writer is null)
                return null;

            var connection = Connections.First(connection =>
                connection.TargetNodeId == writer.Id &&
                connection.TargetPortId == InputPortId);

            return FindNode(connection.SourceNodeId);
        }

        /// <summary>
        /// Выражение, которым логика задаёт переменную DASH_*.
        /// </summary>
        public string? GetDashWriterExpression(string signal) =>
            FindDashWriter(signal) is { } source
                ? GetSourceExpression(source)
                : null;

        private void DetachInputConnection(LogicNode node)
        {
            var connection = Connections.FirstOrDefault(item =>
                item.TargetNodeId == node.Id &&
                item.TargetPortId == InputPortId);

            if (connection is null)
                return;

            Connections.Remove(connection);

            var source = FindNode(connection.SourceNodeId);
            if (source is not null &&
                IsInputSource(source) &&
                !Connections.Any(item => item.SourceNodeId == source.Id))
            {
                Nodes.Remove(source);
            }
        }

        /// <summary>
        /// Приостанавливает реакцию на изменения коллекции элементов
        /// на время загрузки проекта.
        /// </summary>
        public void BeginLoad() => _suspendReconcile = true;

        /// <summary>
        /// Возобновляет реакцию на изменения коллекции элементов.
        /// </summary>
        public void EndLoad() => _suspendReconcile = false;

        /// <summary>
        /// Синхронизирует ноды элементов с текущим списком элементов.
        /// </summary>
        public void Reconcile(IEnumerable<Element> elements)
        {
            if (_suspendReconcile)
                return;

            var list = elements.ToList();
            var actualIds = new HashSet<string>(list.Select(element => element.Id));

            foreach (var element in list)
            {
                if (!_elementsById.ContainsKey(element.Id))
                    element.PropertyChanged += OnElementPropertyChanged;

                _elementsById[element.Id] = element;

                var node = FindElementNode(element.Id);
                bool isNew = node is null;

                if (node is null)
                {
                    node = CreateElementNode(element);
                    Nodes.Add(node);
                }

                node.Title = element.Name;
                node.ElementId = element.Id;

                if (isNew)
                    InitializeDefaultsForElement(element, node);
            }

            var removed = Nodes
                .Where(node =>
                    node.Kind == LogicNodeKind.ElementSink &&
                    (node.ElementId is null || !actualIds.Contains(node.ElementId)))
                .ToList();

            foreach (var node in removed)
            {
                var sourceIds = Connections
                    .Where(connection => connection.TargetNodeId == node.Id)
                    .Select(connection => connection.SourceNodeId)
                    .Distinct()
                    .ToList();

                RemoveConnectionsForNode(node.Id);
                Nodes.Remove(node);

                foreach (var sourceId in sourceIds)
                {
                    var source = FindNode(sourceId);
                    if (source is not null &&
                        IsInputSource(source) &&
                        !Connections.Any(connection => connection.SourceNodeId == source.Id))
                    {
                        Nodes.Remove(source);
                    }
                }
            }

            foreach (var id in _elementsById.Keys.Where(id => !actualIds.Contains(id)).ToList())
            {
                if (_elementsById.TryGetValue(id, out var element))
                    element.PropertyChanged -= OnElementPropertyChanged;

                _elementsById.Remove(id);
            }

            SyncElementExpressions();
            Refreshed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Загружает граф из проекта.
        /// </summary>
        public void LoadFromDocument(LogicGraphDocument? document, IEnumerable<Element> elements)
        {
            _suppressChanged = true;

            try
            {
                foreach (var element in _elementsById.Values)
                    element.PropertyChanged -= OnElementPropertyChanged;

                _elementsById.Clear();
                Nodes.Clear();
                Connections.Clear();

                if (document?.Nodes is not null)
                {
                    foreach (var node in document.Nodes)
                    {
                        if (node.IsFixed)
                            continue;

                        MigrateLegacyGpsNode(node);
                        NormalizeNodeSettings(node);
                        Nodes.Add(node);
                    }
                }

                EnsureElementNodes(elements);

                if (document?.Connections is not null)
                {
                    foreach (var connection in document.Connections)
                        AddConnectionIfValid(connection);
                }

                var knownElements = document?.ElementIds is { Count: > 0 }
                    ? new HashSet<string>(document.ElementIds)
                    : null;

                foreach (var sink in Nodes
                             .Where(node => node.Kind == LogicNodeKind.ElementSink)
                             .ToList())
                {
                    if (sink.ElementId is null ||
                        !_elementsById.TryGetValue(sink.ElementId, out var element))
                    {
                        continue;
                    }

                    if (knownElements is null || !knownElements.Contains(element.Id))
                        InitializeDefaultsForElement(element, sink);
                }

                SyncElementExpressions();
            }
            finally
            {
                _suppressChanged = false;
            }

            Refreshed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Создаёт документ для сохранения в проект.
        /// </summary>
        public LogicGraphDocument ToDocument() => new()
        {
            Nodes = Nodes
                .Where(node => !node.IsFixed)
                .ToList(),
            Connections = Connections.ToList(),
            ElementIds = _elementsById.Keys.ToList()
        };

        /// <summary>
        /// Очищает граф.
        /// </summary>
        public void Clear()
        {
            _suppressChanged = true;

            try
            {
                foreach (var element in _elementsById.Values)
                    element.PropertyChanged -= OnElementPropertyChanged;

                _elementsById.Clear();
                Nodes.Clear();
                Connections.Clear();
            }
            finally
            {
                _suppressChanged = false;
            }

            Refreshed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Сообщает об изменении графа пользователем.
        /// </summary>
        public void NotifyChanged()
        {
            if (_suppressChanged)
                return;

            SyncElementExpressions();
            Changed?.Invoke(this, EventArgs.Empty);
            Refreshed?.Invoke(this, EventArgs.Empty);
        }

        private void EnsureElementNodes(IEnumerable<Element> elements)
        {
            foreach (var element in elements)
            {
                if (!_elementsById.ContainsKey(element.Id))
                    element.PropertyChanged += OnElementPropertyChanged;

                _elementsById[element.Id] = element;

                if (FindElementNode(element.Id) is not null)
                    continue;

                Nodes.Add(CreateElementNode(element));
            }
        }

        private static LogicNode CreateElementNode(Element element)
        {
            var node = new LogicNode
            {
                Id = ElementNodePrefix + element.Id,
                Kind = LogicNodeKind.ElementSink,
                Title = element.Name,
                ElementId = element.Id,
                IsFixed = true
            };

            node.Inputs.Add(new LogicPort
            {
                Id = EnablePortId,
                Name = "Enable",
                ValueType = LogicValueType.Logical
            });

            if (element is ISignalInput)
            {
                node.Inputs.Add(new LogicPort
                {
                    Id = InputPortId,
                    Name = "Input",
                    ValueType = LogicValueType.Numeric
                });
            }

            return node;
        }

        private LogicNode CreateInputNode(
            LogicNodeKind kind,
            double x,
            double y,
            int adcChannel)
        {
            if (CanChannelCatalog.IsCanKind(kind))
                return CreateCanChannelNode(kind, x, y);

            if (kind == LogicNodeKind.Axis)
                return CreateAxisNode(x, y);

            if (kind == LogicNodeKind.Convert)
                return CreateConvertNode(x, y);

            if (GateCatalog.IsGateKind(kind))
                return CreateGateNode(kind, x, y);

            if (LoggerCatalog.IsLoggerKind(kind))
            {
                return kind == LogicNodeKind.LoggerSetup
                    ? CreateLoggerSetupNode(x, y)
                    : CreateLoggerItemNode(x, y);
            }

            if (kind == LogicNodeKind.Dash)
                return CreateDashNode(x, y, DashSignalCatalog.DefaultSignal);

            if (kind == LogicNodeKind.AlarmSignal)
                return CreateAlarmNode(x, y, NativeSignalCatalog.DefaultAlarm);

            if (kind == LogicNodeKind.Wifi)
                return CreateWifiNode(x, y);

            if (kind == LogicNodeKind.Di)
                return CreateDiNode(x, y, 1);

            if (SystemSignalCatalog.GetName(kind) is { } systemName)
                return CreateReadOnlyValueNode(kind, systemName, x, y);

            if (kind == LogicNodeKind.Gps)
                return CreateGpsNode(x, y, GpsSignalCatalog.DefaultSignal);

            if (kind == LogicNodeKind.Adc)
            {
                var adc = new LogicNode
                {
                    Kind = LogicNodeKind.Adc,
                    Title = $"ADC.{adcChannel}",
                    X = x,
                    Y = y,
                    IsFixed = false,
                    Outputs =
                    {
                        new LogicPort
                        {
                            Id = ValuePortId,
                            Name = "",
                            ValueType = LogicValueType.Numeric
                        }
                    }
                };

                adc.Fields.Add(new LogicField
                {
                    Key = AdcChannelFieldKey,
                    Label = "Канал",
                    FieldType = LogicFieldType.Enum,
                    Value = adcChannel.ToString(),
                    Options = Enumerable.Range(1, 8)
                        .Select(value => value.ToString())
                        .ToList()
                });

                return adc;
            }

            return new LogicNode
            {
                Kind = kind,
                Title = kind switch
                {
                    LogicNodeKind.ConstantTrue => "HI",
                    LogicNodeKind.ConstantFalse => "LO",
                    LogicNodeKind.IgnitionSt => "IGNITION_ST",
                    _ => kind.ToString()
                },
                X = x,
                Y = y,
                IsFixed = false,
                Outputs =
                {
                    new LogicPort
                    {
                        Id = ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Logical
                    }
                }
            };
        }

        /// <summary>
        /// Создаёт ноду системной переменной DASH_*.
        /// У неё есть вход для назначения значения и выход для чтения.
        /// </summary>
        private static LogicNode CreateDashNode(double x, double y, string signal)
        {
            string normalized = DashSignalCatalog.Normalize(signal);

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Dash,
                Title = normalized,
                X = x,
                Y = y,
                IsFixed = false,
                Inputs =
                {
                    new LogicPort
                    {
                        Id = InputPortId,
                        Name = "Задать",
                        ValueType = LogicValueType.Numeric
                    }
                },
                Outputs =
                {
                    new LogicPort
                    {
                        Id = ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Numeric
                    }
                }
            };

            node.Fields.Add(new LogicField
            {
                Key = DashSignalFieldKey,
                Label = "Сигнал",
                FieldType = LogicFieldType.Enum,
                Value = normalized,
                Options = DashSignalCatalog.Names.ToList()
            });

            return node;
        }

        /// <summary>
        /// Создаёт ноду цифрового входа DI.1–DI.5.
        /// Это только вход: у ноды есть выход, но нет порта назначения.
        /// </summary>
        private static LogicNode CreateDiNode(double x, double y, int channel)
        {
            int normalized = channel >= 1 && channel <= DiChannelCount
                ? channel
                : 1;

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Di,
                Title = $"DI.{normalized}",
                X = x,
                Y = y,
                IsFixed = false,
                Outputs =
                {
                    new LogicPort
                    {
                        Id = ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Logical
                    }
                }
            };

            node.Fields.Add(new LogicField
            {
                Key = DiChannelFieldKey,
                Label = "Канал",
                FieldType = LogicFieldType.Enum,
                Value = normalized.ToString(),
                Options = Enumerable.Range(1, DiChannelCount)
                    .Select(value => value.ToString())
                    .ToList()
            });

            return node;
        }

        /// <summary>
        /// Создаёт ноду приёма CAN1_CHANNEL / CAN2_CHANNEL.
        /// Нода читает значение из кадра и имеет только числовой выход.
        /// </summary>
        private LogicNode CreateCanChannelNode(
            LogicNodeKind kind,
            double x,
            double y)
        {
            int channel = NextFreeCanChannel(kind);

            var node = new LogicNode
            {
                Kind = kind,
                Title = CanChannelCatalog.FormatNodeName(kind, channel),
                X = x,
                Y = y,
                IsFixed = false,
                Outputs =
                {
                    new LogicPort
                    {
                        Id = ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Numeric
                    }
                }
            };

            EnsureCanFields(node, channel);
            return node;
        }

        /// <summary>
        /// Приводит набор полей CAN-канала к справочнику и порядку инспектора.
        /// </summary>
        private static void EnsureCanFields(LogicNode node, int channel)
        {
            var fields = new List<LogicField>
            {
                CreateCanField(CanChannelCatalog.ChannelField)
            };

            fields[0].Value = channel.ToString(CultureInfo.InvariantCulture);

            foreach (var definition in CanChannelCatalog.BaseFields)
                fields.Add(EnsureCanField(node, definition));

            fields.Add(EnsureCanField(node, CanChannelCatalog.AdvancedField));

            foreach (var definition in CanChannelCatalog.AdvancedFields)
                fields.Add(EnsureCanField(node, definition));

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        private static LogicField CreateCanField(CanFieldDefinition definition) => new()
        {
            Key = definition.Key,
            Label = definition.Label,
            FieldType = definition.FieldType,
            Value = definition.DefaultValue,
            Options = definition.Options.ToList()
        };

        private static LogicField EnsureCanField(
            LogicNode node,
            CanFieldDefinition definition)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == definition.Key) ?? new LogicField
            {
                Key = definition.Key
            };

            field.Label = definition.Label;
            field.FieldType = definition.FieldType;
            field.Options = definition.Options.ToList();

            if (!CanChannelCatalog.TryNormalizeValue(
                    definition,
                    field.Value,
                    out string normalized,
                    out _))
            {
                normalized = definition.DefaultValue;
            }

            field.Value = normalized;
            return field;
        }

        /// <summary>
        /// Создаёт ноду таблицы AXIS. У ноды нет портов:
        /// на неё ссылаются по номеру из CONVERT.
        /// </summary>
        private LogicNode CreateAxisNode(double x, double y)
        {
            int number = NextFreeAxisNumber();

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Axis,
                Title = AxisCatalog.FormatNodeName(number),
                X = x,
                Y = y,
                IsFixed = false,
                Outputs =
                {
                    new LogicPort
                    {
                        Id = ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Axis
                    }
                }
            };

            EnsureAxisFields(node, number);
            return node;
        }

        /// <summary>
        /// Приводит выходной порт AXIS к уникальному типу «ось».
        /// </summary>
        private static void EnsureAxisOutput(LogicNode node)
        {
            var port = node.Outputs.FirstOrDefault();

            if (port is null)
            {
                node.Outputs.Add(new LogicPort
                {
                    Id = ValuePortId,
                    Name = "",
                    ValueType = LogicValueType.Axis
                });
                return;
            }

            port.Id = ValuePortId;
            port.Name = "";
            port.ValueType = LogicValueType.Axis;
        }

        /// <summary>
        /// Создаёт или приводит к справочнику поля AXIS.
        /// </summary>
        private static void EnsureAxisFields(LogicNode node, int number)
        {
            var numberField = node.Fields.FirstOrDefault(field =>
                field.Key == AxisCatalog.NumberKey);

            if (numberField is null)
            {
                numberField = new LogicField
                {
                    Key = AxisCatalog.NumberKey,
                    Label = "Ось",
                    FieldType = LogicFieldType.Number
                };
                node.Fields.Add(numberField);
            }

            numberField.Label = "Ось";
            numberField.FieldType = LogicFieldType.Number;
            numberField.Value = number.ToString(CultureInfo.InvariantCulture);

            var valuesField = node.Fields.FirstOrDefault(field =>
                field.Key == AxisCatalog.ValuesKey);

            if (valuesField is null)
            {
                valuesField = new LogicField
                {
                    Key = AxisCatalog.ValuesKey,
                    Label = "Значения",
                    FieldType = LogicFieldType.Table
                };
                node.Fields.Add(valuesField);
            }

            valuesField.Label = "Значения";
            valuesField.FieldType = LogicFieldType.Table;

            if (!AxisCatalog.TryParseValues(
                    valuesField.Value,
                    out List<double> values,
                    out _))
            {
                valuesField.Value = AxisCatalog.DefaultValues;
            }
            else
            {
                valuesField.Value = AxisCatalog.FormatValues(values);
            }

            // Порядок полей в инспекторе: номер, затем таблица.
            node.Fields.Remove(numberField);
            node.Fields.Remove(valuesField);
            node.Fields.Insert(0, valuesField);
            node.Fields.Insert(0, numberField);
        }

        /// <summary>
        /// Создаёт ноду CONVERT: числовой INPUT, две оси и числовой выход.
        /// </summary>
        private LogicNode CreateConvertNode(double x, double y)
        {
            int number = NextFreeConvertNumber();

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Convert,
                Title = ConvertCatalog.FormatNodeName(number),
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureConvertFields(node, number);
            EnsureConvertPorts(node);
            return node;
        }

        /// <summary>
        /// Создаёт или приводит к справочнику поля CONVERT.
        /// </summary>
        private static void EnsureConvertFields(LogicNode node, int number)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == ConvertCatalog.NumberKey);

            if (field is null)
            {
                field = new LogicField
                {
                    Key = ConvertCatalog.NumberKey,
                    Label = "Номер",
                    FieldType = LogicFieldType.Number
                };
                node.Fields.Add(field);
            }

            field.Label = "Номер";
            field.FieldType = LogicFieldType.Number;
            field.Value = number.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Приводит порты CONVERT к виду INPUT / AXIS_X / AXIS_Y и числовому выходу.
        /// </summary>
        private static void EnsureConvertPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = InputPortId,
                Name = "INPUT",
                ValueType = LogicValueType.Numeric
            });
            node.Inputs.Add(new LogicPort
            {
                Id = AxisXPortId,
                Name = "AXIS_X",
                ValueType = LogicValueType.Axis
            });
            node.Inputs.Add(new LogicPort
            {
                Id = AxisYPortId,
                Name = "AXIS_Y",
                ValueType = LogicValueType.Axis
            });

            EnsureReadOnlyNumericOutput(node);
        }

        /// <summary>
        /// Создаёт ноду настройки Wi-Fi.
        /// </summary>
        private static LogicNode CreateWifiNode(double x, double y)
        {
            var node = new LogicNode
            {
                Kind = LogicNodeKind.Wifi,
                Title = WifiCatalog.Title,
                X = x,
                Y = y,
                IsFixed = false
            };

            WifiCatalog.EnsureFields(node);
            return node;
        }

        /// <summary>
        /// Создаёт ноду включения логгера.
        /// </summary>
        private static LogicNode CreateLoggerSetupNode(double x, double y)
        {
            var node = new LogicNode
            {
                Kind = LogicNodeKind.LoggerSetup,
                Title = LoggerCatalog.SetupTitle,
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureLoggerSetupPorts(node);
            return node;
        }

        /// <summary>
        /// Создаёт ноду записываемого параметра логгера.
        /// </summary>
        private static LogicNode CreateLoggerItemNode(double x, double y)
        {
            var node = new LogicNode
            {
                Kind = LogicNodeKind.LoggerItem,
                Title = LoggerCatalog.ItemTitle,
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureLoggerItemFields(node);
            EnsureLoggerItemPorts(node);
            UpdateLoggerItemTitle(node);
            return node;
        }

        private static void EnsureLoggerSetupPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = EnablePortId,
                Name = "ENABLE",
                ValueType = LogicValueType.Logical
            });

            node.Outputs.Clear();
        }

        private static void EnsureLoggerItemPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = InputPortId,
                Name = "INPUT",
                ValueType = LogicValueType.Numeric
            });

            node.Outputs.Clear();
        }

        /// <summary>
        /// Приводит поля параметра логгера к справочнику.
        /// </summary>
        private static void EnsureLoggerItemFields(LogicNode node)
        {
            var fields = new List<LogicField>();

            var name = GetOrCreateLoggerField(
                node,
                LoggerCatalog.NameKey,
                "Имя",
                LogicFieldType.Text);
            if (string.IsNullOrWhiteSpace(name.Value))
                name.Value = LoggerCatalog.DefaultName;
            fields.Add(name);

            var unit = GetOrCreateLoggerField(
                node,
                LoggerCatalog.UnitKey,
                "Единица",
                LogicFieldType.Text);
            fields.Add(unit);

            var rate = GetOrCreateLoggerField(
                node,
                LoggerCatalog.RateKey,
                "Частота, Гц",
                LogicFieldType.Enum);
            rate.Options = LoggerCatalog.Rates
                .Select(value => value.ToString(CultureInfo.InvariantCulture))
                .ToList();
            rate.Value = LoggerCatalog.TryParseRate(rate.Value, out int parsedRate)
                ? parsedRate.ToString(CultureInfo.InvariantCulture)
                : LoggerCatalog.DefaultRate.ToString(CultureInfo.InvariantCulture);
            fields.Add(rate);

            var dataType = GetOrCreateLoggerField(
                node,
                LoggerCatalog.DataTypeKey,
                "Тип данных",
                LogicFieldType.Enum);
            dataType.Options = LoggerCatalog.DataTypes.ToList();
            dataType.Value = LoggerCatalog.NormalizeDataType(dataType.Value);
            fields.Add(dataType);

            var decimals = GetOrCreateLoggerField(
                node,
                LoggerCatalog.DecimalKey,
                "Знаков после запятой",
                LogicFieldType.Number);
            decimals.Value = LoggerCatalog.TryParseDecimal(
                decimals.Value,
                out int parsedDecimals)
                ? parsedDecimals.ToString(CultureInfo.InvariantCulture)
                : LoggerCatalog.DefaultDecimal.ToString(CultureInfo.InvariantCulture);
            fields.Add(decimals);

            var min = GetOrCreateLoggerField(
                node,
                LoggerCatalog.MinKey,
                "MIN",
                LogicFieldType.Number);
            min.Value = LoggerCatalog.TryParseValue(min.Value, out double parsedMin)
                ? LoggerCatalog.FormatNumber(parsedMin)
                : LoggerCatalog.FormatNumber(LoggerCatalog.DefaultMin);
            fields.Add(min);

            var max = GetOrCreateLoggerField(
                node,
                LoggerCatalog.MaxKey,
                "MAX",
                LogicFieldType.Number);
            max.Value = LoggerCatalog.TryParseValue(max.Value, out double parsedMax)
                ? LoggerCatalog.FormatNumber(parsedMax)
                : LoggerCatalog.FormatNumber(LoggerCatalog.DefaultMax);
            fields.Add(max);

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        private static LogicField GetOrCreateLoggerField(
            LogicNode node,
            string key,
            string label,
            LogicFieldType fieldType)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == key) ?? new LogicField
            {
                Key = key
            };

            field.Label = label;
            field.FieldType = fieldType;
            return field;
        }

        /// <summary>
        /// Создаёт логическую ноду COMPARE / AND / OR / NOT.
        /// </summary>
        private LogicNode CreateGateNode(
            LogicNodeKind kind,
            double x,
            double y)
        {
            int number = NextFreeGateNumber(kind);

            var node = new LogicNode
            {
                Kind = kind,
                Title = GateCatalog.FormatNodeName(kind, number),
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureGateFields(node, number);
            EnsureGatePorts(node);
            return node;
        }

        /// <summary>
        /// Создаёт или нормализует поля логической ноды.
        /// </summary>
        private static void EnsureGateFields(LogicNode node, int number)
        {
            var fields = new List<LogicField>();

            var numberField = GetOrCreateGateField(
                node,
                GateCatalog.NumberKey,
                "Номер",
                LogicFieldType.Number);
            numberField.Value = number.ToString(CultureInfo.InvariantCulture);
            fields.Add(numberField);

            if (node.Kind == LogicNodeKind.Compare)
            {
                var operatorField = GetOrCreateGateField(
                    node,
                    GateCatalog.OperatorKey,
                    "Оператор",
                    LogicFieldType.Enum);
                operatorField.Options = GateCatalog.Operators.ToList();
                operatorField.Value = GateCatalog.TryNormalizeOperator(
                    operatorField.Value,
                    out string normalizedOperator)
                    ? normalizedOperator
                    : GateCatalog.DefaultOperator;
                fields.Add(operatorField);

                fields.Add(EnsureGateNumberField(
                    node,
                    GateCatalog.LeftValueKey,
                    "Левое значение",
                    GateCatalog.DefaultLeftValue));

                fields.Add(EnsureGateNumberField(
                    node,
                    GateCatalog.RightValueKey,
                    "Правое значение",
                    GateCatalog.DefaultRightValue));

                var decimalsField = GetOrCreateGateField(
                    node,
                    GateCatalog.DecimalsKey,
                    "Знаков после запятой",
                    LogicFieldType.Number);
                decimalsField.Value = GateCatalog.TryParseDecimals(
                    decimalsField.Value,
                    out int decimals)
                    ? decimals.ToString(CultureInfo.InvariantCulture)
                    : GateCatalog.DefaultDecimals.ToString(CultureInfo.InvariantCulture);
                fields.Add(decimalsField);
            }
            else if (GateCatalog.UsesInputCount(node.Kind))
            {
                var inputsField = GetOrCreateGateField(
                    node,
                    GateCatalog.InputCountKey,
                    "Входов",
                    LogicFieldType.Number);
                inputsField.Value = GateCatalog.TryParseInputCount(
                    inputsField.Value,
                    out int count)
                    ? count.ToString(CultureInfo.InvariantCulture)
                    : GateCatalog.DefaultInputCount.ToString(CultureInfo.InvariantCulture);
                fields.Add(inputsField);
            }
            else if (node.Kind == LogicNodeKind.CheckBit)
            {
                var bitField = GetOrCreateGateField(
                    node,
                    GateCatalog.BitKey,
                    "Номер бита",
                    LogicFieldType.Number);
                bitField.Value = GateCatalog.TryParseBit(
                    bitField.Value,
                    out int bit)
                    ? bit.ToString(CultureInfo.InvariantCulture)
                    : GateCatalog.DefaultBit.ToString(CultureInfo.InvariantCulture);
                fields.Add(bitField);
            }

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        private static LogicField GetOrCreateGateField(
            LogicNode node,
            string key,
            string label,
            LogicFieldType fieldType)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == key) ?? new LogicField
            {
                Key = key
            };

            field.Label = label;
            field.FieldType = fieldType;
            return field;
        }

        private static LogicField EnsureGateNumberField(
            LogicNode node,
            string key,
            string label,
            string fallback)
        {
            var field = GetOrCreateGateField(
                node,
                key,
                label,
                LogicFieldType.Number);

            if (!GateCatalog.TryParseValue(field.Value, out double number))
                number = GateCatalog.TryParseValue(fallback, out double fallbackValue)
                    ? fallbackValue
                    : 0;

            field.Value = GateCatalog.FormatNumber(number);
            return field;
        }

        /// <summary>
        /// Приводит порты логической ноды к её типу.
        /// </summary>
        private void EnsureGatePorts(LogicNode node)
        {
            switch (node.Kind)
            {
                case LogicNodeKind.Compare:
                    EnsureComparePorts(node);
                    break;
                case LogicNodeKind.And:
                case LogicNodeKind.Or:
                    EnsureAndOrPorts(node, GetGateInputCount(node));
                    break;
                case LogicNodeKind.Not:
                    EnsureNotPorts(node);
                    break;
                case LogicNodeKind.CheckBit:
                    EnsureCheckBitPorts(node);
                    break;
            }
        }

        private static void EnsureComparePorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = LeftPortId,
                Name = "LEFT",
                ValueType = LogicValueType.Numeric
            });
            node.Inputs.Add(new LogicPort
            {
                Id = RightPortId,
                Name = "RIGHT",
                ValueType = LogicValueType.Numeric
            });

            EnsureLogicalOutput(node);
        }

        private static void EnsureNotPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = InputPortId,
                Name = "INPUT",
                ValueType = LogicValueType.Logical
            });

            EnsureLogicalOutput(node);
        }

        private static void EnsureCheckBitPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = InputPortId,
                Name = "INPUT",
                ValueType = LogicValueType.Numeric
            });

            EnsureLogicalOutput(node);
        }

        private void EnsureAndOrPorts(LogicNode node, int count)
        {
            count = Math.Clamp(
                count,
                GateCatalog.MinInputs,
                GateCatalog.MaxInputs);

            var allowed = Enumerable.Range(1, count)
                .Select(GetGateInputPortId)
                .ToHashSet();

            var groupIds = GetSharedGroupIds(node);

            var invalid = Connections
                .Where(connection =>
                    groupIds.Contains(connection.TargetNodeId) &&
                    !allowed.Contains(connection.TargetPortId))
                .ToList();

            foreach (var connection in invalid)
                Connections.Remove(connection);

            node.Inputs.Clear();

            for (int index = 1; index <= count; index++)
            {
                node.Inputs.Add(new LogicPort
                {
                    Id = GetGateInputPortId(index),
                    Name = $"IN{index}",
                    ValueType = LogicValueType.Logical
                });
            }

            EnsureLogicalOutput(node);
        }

        private static void EnsureLogicalOutput(LogicNode node)
        {
            var port = node.Outputs.FirstOrDefault();

            if (port is null)
            {
                node.Outputs.Add(new LogicPort
                {
                    Id = ValuePortId,
                    Name = "",
                    ValueType = LogicValueType.Logical
                });
                return;
            }

            port.Id = ValuePortId;
            port.Name = "";
            port.ValueType = LogicValueType.Logical;
        }

        /// <summary>
        /// Восстанавливает имя, поля и порты логической ноды.
        /// </summary>
        private void NormalizeGateNode(LogicNode node)
        {
            int number = GetGateNumber(node);
            node.Title = GateCatalog.FormatNodeName(node.Kind, number);
            EnsureGateFields(node, number);
            EnsureGatePorts(node);
        }

        /// <summary>
        /// Создаёт ноду сигнала только для чтения (DATA/TIME).
        /// У ноды есть только числовой выход и нет порта назначения.
        /// </summary>
        private static LogicNode CreateReadOnlyValueNode(
            LogicNodeKind kind,
            string name,
            double x,
            double y) => new()
        {
            Kind = kind,
            Title = name,
            X = x,
            Y = y,
            IsFixed = false,
            Outputs =
            {
                new LogicPort
                {
                    Id = ValuePortId,
                    Name = "",
                    ValueType = LogicValueType.Numeric
                }
            }
        };

        /// <summary>
        /// Создаёт ноду нативного сигнала панели (ALARM_*, LAPTIME_*).
        /// </summary>
        private static LogicNode CreateNativeSignalNode(
            LogicNodeKind kind,
            string name,
            LogicValueType valueType,
            double x,
            double y) => new()
        {
            Kind = kind,
            Title = name,
            X = x,
            Y = y,
            IsFixed = false,
            Outputs =
            {
                new LogicPort
                {
                    Id = ValuePortId,
                    Name = "",
                    ValueType = valueType
                }
            }
        };

        /// <summary>
        /// Создаёт ноду сигнала аварии с выбором имени из списка.
        /// Неизвестное имя, пришедшее из импорта, сохраняется и
        /// добавляется в варианты выбора.
        /// </summary>
        private static LogicNode CreateAlarmNode(
            double x,
            double y,
            string signal)
        {
            string normalized = NativeSignalCatalog.NormalizeAlarm(signal);

            var node = CreateNativeSignalNode(
                LogicNodeKind.AlarmSignal,
                normalized,
                LogicValueType.Logical,
                x,
                y);

            node.Fields.Add(new LogicField
            {
                Key = AlarmSignalFieldKey,
                Label = "Сигнал",
                FieldType = LogicFieldType.Enum,
                Value = normalized,
                Options = NativeSignalCatalog.GetAlarmOptions(normalized)
            });

            return node;
        }

        /// <summary>
        /// Создаёт ноду GPS с выбором сигнала из списка.
        /// Значение приходит от GPS-приёмника, поэтому у ноды есть только
        /// числовой выход и нет порта назначения.
        /// </summary>
        private static LogicNode CreateGpsNode(double x, double y, string signal)
        {
            string normalized = GpsSignalCatalog.Normalize(signal);

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Gps,
                Title = normalized,
                X = x,
                Y = y,
                IsFixed = false,
                Outputs =
                {
                    new LogicPort
                    {
                        Id = ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Numeric
                    }
                }
            };

            node.Fields.Add(new LogicField
            {
                Key = GpsSignalFieldKey,
                Label = "Сигнал",
                FieldType = LogicFieldType.Enum,
                Value = normalized,
                Options = GpsSignalCatalog.Names.ToList()
            });

            return node;
        }

        /// <summary>
        /// Переносит старые отдельные GPS-ноды в общую ноду GPS.
        /// </summary>
        private static void MigrateLegacyGpsNode(LogicNode node)
        {
            string? legacySignal = (int)node.Kind switch
            {
                10 => "GPS_SatCount",
                11 => "GPS_Lon",
                12 => "GPS_Lat",
                13 => "GPS_Heading",
                14 => "GPS_Time",
                15 => "GPS_Date",
                _ => null
            };

            if (legacySignal is null)
                return;

            node.Kind = LogicNodeKind.Gps;
            node.Title = legacySignal;
        }

        /// <summary>
        /// Восстанавливает подписи и поля входных нод после загрузки.
        /// Заодно исправляет старые проекты, где BoolValue перезаписывал
        /// значение enum-поля при десериализации.
        /// </summary>
        private void NormalizeNodeSettings(LogicNode node)
        {
            switch (node.Kind)
            {
                case LogicNodeKind.Adc:
                {
                    int channel = GetAdcChannel(node);
                    node.Title = $"ADC.{channel}";
                    EnsureEnumField(
                        node,
                        AdcChannelFieldKey,
                        "Канал",
                        channel.ToString(),
                        Enumerable.Range(1, 8)
                            .Select(value => value.ToString())
                            .ToList());
                    break;
                }

                case LogicNodeKind.Di:
                {
                    int channel = GetDiChannel(node);
                    node.Title = $"DI.{channel}";
                    EnsureEnumField(
                        node,
                        DiChannelFieldKey,
                        "Канал",
                        channel.ToString(),
                        Enumerable.Range(1, DiChannelCount)
                            .Select(value => value.ToString())
                            .ToList());
                    break;
                }

                case LogicNodeKind.Dash:
                {
                    string signal = GetDashSignal(node);
                    node.Title = signal;
                    EnsureEnumField(
                        node,
                        DashSignalFieldKey,
                        "Сигнал",
                        signal,
                        DashSignalCatalog.Names.ToList());
                    break;
                }

                case LogicNodeKind.IgnitionSt:
                {
                    node.Title = "IGNITION_ST";
                    node.Inputs.Clear();
                    EnsureLogicalOutput(node);
                    break;
                }

                case LogicNodeKind.AlarmSignal:
                {
                    string signal = GetAlarmSignal(node);
                    EnsureEnumField(
                        node,
                        AlarmSignalFieldKey,
                        "Сигнал",
                        signal,
                        NativeSignalCatalog.GetAlarmOptions(signal));
                    node.Title = signal;
                    node.Inputs.Clear();
                    EnsureLogicalOutput(node);
                    break;
                }

                case LogicNodeKind.Laptime:
                {
                    node.Title = NativeSignalCatalog.Normalize(node.Title);
                    node.Inputs.Clear();
                    EnsureReadOnlyNumericOutput(node);
                    break;
                }

                case LogicNodeKind.Data:
                case LogicNodeKind.TimeHHMM:
                case LogicNodeKind.TimeHHMMSS:
                {
                    NormalizeReadOnlyValueNode(
                        node,
                        SystemSignalCatalog.GetName(node.Kind)!);
                    break;
                }

                case LogicNodeKind.Gps:
                {
                    string signal = GetGpsSignal(node);
                    node.Title = signal;
                    node.Inputs.Clear();
                    EnsureReadOnlyNumericOutput(node);
                    EnsureEnumField(
                        node,
                        GpsSignalFieldKey,
                        "Сигнал",
                        signal,
                        GpsSignalCatalog.Names.ToList());
                    break;
                }

                case LogicNodeKind.Can1Channel:
                case LogicNodeKind.Can2Channel:
                {
                    NormalizeCanChannelNode(node);
                    break;
                }

                case LogicNodeKind.Axis:
                {
                    int number = GetAxisNumber(node);
                    node.Title = AxisCatalog.FormatNodeName(number);
                    node.Inputs.Clear();
                    EnsureAxisOutput(node);
                    EnsureAxisFields(node, number);
                    break;
                }

                case LogicNodeKind.Convert:
                {
                    int number = GetConvertNumber(node);
                    node.Title = ConvertCatalog.FormatNodeName(number);
                    EnsureConvertFields(node, number);
                    EnsureConvertPorts(node);
                    break;
                }

                case LogicNodeKind.Compare:
                case LogicNodeKind.And:
                case LogicNodeKind.Or:
                case LogicNodeKind.Not:
                case LogicNodeKind.CheckBit:
                {
                    NormalizeGateNode(node);
                    break;
                }

                case LogicNodeKind.LoggerSetup:
                {
                    node.Title = LoggerCatalog.SetupTitle;
                    EnsureLoggerSetupPorts(node);
                    break;
                }

                case LogicNodeKind.LoggerItem:
                {
                    EnsureLoggerItemFields(node);
                    EnsureLoggerItemPorts(node);
                    UpdateLoggerItemTitle(node);
                    break;
                }

                case LogicNodeKind.Wifi:
                {
                    WifiCatalog.EnsureFields(node);
                    break;
                }
            }
        }

        /// <summary>
        /// Восстанавливает имя, порты и поля ноды приёма CAN.
        /// </summary>
        private static void NormalizeCanChannelNode(LogicNode node)
        {
            int channel = GetCanChannel(node);
            node.Title = CanChannelCatalog.FormatNodeName(node.Kind, channel);
            node.Inputs.Clear();
            EnsureReadOnlyNumericOutput(node);
            EnsureCanFields(node, channel);
        }

        /// <summary>
        /// Приводит ноду сигнала только для чтения к числовому выходу
        /// без входных портов.
        /// </summary>
        private static void NormalizeReadOnlyValueNode(
            LogicNode node,
            string name)
        {
            node.Title = name;
            node.Inputs.Clear();
            EnsureReadOnlyNumericOutput(node);
        }

        private static void EnsureReadOnlyNumericOutput(LogicNode node)
        {
            if (node.Outputs.Count == 0)
            {
                node.Outputs.Add(new LogicPort
                {
                    Id = ValuePortId,
                    Name = "",
                    ValueType = LogicValueType.Numeric
                });
            }
            else
            {
                node.Outputs[0].ValueType = LogicValueType.Numeric;
            }
        }

        private static void EnsureEnumField(
            LogicNode node,
            string key,
            string label,
            string value,
            List<string> options)
        {
            var field = node.Fields.FirstOrDefault(item => item.Key == key);

            if (field is null)
            {
                field = new LogicField
                {
                    Key = key,
                    Label = label,
                    FieldType = LogicFieldType.Enum,
                    Options = options
                };
                node.Fields.Add(field);
            }

            field.Value = value;

            if (field.Options.Count == 0)
                field.Options = options;
        }

        private void InitializeDefaultsForElement(Element element, LogicNode sink)
        {
            if (!HasConnection(sink.Id, EnablePortId))
            {
                string expression = (element.EnableExpression ?? "").Trim();
                if (expression.Length == 0)
                    expression = "HI";

                ConnectSourceNode(
                    sink,
                    GetOrCreateSourceForSink(expression),
                    EnablePortId);
            }

            if (element is ISignalInput signalInput &&
                !HasConnection(sink.Id, InputPortId))
            {
                string expression = (signalInput.Input ?? "").Trim();
                if (expression.Length == 0)
                {
                    expression = "ADC.1";
                    signalInput.Input = expression;
                }

                ConnectSourceNode(
                    sink,
                    GetOrCreateSourceForSink(expression),
                    InputPortId);
            }
        }

        /// <summary>
        /// Возвращает источник для одного входа элемента. Если все
        /// экземпляры этого сигнала уже заняты, создаётся копия: у каждого
        /// входа должна быть своя нода-источник.
        /// </summary>
        private LogicNode? GetOrCreateSourceForSink(string expression)
        {
            var unused = Nodes.FirstOrDefault(node =>
                !node.IsFixed &&
                node.Kind != LogicNodeKind.ElementSink &&
                node.Outputs.Count > 0 &&
                string.Equals(
                    GetSourceExpression(node),
                    expression,
                    StringComparison.OrdinalIgnoreCase) &&
                !Connections.Any(connection =>
                    connection.SourceNodeId == node.Id));

            if (unused is not null)
                return unused;

            var existing = FindSourceNodeByExpression(expression);
            if (existing is not null)
                return DuplicateNode(existing);

            return EnsureSourceNodeForExpression(expression);
        }

        /// <summary>
        /// Подключает готовую ноду-источник к входному порту элемента.
        /// Несовместимые типы молча пропускаются: битый импорт не должен
        /// создавать заведомо неверную связь.
        /// </summary>
        private void ConnectSourceNode(
            LogicNode sink,
            LogicNode? source,
            string targetPortId)
        {
            if (source is null)
                return;

            var sourcePort = source.Outputs.FirstOrDefault();
            var targetPort = sink.Inputs.FirstOrDefault(port =>
                port.Id == targetPortId);

            if (sourcePort is null ||
                targetPort is null ||
                !CanConnect(sourcePort.ValueType, targetPort.ValueType))
            {
                return;
            }

            Connections.Add(new LogicConnection
            {
                SourceNodeId = source.Id,
                SourcePortId = sourcePort.Id,
                TargetNodeId = sink.Id,
                TargetPortId = targetPortId
            });
        }

        private bool HasConnection(string nodeId, string portId)
        {
            var node = FindNode(nodeId);
            if (node is null)
                return false;

            if (node.Kind == LogicNodeKind.Dash)
            {
                return Connections.Any(connection =>
                    connection.TargetNodeId == nodeId &&
                    connection.TargetPortId == portId);
            }

            var groupIds = GetSharedGroupIds(node);

            return Connections.Any(connection =>
                groupIds.Contains(connection.TargetNodeId) &&
                connection.TargetPortId == portId);
        }

        private void AddConnectionIfValid(LogicConnection connection)
        {
            var source = FindNode(connection.SourceNodeId);
            var target = FindNode(connection.TargetNodeId);
            if (source is null || target is null)
                return;

            var sourcePort = source.Outputs.FirstOrDefault(port =>
                port.Id == connection.SourcePortId);

            var targetPort = target.Inputs.FirstOrDefault(port =>
                port.Id == connection.TargetPortId);

            if (sourcePort is null || targetPort is null)
                return;

            if (!CanConnect(sourcePort.ValueType, targetPort.ValueType))
                return;

            if (target.Kind == LogicNodeKind.Dash)
            {
                if (source.Kind == LogicNodeKind.Dash &&
                    GetDashSignal(source) == GetDashSignal(target))
                {
                    return;
                }
            }

            if (WouldCreateCycle(source, target))
                return;

            if (target.Kind == LogicNodeKind.Dash)
            {
                string signal = GetDashSignal(target);

                bool duplicateWriter = Connections.Any(existing =>
                {
                    if (existing.TargetPortId != InputPortId)
                        return false;

                    var otherTarget = FindNode(existing.TargetNodeId);
                    return otherTarget is { Kind: LogicNodeKind.Dash } &&
                           GetDashSignal(otherTarget) == signal;
                });

                if (duplicateWriter)
                    return;
            }

            bool duplicateTarget = Connections.Any(existing =>
                existing.TargetNodeId == connection.TargetNodeId &&
                existing.TargetPortId == connection.TargetPortId);

            bool duplicateSource = !CanShareOutput(source) && Connections.Any(existing =>
                existing.SourceNodeId == connection.SourceNodeId &&
                existing.SourcePortId == connection.SourcePortId);

            if (!duplicateTarget && !duplicateSource)
                Connections.Add(connection);
        }

        private void RemoveConnectionsForNode(string nodeId)
        {
            var affected = Connections
                .Where(connection =>
                    connection.SourceNodeId == nodeId ||
                    connection.TargetNodeId == nodeId)
                .ToList();

            foreach (var connection in affected)
                Connections.Remove(connection);
        }

        private void SyncElementExpressions()
        {
            foreach (var sink in Nodes
                         .Where(node => node.Kind == LogicNodeKind.ElementSink))
            {
                if (sink.ElementId is null ||
                    !_elementsById.TryGetValue(sink.ElementId, out var element))
                {
                    continue;
                }

                foreach (var connection in Connections.Where(connection =>
                             connection.TargetNodeId == sink.Id))
                {
                    var source = FindNode(connection.SourceNodeId);
                    if (source is null)
                        continue;

                    string expression = GetSourceExpression(source);

                    if (connection.TargetPortId == EnablePortId)
                    {
                        element.EnableExpression = expression;
                    }
                    else if (connection.TargetPortId == InputPortId &&
                             element is ISignalInput signalInput)
                    {
                        signalInput.Input = expression;
                    }
                }
            }
        }

        /// <summary>
        /// Имя ноды для человека: пользовательское или автоматическое.
        /// </summary>
        public static string GetDisplayName(LogicNode node)
        {
            string custom = (node.DisplayName ?? "").Trim();
            return custom.Length > 0 ? custom : GetDefaultDisplayName(node);
        }

        /// <summary>
        /// Задаёт имя ноды. Пустое значение возвращает автоматическое имя.
        /// </summary>
        public void SetDisplayName(LogicNode node, string? name)
        {
            string value = (name ?? "").Trim();

            if (string.Equals(
                    (node.DisplayName ?? "").Trim(),
                    value,
                    StringComparison.Ordinal))
            {
                return;
            }

            node.DisplayName = value;
            NotifyChanged();
        }

        /// <summary>
        /// Автоматическое имя ноды по её типу и настройкам.
        /// </summary>
        public static string GetDefaultDisplayName(LogicNode node)
        {
            if (node.Kind == LogicNodeKind.ElementSink)
                return string.IsNullOrWhiteSpace(node.Title) ? "Элемент" : node.Title;

            string? name = node.Kind switch
            {
                LogicNodeKind.ConstantTrue => "Всегда включено",
                LogicNodeKind.ConstantFalse => "Всегда выключено",
                LogicNodeKind.IgnitionSt => "Зажигание",
                LogicNodeKind.Adc => $"Аналоговый вход {GetAdcChannel(node)}",
                LogicNodeKind.Di => $"Цифровой вход {GetDiChannel(node)}",
                LogicNodeKind.Data => "Дата",
                LogicNodeKind.TimeHHMM => "Время ЧЧ:ММ",
                LogicNodeKind.TimeHHMMSS => "Время ЧЧ:ММ:СС",
                LogicNodeKind.Gps => GpsSignalCatalog.GetDescription(
                    GetGpsSignal(node)),
                LogicNodeKind.AlarmSignal => NativeSignalCatalog.GetAlarmDescription(
                    GetAlarmSignal(node)),
                LogicNodeKind.Laptime => "Время круга",
                LogicNodeKind.Dash => DashSignalCatalog.GetDescription(
                    GetDashSignal(node)),
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel =>
                    $"CAN {CanChannelCatalog.GetBusNumber(node.Kind)}, " +
                    $"канал {GetCanChannel(node)}",
                LogicNodeKind.Axis => $"Ось {GetAxisNumber(node)}",
                LogicNodeKind.Convert => $"Преобразование {GetConvertNumber(node)}",
                LogicNodeKind.Compare => $"Сравнение {GetGateNumber(node)}",
                LogicNodeKind.And => $"Логическое И {GetGateNumber(node)}",
                LogicNodeKind.Or => $"Логическое ИЛИ {GetGateNumber(node)}",
                LogicNodeKind.Not => $"Логическое НЕ {GetGateNumber(node)}",
                LogicNodeKind.CheckBit => $"Проверка бита {GetGateNumber(node)}",
                LogicNodeKind.LoggerSetup => "Включение логгера",
                LogicNodeKind.LoggerItem => GetLoggerDisplayName(node),
                LogicNodeKind.Wifi => "Wi-Fi",
                _ => null
            };

            return string.IsNullOrWhiteSpace(name) ? node.Title : name;
        }

        private static string GetLoggerDisplayName(LogicNode node)
        {
            string name = node.Fields
                              .FirstOrDefault(field =>
                                  field.Key == LoggerCatalog.NameKey)
                              ?.Value
                              ?.Trim()
                          ?? "";

            return name.Length > 0 ? name : "Параметр логгера";
        }

        /// <summary>
        /// Выражение, которым нода-источник записывается в нативный текст.
        /// </summary>
        public static string GetSourceExpression(LogicNode source) => source.Kind switch
        {
            LogicNodeKind.ConstantTrue => "HI",
            LogicNodeKind.ConstantFalse => "LO",
            LogicNodeKind.Adc => $"ADC.{GetAdcChannel(source)}",
            LogicNodeKind.Di => $"DI.{GetDiChannel(source)}",
            LogicNodeKind.Dash => GetDashSignal(source),
            LogicNodeKind.Data => SystemSignalCatalog.Data,
            LogicNodeKind.TimeHHMM => SystemSignalCatalog.TimeHHMM,
            LogicNodeKind.TimeHHMMSS => SystemSignalCatalog.TimeHHMMSS,
            LogicNodeKind.Gps => GetGpsSignal(source),
            LogicNodeKind.AlarmSignal => GetAlarmSignal(source),
            LogicNodeKind.Laptime => NativeSignalCatalog.Normalize(source.Title),
            LogicNodeKind.Wifi => WifiCatalog.Title,
            LogicNodeKind.IgnitionSt => "IGNITION_ST",
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel =>
                CanChannelCatalog.FormatNodeName(source.Kind, GetCanChannel(source)),
            LogicNodeKind.Axis => AxisCatalog.FormatNodeName(GetAxisNumber(source)),
            LogicNodeKind.Convert => ConvertCatalog.FormatNodeName(
                GetConvertNumber(source)),
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit =>
                GateCatalog.FormatNodeName(source.Kind, GetGateNumber(source)),
            _ => source.Title
        };

        private void OnElementPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not Element element)
                return;

            if (e.PropertyName != nameof(Element.Name))
                return;

            var node = FindElementNode(element.Id);
            if (node is null)
                return;

            node.Title = element.Name;
            Refreshed?.Invoke(this, EventArgs.Empty);
        }
    }
}
