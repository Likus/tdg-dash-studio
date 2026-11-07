// ============================================================================
// LogicState.cs
// ============================================================================
// Состояние графа логики: входные ноды-источники, выходные ноды элементов
// и связи между ними.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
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

        /// <summary>Ключ поля канала ADC.</summary>
        public const string AdcChannelFieldKey = "channel";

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
        /// Создаёт входную ноду-источник и добавляет её на холст.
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

            RemoveConnectionsForNode(node.Id);
            Nodes.Remove(node);
            NotifyChanged();
            return true;
        }

        /// <summary>
        /// Создаёт копию ноды со смещением и без связей.
        /// Выходные ноды элементов и будущие фиксированные ноды не копируются.
        /// </summary>
        public LogicNode? DuplicateNode(LogicNode node)
        {
            if (node.IsFixed)
                return null;

            var copy = new LogicNode
            {
                Kind = node.Kind,
                Title = node.Title,
                X = node.X + 24,
                Y = node.Y + 24,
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

            Nodes.Add(copy);
            NotifyChanged();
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
            if (target.Kind != LogicNodeKind.ElementSink)
                return;

            if (!source.Outputs.Contains(sourcePort) ||
                !target.Inputs.Contains(targetPort))
            {
                return;
            }

            if (!CanConnect(sourcePort.ValueType, targetPort.ValueType))
                return;

            var oldTargetConnections = Connections
                .Where(connection =>
                    connection.TargetNodeId == target.Id &&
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

            var sourceConnections = Connections
                .Where(connection =>
                    connection.SourceNodeId == source.Id &&
                    connection.SourcePortId == sourcePort.Id)
                .ToList();

            foreach (var connection in sourceConnections)
                Connections.Remove(connection);

            Connections.Add(new LogicConnection
            {
                SourceNodeId = source.Id,
                SourcePortId = sourcePort.Id,
                TargetNodeId = target.Id,
                TargetPortId = targetPort.Id
            });

            foreach (var oldSource in oldSources)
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
        /// Проверяет совместимость типов портов.
        /// </summary>
        public static bool CanConnect(LogicValueType source, LogicValueType target) =>
            source == target ||
            source == LogicValueType.Any ||
            target == LogicValueType.Any;

        /// <summary>
        /// Является ли нода входным источником HI/LO/ADC.
        /// </summary>
        public static bool IsInputSource(LogicNode node) =>
            node.Kind is LogicNodeKind.ConstantTrue
                or LogicNodeKind.ConstantFalse
                or LogicNodeKind.Adc;

        /// <summary>
        /// Канал ADC (1–8). Если поле некорректно, возвращает 1.
        /// </summary>
        public static int GetAdcChannel(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == AdcChannelFieldKey);

            return int.TryParse(field?.Value, out int channel) &&
                   channel >= 1 &&
                   channel <= 8
                ? channel
                : 1;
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

                        if (node.Kind == LogicNodeKind.Adc)
                            node.Title = $"ADC.{GetAdcChannel(node)}";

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

        private static LogicNode CreateInputNode(
            LogicNodeKind kind,
            double x,
            double y,
            int adcChannel)
        {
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
                Title = kind == LogicNodeKind.ConstantTrue ? "HI" : "LO",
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

        private void InitializeDefaultsForElement(Element element, LogicNode sink)
        {
            if (!HasConnection(sink.Id, EnablePortId))
            {
                string expression = (element.EnableExpression ?? "").Trim();
                LogicNodeKind? kind = null;

                if (string.Equals(expression, "LO", StringComparison.OrdinalIgnoreCase))
                    kind = LogicNodeKind.ConstantFalse;
                else if (expression.Length == 0 ||
                         string.Equals(expression, "HI", StringComparison.OrdinalIgnoreCase))
                    kind = LogicNodeKind.ConstantTrue;

                if (kind is not null)
                    AddDefaultConnection(sink, kind.Value, EnablePortId, 1);
            }

            if (element is ISignalInput signalInput &&
                !HasConnection(sink.Id, InputPortId))
            {
                string expression = (signalInput.Input ?? "").Trim();
                int channel;

                if (TryParseAdcChannel(expression, out channel))
                {
                    AddDefaultConnection(sink, LogicNodeKind.Adc, InputPortId, channel);
                }
                else if (expression.Length == 0)
                {
                    channel = 1;
                    signalInput.Input = "ADC.1";
                    AddDefaultConnection(sink, LogicNodeKind.Adc, InputPortId, channel);
                }
            }
        }

        private void AddDefaultConnection(
            LogicNode sink,
            LogicNodeKind kind,
            string targetPortId,
            int adcChannel)
        {
            var source = CreateInputNode(kind, 0, 0, adcChannel);
            Nodes.Add(source);

            Connections.Add(new LogicConnection
            {
                SourceNodeId = source.Id,
                SourcePortId = ValuePortId,
                TargetNodeId = sink.Id,
                TargetPortId = targetPortId
            });
        }

        private bool HasConnection(string nodeId, string portId) =>
            Connections.Any(connection =>
                connection.TargetNodeId == nodeId &&
                connection.TargetPortId == portId);

        private static bool TryParseAdcChannel(string expression, out int channel)
        {
            channel = 0;

            if (!expression.StartsWith("ADC.", StringComparison.OrdinalIgnoreCase))
                return false;

            return int.TryParse(
                       expression.Substring("ADC.".Length),
                       out channel) &&
                   channel >= 1 &&
                   channel <= 8;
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

            bool duplicateTarget = Connections.Any(existing =>
                existing.TargetNodeId == connection.TargetNodeId &&
                existing.TargetPortId == connection.TargetPortId);

            bool duplicateSource = Connections.Any(existing =>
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

        private static string GetSourceExpression(LogicNode source) => source.Kind switch
        {
            LogicNodeKind.ConstantTrue => "HI",
            LogicNodeKind.ConstantFalse => "LO",
            LogicNodeKind.Adc => $"ADC.{GetAdcChannel(source)}",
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
