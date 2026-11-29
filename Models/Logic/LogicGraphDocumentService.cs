// ============================================================================
// LogicGraphDocumentService.cs
// ============================================================================
// Загрузка, сохранение, реконсиляция и очистка графа логики.
// LogicState оставляет публичный API и коллекции нод и связей.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Синхронизация графа с проектом и его сохранение.
    /// </summary>
    internal sealed class LogicGraphDocumentService
    {
        private readonly LogicState _owner;
        private readonly Dictionary<string, Element> _elementsById = new();
        private bool _suppressChanged;
        private bool _suspendReconcile;

        public LogicGraphDocumentService(LogicState owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        }

        /// <summary>
        /// Элемент проекта по ID.
        /// </summary>
        public Element? FindElementById(string id) =>
            _elementsById.TryGetValue(id, out var element) ? element : null;

        /// <summary>
        /// Приостанавливает реакцию на изменения коллекции элементов.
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

            var list = elements
                .Where(element => element is not ImageElement { IsTemplateOverlay: true })
                .ToList();
            var actualIds = new HashSet<string>(list.Select(element => element.Id));

            foreach (var element in list)
            {
                if (!_elementsById.ContainsKey(element.Id))
                    element.PropertyChanged += OnElementPropertyChanged;

                _elementsById[element.Id] = element;

                var node = _owner.FindElementNode(element.Id);
                bool isNew = node is null;

                if (node is null)
                {
                    node = CreateElementNode(element);
                    _owner.Nodes.Add(node);
                }

                node.Title = GetElementNodeTitle(element);
                node.ElementId = element.Id;

                if (isNew)
                    InitializeDefaultsForElement(element, node);
            }

            var removed = _owner.Nodes
                .Where(node =>
                    node.Kind == LogicNodeKind.ElementSink &&
                    (node.ElementId is null || !actualIds.Contains(node.ElementId)))
                .ToList();

            foreach (var node in removed)
            {
                var sourceIds = _owner.Connections
                    .Where(connection => connection.TargetNodeId == node.Id)
                    .Select(connection => connection.SourceNodeId)
                    .Distinct()
                    .ToList();

                _owner.ConnectionService.RemoveConnectionsForNode(node.Id);
                _owner.Nodes.Remove(node);

                foreach (var sourceId in sourceIds)
                {
                    var source = _owner.FindNode(sourceId);
                    if (source is not null &&
                        LogicState.IsInputSource(source) &&
                        !_owner.Connections.Any(connection =>
                            connection.SourceNodeId == source.Id))
                    {
                        _owner.Nodes.Remove(source);
                    }
                }
            }

            foreach (var id in _elementsById.Keys
                         .Where(id => !actualIds.Contains(id))
                         .ToList())
            {
                if (_elementsById.TryGetValue(id, out var element))
                    element.PropertyChanged -= OnElementPropertyChanged;

                _elementsById.Remove(id);
            }

            _owner.ConnectionService.SyncElementExpressions();
            _owner.RaiseRefreshed();
        }

        /// <summary>
        /// Загружает граф из проекта.
        /// </summary>
        public void LoadFromDocument(
            LogicGraphDocument? document,
            IEnumerable<Element> elements)
        {
            _suppressChanged = true;

            try
            {
                foreach (var element in _elementsById.Values)
                    element.PropertyChanged -= OnElementPropertyChanged;

                _elementsById.Clear();
                _owner.Nodes.Clear();
                _owner.Connections.Clear();

                if (document?.Nodes is not null)
                {
                    foreach (var node in document.Nodes)
                    {
                        // Выходные ноды элементов сохраняются вместе
                        // с ручной позицией, остальные фиксированные
                        // ноды пересоздаются по элементам.
                        if (node.IsFixed &&
                            node.Kind != LogicNodeKind.ElementSink)
                        {
                            continue;
                        }

                        LogicNodeFactory.MigrateLegacyGpsNode(node);
                        LogicNodeFactory.Normalize(_owner, node);
                        _owner.Nodes.Add(node);
                    }
                }

                EnsureElementNodes(elements);

                if (document?.Connections is not null)
                {
                    foreach (var connection in document.Connections)
                        _owner.ConnectionService.AddConnectionIfValid(connection);
                }

                var knownElements = document?.ElementIds is { Count: > 0 }
                    ? new HashSet<string>(document.ElementIds)
                    : null;

                foreach (var sink in _owner.Nodes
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

                _owner.ConnectionService.SyncElementExpressions();
            }
            finally
            {
                _suppressChanged = false;
            }

            _owner.RaiseRefreshed();
        }

        /// <summary>
        /// Создаёт документ для сохранения в проект.
        /// </summary>
        public LogicGraphDocument ToDocument() => new()
        {
            // Выходные ноды элементов сохраняются, чтобы запомнить
            // их ручную позицию; прочие фиксированные ноды — нет.
            Nodes = _owner.Nodes
                .Where(node =>
                    !node.IsFixed ||
                    node.Kind == LogicNodeKind.ElementSink)
                .ToList(),
            Connections = _owner.Connections.ToList(),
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
                _owner.Nodes.Clear();
                _owner.Connections.Clear();
            }
            finally
            {
                _suppressChanged = false;
            }

            _owner.RaiseRefreshed();
        }

        /// <summary>
        /// Сообщает об изменении графа пользователем.
        /// </summary>
        public void NotifyChanged()
        {
            if (_suppressChanged)
                return;

            _owner.ConnectionService.SyncElementExpressions();
            _owner.RaiseChanged();
            _owner.RaiseRefreshed();
        }

        private void EnsureElementNodes(IEnumerable<Element> elements)
        {
            foreach (var element in elements)
            {
                if (!_elementsById.ContainsKey(element.Id))
                    element.PropertyChanged += OnElementPropertyChanged;

                _elementsById[element.Id] = element;

                var existing = _owner.FindElementNode(element.Id);
                if (existing is not null)
                {
                    existing.Title = GetElementNodeTitle(element);
                    continue;
                }

                _owner.Nodes.Add(CreateElementNode(element));
            }
        }

        private static LogicNode CreateElementNode(Element element)
        {
            var node = new LogicNode
            {
                Id = LogicState.ElementNodePrefix + element.Id,
                Kind = LogicNodeKind.ElementSink,
                Title = GetElementNodeTitle(element),
                ElementId = element.Id,
                IsFixed = true
            };

            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.EnablePortId,
                Name = "Enable",
                ValueType = LogicValueType.Logical
            });

            if (element is ISignalInput)
            {
                node.Inputs.Add(new LogicPort
                {
                    Id = LogicState.InputPortId,
                    Name = "Input",
                    ValueType = LogicValueType.Numeric
                });
            }

            return node;
        }

        private void InitializeDefaultsForElement(Element element, LogicNode sink)
        {
            if (!_owner.ConnectionService.HasConnection(
                    sink.Id,
                    LogicState.EnablePortId))
            {
                string expression = (element.EnableExpression ?? "").Trim();
                if (expression.Length == 0)
                    expression = "HI";

                _owner.ConnectionService.ConnectSourceNode(
                    sink,
                    _owner.ConnectionService.GetOrCreateSourceForSink(expression),
                    LogicState.EnablePortId);
            }

            if (element is ISignalInput signalInput &&
                !_owner.ConnectionService.HasConnection(
                    sink.Id,
                    LogicState.InputPortId))
            {
                string expression = (signalInput.Input ?? "").Trim();
                if (expression.Length == 0)
                {
                    expression = "ADC.1";
                    signalInput.Input = expression;
                }

                _owner.ConnectionService.ConnectSourceNode(
                    sink,
                    _owner.ConnectionService.GetOrCreateSourceForSink(expression),
                    LogicState.InputPortId);
            }
        }

        private void OnElementPropertyChanged(
            object? sender,
            System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (sender is not Element element)
                return;

            if (e.PropertyName is not (nameof(Element.Name) or nameof(Element.Group) or nameof(Element.Page)))
                return;

            var node = _owner.FindElementNode(element.Id);
            if (node is null)
                return;

            node.Title = GetElementNodeTitle(element);
            _owner.RaiseRefreshed();
        }

        /// <summary>
        /// Имя выходной ноды элемента: имя, группа и страница.
        /// </summary>
        private static string GetElementNodeTitle(Element element)
        {
            string name = string.IsNullOrWhiteSpace(element.Name)
                ? "Элемент"
                : element.Name;

            string group = (element.Group ?? "").Trim();
            string page = $"стр. {element.Page}";

            return group.Length == 0
                ? $"{name} ({page})"
                : $"{name} ({group}, {page})";
        }
    }
}
