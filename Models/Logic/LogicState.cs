// ============================================================================
// LogicState.cs
// ============================================================================
// Состояние графа логики: входные ноды-источники, выходные ноды элементов
// и связи между ними. Создание нод вынесено в LogicNodeFactory, связи —
// в LogicConnectionService, загрузка и сохранение — в
// LogicGraphDocumentService.
// 
// Автор: Likus
// 18.11.2026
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
    public sealed partial class LogicState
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

        /// <summary>ID входа увеличения COUNTER.</summary>
        public const string UpPortId = "up";

        /// <summary>ID входа уменьшения COUNTER.</summary>
        public const string DownPortId = "down";

        /// <summary>ID входа сброса COUNTER.</summary>
        public const string ResetPortId = "reset";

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

        private LogicConnectionService? _connectionService;
        private LogicGraphDocumentService? _documentService;
        private TimerCounterSettingsService? _timerSettings;
        private SignalSettingsService? _signalSettings;
        private GateSettingsService? _gateSettings;
        private CanAxisConvertSettingsService? _canAxisSettings;

        /// <summary>
        /// Все ноды графа.
        /// </summary>
        public ObservableCollection<LogicNode> Nodes { get; } = new();

        /// <summary>
        /// Все связи графа.
        /// </summary>
        public ObservableCollection<LogicConnection> Connections { get; } = new();

        /// <summary>
        /// Операции со связями и общими группами.
        /// </summary>
        internal LogicConnectionService ConnectionService =>
            _connectionService ??= new LogicConnectionService(this);

        /// <summary>
        /// Загрузка, сохранение и синхронизация с элементами.
        /// </summary>
        internal LogicGraphDocumentService DocumentService =>
            _documentService ??= new LogicGraphDocumentService(this);

        internal TimerCounterSettingsService TimerSettings =>
            _timerSettings ??= new TimerCounterSettingsService(this);

        internal SignalSettingsService SignalSettings =>
            _signalSettings ??= new SignalSettingsService(this);

        internal GateSettingsService GateSettings =>
            _gateSettings ??= new GateSettingsService(this);

        internal CanAxisConvertSettingsService CanAxisSettings =>
            _canAxisSettings ??= new CanAxisConvertSettingsService(this);

        public static int GetCanChannel(LogicNode node) =>
            CanAxisConvertSettingsService.GetCanChannel(node);

        public static bool IsCanAdvanced(LogicNode node) =>
            CanAxisConvertSettingsService.IsCanAdvanced(node);

        public int CountCanChannelInstances(LogicNodeKind kind, int channel) =>
            CanAxisSettings.CountCanChannelInstances(kind, channel);

        public int NextFreeCanChannel(LogicNodeKind kind) =>
            CanAxisSettings.NextFreeCanChannel(kind);

        public bool TrySetCanField(
            LogicNode node,
            LogicField field,
            string value,
            out string error) =>
            CanAxisSettings.TrySetCanField(node, field, value, out error);

        public static bool HaveSameCanSettings(LogicNode left, LogicNode right) =>
            CanAxisConvertSettingsService.HaveSameCanSettings(left, right);

        public static int GetAxisNumber(LogicNode node) =>
            CanAxisConvertSettingsService.GetAxisNumber(node);

        public static string GetAxisValues(LogicNode node) =>
            CanAxisConvertSettingsService.GetAxisValues(node);

        public int CountAxisInstances(int number) =>
            CanAxisSettings.CountAxisInstances(number);

        public int NextFreeAxisNumber() => CanAxisSettings.NextFreeAxisNumber();

        public bool TrySetAxisField(
            LogicNode node,
            LogicField field,
            string value,
            out string error) =>
            CanAxisSettings.TrySetAxisField(node, field, value, out error);

        public static bool HaveSameAxisSettings(LogicNode left, LogicNode right) =>
            CanAxisConvertSettingsService.HaveSameAxisSettings(left, right);

        public static int GetConvertNumber(LogicNode node) =>
            CanAxisConvertSettingsService.GetConvertNumber(node);

        public int CountConvertInstances(int number) =>
            CanAxisSettings.CountConvertInstances(number);

        public int NextFreeConvertNumber() =>
            CanAxisSettings.NextFreeConvertNumber();

        public bool TrySetConvertField(
            LogicNode node,
            LogicField field,
            string value,
            out string error) =>
            CanAxisSettings.TrySetConvertField(node, field, value, out error);

        public ConvertBinding GetConvertBinding(LogicNode node) =>
            CanAxisSettings.GetConvertBinding(node);

        public static string GetDisplayName(LogicNode node) =>
            LogicNodeDisplayService.GetDisplayName(node);

        public void SetDisplayName(LogicNode node, string? name) =>
            LogicNodeDisplayService.SetDisplayName(this, node, name);

        public static string GetDefaultDisplayName(LogicNode node) =>
            LogicNodeDisplayService.GetDefaultDisplayName(node);

        public static string GetSourceExpression(LogicNode source) =>
            LogicNodeDisplayService.GetSourceExpression(source);

        public static int GetGateNumber(LogicNode node) =>
            GateSettingsService.GetGateNumber(node);

        public static int GetCheckBitBit(LogicNode node) =>
            GateSettingsService.GetCheckBitBit(node);

        public static int GetGateInputCount(LogicNode node) =>
            GateSettingsService.GetGateInputCount(node);

        public int CountGateInstances(LogicNodeKind kind, int number) =>
            GateSettings.CountGateInstances(kind, number);

        public int NextFreeGateNumber(LogicNodeKind kind) =>
            GateSettings.NextFreeGateNumber(kind);

        public bool TrySetGateField(
            LogicNode node,
            LogicField field,
            string value,
            out string error) =>
            GateSettings.TrySetGateField(node, field, value, out error);

        public bool TrySetLoggerField(
            LogicNode node,
            LogicField field,
            string value,
            out string error) =>
            GateSettings.TrySetLoggerField(node, field, value, out error);

        public GateBinding GetGateBinding(LogicNode node) =>
            GateSettings.GetGateBinding(node);

        public static string GetDashSignal(LogicNode node) =>
            SignalSettingsService.GetDashSignal(node);

        public static string GetGpsSignal(LogicNode node) =>
            SignalSettingsService.GetGpsSignal(node);

        public static string GetAlarmSignal(LogicNode node) =>
            SignalSettingsService.GetAlarmSignal(node);

        public void SetGpsSignal(LogicNode node, string signal) =>
            SignalSettings.SetGpsSignal(node, signal);

        public void SetAlarmSignal(LogicNode node, string signal) =>
            SignalSettings.SetAlarmSignal(node, signal);

        public void SetDashSignal(LogicNode node, string signal) =>
            SignalSettings.SetDashSignal(node, signal);

        public int CountDashInstances(string signal) =>
            SignalSettings.CountDashInstances(signal);

        public LogicNode? FindDashWriter(string signal) =>
            SignalSettings.FindDashWriter(signal);

        public string? GetDashWriterExpression(string signal) =>
            SignalSettings.GetDashWriterExpression(signal);

        public static int GetTimerNumber(LogicNode node) =>
            TimerCounterSettingsService.GetTimerNumber(node);

        public int NextFreeTimerNumber() => TimerSettings.NextFreeTimerNumber();

        public int CountTimerInstances(int number) =>
            TimerSettings.CountTimerInstances(number);

        public bool TrySetTimerField(
            LogicNode node,
            LogicField field,
            string value,
            out string error) =>
            TimerSettings.TrySetTimerField(node, field, value, out error);

        public static int GetCounterNumber(LogicNode node) =>
            TimerCounterSettingsService.GetCounterNumber(node);

        public int NextFreeCounterNumber() => TimerSettings.NextFreeCounterNumber();

        public int CountCounterInstances(int number) =>
            TimerSettings.CountCounterInstances(number);

        public bool TrySetCounterField(
            LogicNode node,
            LogicField field,
            string value,
            out string error) =>
            TimerSettings.TrySetCounterField(node, field, value, out error);

        /// <summary>
        /// Элемент проекта по ID.
        /// </summary>
        internal Element? FindElementById(string id) =>
            DocumentService.FindElementById(id);

        /// <summary>
        /// Пользовательские изменения графа: связи, перемещение, поля.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Изменение состава нод: добавлен/удалён элемент, изменено имя.
        /// </summary>
        public event EventHandler? Refreshed;

        internal void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

        internal void RaiseRefreshed() => Refreshed?.Invoke(this, EventArgs.Empty);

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
        /// Приостанавливает реакцию на изменения элементов при загрузке.
        /// </summary>
        public void BeginLoad() => DocumentService.BeginLoad();

        /// <summary>
        /// Возобновляет реакцию на изменения элементов.
        /// </summary>
        public void EndLoad() => DocumentService.EndLoad();

        /// <summary>
        /// Синхронизирует ноды элементов с проектом.
        /// </summary>
        public void Reconcile(IEnumerable<Element> elements) =>
            DocumentService.Reconcile(elements);

        /// <summary>
        /// Загружает граф из проекта.
        /// </summary>
        public void LoadFromDocument(
            LogicGraphDocument? document,
            IEnumerable<Element> elements) =>
            DocumentService.LoadFromDocument(document, elements);

        /// <summary>
        /// Создаёт документ для сохранения.
        /// </summary>
        public LogicGraphDocument ToDocument() => DocumentService.ToDocument();

        /// <summary>
        /// Очищает граф.
        /// </summary>
        public void Clear() => DocumentService.Clear();

        /// <summary>
        /// Сообщает об изменении графа пользователем.
        /// </summary>
        public void NotifyChanged() => DocumentService.NotifyChanged();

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
        /// Создаёт ноду через фабрику; публичный API LogicState не меняется.
        /// </summary>
        private LogicNode CreateInputNode(
            LogicNodeKind kind,
            double x,
            double y,
            int adcChannel) =>
            LogicNodeFactory.Create(this, kind, x, y, adcChannel);

        /// <summary>
        /// Нормализует загруженную ноду через фабрику.
        /// </summary>
        private void NormalizeNodeSettings(LogicNode node) =>
            LogicNodeFactory.Normalize(this, node);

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
                    !ConnectionService.HasConnection(dashReplacement.Id, InputPortId))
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
                    FindElementById(target.ElementId) is not { } element)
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

            ConnectionService.RemoveConnectionsForNode(node.Id);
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
            LogicPort targetPort) =>
            ConnectionService.Connect(source, sourcePort, target, targetPort);

        /// <summary>
        /// Проверяет совместимость типов портов.
        /// </summary>
        public static bool CanConnect(LogicValueType source, LogicValueType target) =>
            LogicConnectionService.CanConnect(source, target);

        /// <summary>
        /// Относятся ли ноды к одной логической группе.
        /// </summary>
        public static bool AreSameLogicalNode(LogicNode left, LogicNode right) =>
            LogicConnectionService.AreSameLogicalNode(left, right);

        /// <summary>
        /// ID всех нод логической группы.
        /// </summary>
        internal HashSet<string> GetSharedGroupIds(LogicNode node) =>
            ConnectionService.GetSharedGroupIds(node);

        /// <summary>
        /// Выражение источника, подключённого к входному порту ноды.
        /// </summary>
        public string? GetInputExpression(LogicNode node, string portId) =>
            ConnectionService.GetInputExpression(node, portId);

        /// <summary>
        /// Находит или создаёт ноду-источник по выражению.
        /// </summary>
        public LogicNode? EnsureSourceNodeForExpression(
            string? expression,
            double x = 0,
            double y = 0) =>
            ConnectionService.EnsureSourceNodeForExpression(expression, x, y);

        /// <summary>
        /// Есть ли у группы подключение к входному порту.
        /// </summary>
        public bool HasSharedInput(LogicNode node, string portId) =>
            ConnectionService.HasSharedInput(node, portId);

        /// <summary>
        /// Подключён ли порт именно у этой ноды.
        /// </summary>
        public bool HasDirectInput(LogicNode node, string portId) =>
            ConnectionService.HasDirectInput(node, portId);

        /// <summary>
        /// Занят ли вход другим экземпляром группы.
        /// </summary>
        public bool IsInputBlockedByOtherInstance(LogicNode node, string portId) =>
            ConnectionService.IsInputBlockedByOtherInstance(node, portId);

        /// <summary>
        /// Отключает вход у всей логической группы.
        /// </summary>
        public bool DisconnectSharedInput(LogicNode node, string portId) =>
            ConnectionService.DisconnectSharedInput(node, portId);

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
    }
}
