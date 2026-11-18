// ============================================================================
// LogicConnectionService.cs
// ============================================================================
// Связи графа логики: подключение портов, проверка циклов, общие группы
// и разрешение источников по выражению. LogicState оставляет публичный API
// и хранит коллекции нод и связей.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Операции со связями и общими группами нод.
    /// </summary>
    internal sealed class LogicConnectionService
    {
        private readonly LogicState _owner;

        public LogicConnectionService(LogicState owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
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
                LogicState.GetDashSignal(source) == LogicState.GetDashSignal(target))
            {
                return;
            }

            if (WouldCreateCycle(source, target))
                return;

            if (IsInputBlockedByOtherInstance(target, targetPort.Id))
                return;

            var targetGroupIds = GetSharedGroupIds(target);

            var oldTargetConnections = _owner.Connections
                .Where(connection =>
                    targetGroupIds.Contains(connection.TargetNodeId) &&
                    connection.TargetPortId == targetPort.Id)
                .ToList();

            var oldSources = oldTargetConnections
                .Select(connection => _owner.FindNode(connection.SourceNodeId))
                .Where(node => node is not null)
                .Cast<LogicNode>()
                .Distinct()
                .ToList();

            foreach (var connection in oldTargetConnections)
                _owner.Connections.Remove(connection);

            if (target.Kind == LogicNodeKind.Dash)
            {
                string signal = LogicState.GetDashSignal(target);

                var otherWriters = _owner.Connections
                    .Where(connection =>
                    {
                        if (connection.TargetPortId != LogicState.InputPortId)
                            return false;

                        var otherTarget = _owner.FindNode(connection.TargetNodeId);
                        return otherTarget is { Kind: LogicNodeKind.Dash } &&
                               LogicState.GetDashSignal(otherTarget) == signal;
                    })
                    .ToList();

                oldSources.AddRange(otherWriters
                    .Select(connection => _owner.FindNode(connection.SourceNodeId))
                    .Where(node => node is not null)
                    .Cast<LogicNode>()
                    .Distinct());

                foreach (var connection in otherWriters)
                    _owner.Connections.Remove(connection);
            }

            // Входной источник (HI, ADC, DASH, ALARM и т.п.) — общий:
            // один и тот же сигнал может питать несколько входов.
            // Служебные ноды логгера остаются «один выход — один вход».
            if (!LogicState.CanShareOutput(source))
            {
                var sourceConnections = _owner.Connections
                    .Where(connection =>
                        connection.SourceNodeId == source.Id &&
                        connection.SourcePortId == sourcePort.Id)
                    .ToList();

                foreach (var connection in sourceConnections)
                    _owner.Connections.Remove(connection);
            }

            _owner.Connections.Add(new LogicConnection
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

                if (LogicState.IsInputSource(oldSource) &&
                    !_owner.Connections.Any(connection =>
                        connection.SourceNodeId == oldSource.Id))
                {
                    _owner.Nodes.Remove(oldSource);
                }
            }

            _owner.NotifyChanged();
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

                foreach (var connection in _owner.Connections.Where(item =>
                             nodeGroupIds.Contains(item.SourceNodeId)))
                {
                    var next = _owner.FindNode(connection.TargetNodeId);
                    if (next is not null)
                        stack.Push(next);
                }
            }

            return false;
        }

        /// <summary>
        /// Проверяет совместимость типов портов.
        /// </summary>
        public static bool CanConnect(
            LogicValueType source,
            LogicValueType target) =>
            source == target ||
            source == LogicValueType.Any ||
            target == LogicValueType.Any;

        /// <summary>
        /// Выражение источника, подключённого к входному порту ноды.
        /// </summary>
        public string? GetInputExpression(LogicNode node, string portId)
        {
            var source = GetConnectionSource(node.Id, portId);
            return source is null
                ? null
                : LogicState.GetSourceExpression(source);
        }

        /// <summary>
        /// Находит существующую ноду-источник по выражению или создаёт
        /// стандартную ноду для известного сигнала.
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

            _owner.Nodes.Add(node);
            return node;
        }

        /// <summary>
        /// Относятся ли ноды к одной логической группе.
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
                    LogicState.GetDashSignal(left),
                    LogicState.GetDashSignal(right),
                    StringComparison.Ordinal);
            }

            if (CanChannelCatalog.IsCanKind(left.Kind))
                return LogicState.GetCanChannel(left) == LogicState.GetCanChannel(right);

            if (left.Kind == LogicNodeKind.Axis)
                return LogicState.GetAxisNumber(left) == LogicState.GetAxisNumber(right);

            if (left.Kind == LogicNodeKind.Convert)
                return LogicState.GetConvertNumber(left) == LogicState.GetConvertNumber(right);

            if (GateCatalog.IsGateKind(left.Kind))
                return LogicState.GetGateNumber(left) == LogicState.GetGateNumber(right);

            return false;
        }

        /// <summary>
        /// ID всех нод, входящих в логическую группу.
        /// </summary>
        public HashSet<string> GetSharedGroupIds(LogicNode node) =>
            _owner.Nodes
                .Where(other =>
                    other.Id == node.Id ||
                    AreSameLogicalNode(node, other))
                .Select(other => other.Id)
                .ToHashSet();

        /// <summary>
        /// Есть ли у группы подключение к этому входному порту.
        /// </summary>
        public bool HasSharedInput(LogicNode node, string portId) =>
            GetSharedInputConnection(node, portId) is not null;

        /// <summary>
        /// Подключён ли порт именно у этой ноды.
        /// </summary>
        public bool HasDirectInput(LogicNode node, string portId) =>
            _owner.Connections.Any(connection =>
                connection.TargetNodeId == node.Id &&
                connection.TargetPortId == portId);

        /// <summary>
        /// Занят ли вход другим экземпляром логической группы.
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

            var connections = _owner.Connections
                .Where(connection =>
                    groupIds.Contains(connection.TargetNodeId) &&
                    connection.TargetPortId == portId)
                .ToList();

            if (connections.Count == 0)
                return false;

            var sources = connections
                .Select(connection => _owner.FindNode(connection.SourceNodeId))
                .Where(source => source is not null)
                .Cast<LogicNode>()
                .Distinct()
                .ToList();

            ClearDisconnectedElementExpression(node, portId);

            foreach (var connection in connections)
                _owner.Connections.Remove(connection);

            foreach (var source in sources)
            {
                if (LogicState.IsInputSource(source) &&
                    !_owner.Connections.Any(connection =>
                        connection.SourceNodeId == source.Id))
                {
                    _owner.Nodes.Remove(source);
                }
            }

            _owner.NotifyChanged();
            return true;
        }

        /// <summary>
        /// Есть ли у ноды или её группы подключение к порту.
        /// </summary>
        public bool HasConnection(string nodeId, string portId)
        {
            var node = _owner.FindNode(nodeId);
            if (node is null)
                return false;

            if (node.Kind == LogicNodeKind.Dash)
            {
                return _owner.Connections.Any(connection =>
                    connection.TargetNodeId == nodeId &&
                    connection.TargetPortId == portId);
            }

            var groupIds = GetSharedGroupIds(node);

            return _owner.Connections.Any(connection =>
                groupIds.Contains(connection.TargetNodeId) &&
                connection.TargetPortId == portId);
        }

        /// <summary>
        /// Возвращает источник для одного входа элемента. Если все
        /// экземпляры этого сигнала заняты, создаётся копия.
        /// </summary>
        public LogicNode? GetOrCreateSourceForSink(string expression)
        {
            var unused = _owner.Nodes.FirstOrDefault(node =>
                !node.IsFixed &&
                node.Kind != LogicNodeKind.ElementSink &&
                node.Outputs.Count > 0 &&
                string.Equals(
                    LogicState.GetSourceExpression(node),
                    expression,
                    StringComparison.OrdinalIgnoreCase) &&
                !_owner.Connections.Any(connection =>
                    connection.SourceNodeId == node.Id));

            if (unused is not null)
                return unused;

            var existing = FindSourceNodeByExpression(expression);
            if (existing is not null)
                return _owner.DuplicateNode(existing);

            return EnsureSourceNodeForExpression(expression);
        }

        /// <summary>
        /// Подключает готовую ноду-источник к входному порту элемента.
        /// </summary>
        public void ConnectSourceNode(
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

            _owner.Connections.Add(new LogicConnection
            {
                SourceNodeId = source.Id,
                SourcePortId = sourcePort.Id,
                TargetNodeId = sink.Id,
                TargetPortId = targetPortId
            });
        }

        /// <summary>
        /// Проверяет и добавляет загруженную связь.
        /// </summary>
        public void AddConnectionIfValid(LogicConnection connection)
        {
            var source = _owner.FindNode(connection.SourceNodeId);
            var target = _owner.FindNode(connection.TargetNodeId);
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
                    LogicState.GetDashSignal(source) == LogicState.GetDashSignal(target))
                {
                    return;
                }
            }

            if (WouldCreateCycle(source, target))
                return;

            if (target.Kind == LogicNodeKind.Dash)
            {
                string signal = LogicState.GetDashSignal(target);

                bool duplicateWriter = _owner.Connections.Any(existing =>
                {
                    if (existing.TargetPortId != LogicState.InputPortId)
                        return false;

                    var otherTarget = _owner.FindNode(existing.TargetNodeId);
                    return otherTarget is { Kind: LogicNodeKind.Dash } &&
                           LogicState.GetDashSignal(otherTarget) == signal;
                });

                if (duplicateWriter)
                    return;
            }

            bool duplicateTarget = _owner.Connections.Any(existing =>
                existing.TargetNodeId == connection.TargetNodeId &&
                existing.TargetPortId == connection.TargetPortId);

            bool duplicateSource = !LogicState.CanShareOutput(source) &&
                _owner.Connections.Any(existing =>
                    existing.SourceNodeId == connection.SourceNodeId &&
                    existing.SourcePortId == connection.SourcePortId);

            if (!duplicateTarget && !duplicateSource)
                _owner.Connections.Add(connection);
        }

        /// <summary>
        /// Удаляет все связи ноды.
        /// </summary>
        public void RemoveConnectionsForNode(string nodeId)
        {
            var affected = _owner.Connections
                .Where(connection =>
                    connection.SourceNodeId == nodeId ||
                    connection.TargetNodeId == nodeId)
                .ToList();

            foreach (var connection in affected)
                _owner.Connections.Remove(connection);
        }

        /// <summary>
        /// Переносит выражения источников в свойства элементов.
        /// </summary>
        public void SyncElementExpressions()
        {
            foreach (var sink in _owner.Nodes
                         .Where(node => node.Kind == LogicNodeKind.ElementSink))
            {
                if (sink.ElementId is null ||
                    _owner.FindElementById(sink.ElementId) is not { } element)
                {
                    continue;
                }

                foreach (var connection in _owner.Connections.Where(connection =>
                             connection.TargetNodeId == sink.Id))
                {
                    var source = _owner.FindNode(connection.SourceNodeId);
                    if (source is null)
                        continue;

                    string expression = LogicState.GetSourceExpression(source);

                    if (connection.TargetPortId == LogicState.EnablePortId)
                    {
                        element.EnableExpression = expression;
                    }
                    else if (connection.TargetPortId == LogicState.InputPortId &&
                             element is ISignalInput signalInput)
                    {
                        signalInput.Input = expression;
                    }
                }
            }
        }

        /// <summary>
        /// При смене идентификатора нода покидает старую группу.
        /// </summary>
        public void DetachInputsForGroupChange(LogicNode node)
        {
            var siblings = _owner.Nodes
                .Where(other => AreSameLogicalNode(node, other))
                .ToList();

            if (siblings.Count == 0)
            {
                foreach (var connection in _owner.Connections
                             .Where(item => item.TargetNodeId == node.Id)
                             .ToList())
                {
                    _owner.Connections.Remove(connection);
                }

                return;
            }

            var siblingIds = siblings
                .Select(sibling => sibling.Id)
                .ToHashSet();
            var replacement = siblings[0];

            foreach (var connection in _owner.Connections
                         .Where(item => item.TargetNodeId == node.Id)
                         .ToList())
            {
                bool busy = _owner.Connections.Any(other =>
                    other.Id != connection.Id &&
                    other.TargetPortId == connection.TargetPortId &&
                    siblingIds.Contains(other.TargetNodeId));

                if (busy)
                    _owner.Connections.Remove(connection);
                else
                    connection.TargetNodeId = replacement.Id;
            }
        }

        /// <summary>
        /// Снимает полутоновый источник DASH при записи нового значения.
        /// </summary>
        public void DetachInputConnection(LogicNode node)
        {
            var connection = _owner.Connections.FirstOrDefault(item =>
                item.TargetNodeId == node.Id &&
                item.TargetPortId == LogicState.InputPortId);

            if (connection is null)
                return;

            _owner.Connections.Remove(connection);

            var source = _owner.FindNode(connection.SourceNodeId);
            if (source is not null &&
                LogicState.IsInputSource(source) &&
                !_owner.Connections.Any(item => item.SourceNodeId == source.Id))
            {
                _owner.Nodes.Remove(source);
            }
        }

        internal LogicNode? GetConnectionSource(string nodeId, string portId)
        {
            var node = _owner.FindNode(nodeId);
            if (node is null)
                return null;

            var groupIds = GetSharedGroupIds(node);
            var connection = _owner.Connections.FirstOrDefault(item =>
                groupIds.Contains(item.TargetNodeId) &&
                item.TargetPortId == portId);

            return connection is null
                ? null
                : _owner.FindNode(connection.SourceNodeId);
        }

        private LogicConnection? GetSharedInputConnection(
            LogicNode node,
            string portId)
        {
            var groupIds = GetSharedGroupIds(node);

            return _owner.Connections.FirstOrDefault(connection =>
                groupIds.Contains(connection.TargetNodeId) &&
                connection.TargetPortId == portId);
        }

        private LogicNode? FindSourceNodeByExpression(string expression) =>
            _owner.Nodes.FirstOrDefault(node =>
                !node.IsFixed &&
                node.Kind != LogicNodeKind.ElementSink &&
                node.Outputs.Count > 0 &&
                string.Equals(
                    LogicState.GetSourceExpression(node),
                    expression,
                    StringComparison.OrdinalIgnoreCase));

        private LogicNode? CreateSourceNodeForExpression(
            string expression,
            double x,
            double y)
        {
            if (string.Equals(expression, "HI", StringComparison.OrdinalIgnoreCase))
                return LogicNodeFactory.Create(_owner, LogicNodeKind.ConstantTrue, x, y);

            if (string.Equals(expression, "LO", StringComparison.OrdinalIgnoreCase))
                return LogicNodeFactory.Create(_owner, LogicNodeKind.ConstantFalse, x, y);

            if (string.Equals(expression, "IGNITION_ST", StringComparison.OrdinalIgnoreCase))
                return LogicNodeFactory.Create(_owner, LogicNodeKind.IgnitionSt, x, y);

            if (NativeSignalCatalog.IsAlarm(expression))
                return LogicNodeFactory.CreateAlarmNode(
                    x,
                    y,
                    NativeSignalCatalog.Normalize(expression));

            if (NativeSignalCatalog.IsLaptime(expression))
            {
                return LogicNodeFactory.CreateNativeSignalNode(
                    LogicNodeKind.Laptime,
                    NativeSignalCatalog.Normalize(expression),
                    LogicValueType.Numeric,
                    x,
                    y);
            }

            if (TryParseChannelExpression(expression, "ADC.", 1, 8, out int adc))
                return LogicNodeFactory.Create(_owner, LogicNodeKind.Adc, x, y, adc);

            if (TryParseChannelExpression(
                    expression,
                    "DI.",
                    1,
                    LogicState.DiChannelCount,
                    out int di))
            {
                return LogicNodeFactory.CreateDiNode(x, y, di);
            }

            if (string.Equals(
                    expression,
                    SystemSignalCatalog.Data,
                    StringComparison.OrdinalIgnoreCase))
            {
                return LogicNodeFactory.Create(_owner, LogicNodeKind.Data, x, y);
            }

            if (string.Equals(
                    expression,
                    SystemSignalCatalog.TimeHHMM,
                    StringComparison.OrdinalIgnoreCase))
            {
                return LogicNodeFactory.Create(_owner, LogicNodeKind.TimeHHMM, x, y);
            }

            if (string.Equals(
                    expression,
                    SystemSignalCatalog.TimeHHMMSS,
                    StringComparison.OrdinalIgnoreCase))
            {
                return LogicNodeFactory.Create(_owner, LogicNodeKind.TimeHHMMSS, x, y);
            }

            if (GpsSignalCatalog.IsKnown(expression))
                return LogicNodeFactory.CreateGpsNode(
                    x,
                    y,
                    GpsSignalCatalog.Normalize(expression));

            if (DashSignalCatalog.IsKnown(expression))
                return LogicNodeFactory.CreateDashNode(
                    x,
                    y,
                    DashSignalCatalog.Normalize(expression));

            if (CanChannelCatalog.TryParseNodeName(
                    expression,
                    LogicNodeKind.Can1Channel,
                    out int can1))
            {
                var node = LogicNodeFactory.CreateCanChannelNode(
                    _owner,
                    LogicNodeKind.Can1Channel,
                    x,
                    y);
                SetCanChannelNumber(node, can1);
                return node;
            }

            if (CanChannelCatalog.TryParseNodeName(
                    expression,
                    LogicNodeKind.Can2Channel,
                    out int can2))
            {
                var node = LogicNodeFactory.CreateCanChannelNode(
                    _owner,
                    LogicNodeKind.Can2Channel,
                    x,
                    y);
                SetCanChannelNumber(node, can2);
                return node;
            }

            if (AxisCatalog.TryParseNodeName(expression, out int axis))
            {
                var node = LogicNodeFactory.CreateAxisNode(_owner, x, y);
                SetNumberField(node, AxisCatalog.NumberKey, axis);
                LogicNodeFactory.Normalize(_owner, node);
                return node;
            }

            if (ConvertCatalog.TryParseNodeName(expression, out int convert))
            {
                var node = LogicNodeFactory.CreateConvertNode(_owner, x, y);
                SetNumberField(node, ConvertCatalog.NumberKey, convert);
                LogicNodeFactory.Normalize(_owner, node);
                return node;
            }

            if (TimerCatalog.TryParseNodeName(expression, out int timer))
            {
                var node = LogicNodeFactory.CreateTimerNode(_owner, x, y);
                SetNumberField(node, TimerCatalog.NumberKey, timer);
                LogicNodeFactory.Normalize(_owner, node);
                return node;
            }

            if (CounterCatalog.TryParseNodeName(expression, out int counter))
            {
                var node = LogicNodeFactory.CreateCounterNode(_owner, x, y);
                SetNumberField(node, CounterCatalog.NumberKey, counter);
                LogicNodeFactory.Normalize(_owner, node);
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

                var node = LogicNodeFactory.CreateGateNode(_owner, kind, x, y);
                SetNumberField(node, GateCatalog.NumberKey, gate);
                LogicNodeFactory.Normalize(_owner, node);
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

        private void ClearDisconnectedElementExpression(
            LogicNode node,
            string portId)
        {
            if (node.Kind != LogicNodeKind.ElementSink ||
                node.ElementId is null ||
                _owner.FindElementById(node.ElementId) is not { } element)
            {
                return;
            }

            if (portId == LogicState.EnablePortId)
            {
                element.EnableExpression = "HI";
            }
            else if (portId == LogicState.InputPortId &&
                     element is ISignalInput signalInput)
            {
                signalInput.Input = "";
            }
        }
    }
}
