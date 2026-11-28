// ============================================================================
// ScrLogicImporter.cs
// ============================================================================
// Импорт блока логики и CAN из scr.txt в LogicGraphDocument.
// Разбирает поддерживаемые строки, создаёт ноды и связи, а неподдержанные
// команды возвращает в диагностику, не теряя остальные данные.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Services.Import
{
    /// <summary>
    /// Переносит строки после GREND; в граф логики.
    /// </summary>
    public sealed partial class ScrLogicImporter
    {
        private readonly LogicState _logic = new();
        private readonly List<PendingConnection> _pending = new();
        private List<ScrDiagnostic> _diagnostics = new();
        private int _nodeIndex;

        /// <summary>
        /// Импортирует логические строки. Возвращает null, если граф пуст.
        /// </summary>
        public LogicGraphDocument? Import(
            IEnumerable<ScrStatement> statements,
            List<ScrDiagnostic> diagnostics)
        {
            _diagnostics = diagnostics ?? new List<ScrDiagnostic>();
            _pending.Clear();
            _nodeIndex = 0;

            foreach (var statement in statements)
                ImportLine(statement);

            ApplyConnections();

            return _logic.Nodes.Count == 0
                ? null
                : _logic.ToDocument();
        }

        private void ImportLine(ScrStatement statement)
        {
            string command = statement.Command.Trim();

            if (command.Equals("WIFI_SETUP", StringComparison.OrdinalIgnoreCase))
            {
                ImportWifi(statement);
                return;
            }

            if (command.Equals("LOGGER_SETUP", StringComparison.OrdinalIgnoreCase))
            {
                ImportLoggerSetup(statement);
                return;
            }

            if (command.Equals("LOGGER_ITEM", StringComparison.OrdinalIgnoreCase))
            {
                ImportLoggerItem(statement);
                return;
            }

            if (command.StartsWith("DASH_", StringComparison.OrdinalIgnoreCase))
            {
                ImportDash(statement, command);
                return;
            }

            if (TryParseCan(command, LogicNodeKind.Can1Channel, out int can1))
            {
                ImportCan(statement, LogicNodeKind.Can1Channel, can1);
                return;
            }

            if (TryParseCan(command, LogicNodeKind.Can2Channel, out int can2))
            {
                ImportCan(statement, LogicNodeKind.Can2Channel, can2);
                return;
            }

            if (AxisCatalog.TryParseNodeName(command, out int axis))
            {
                ImportAxis(statement, axis);
                return;
            }

            if (ConvertCatalog.TryParseNodeName(command, out int convert))
            {
                ImportConvert(statement, convert);
                return;
            }

            if (GateCatalog.TryParseNodeName(LogicNodeKind.Compare, command, out int compare))
            {
                ImportCompare(statement, compare);
                return;
            }

            if (GateCatalog.TryParseNodeName(LogicNodeKind.And, command, out int and))
            {
                ImportMultiGate(statement, LogicNodeKind.And, and);
                return;
            }

            if (GateCatalog.TryParseNodeName(LogicNodeKind.Or, command, out int or))
            {
                ImportMultiGate(statement, LogicNodeKind.Or, or);
                return;
            }

            if (GateCatalog.TryParseNodeName(LogicNodeKind.Not, command, out int not))
            {
                ImportNot(statement, not);
                return;
            }

            if (GateCatalog.TryParseNodeName(LogicNodeKind.CheckBit, command, out int checkBit))
            {
                ImportCheckBit(statement, checkBit);
                return;
            }

            if (TimerCatalog.TryParseNodeName(command, out int timer))
            {
                ImportTimer(statement, timer);
                return;
            }

            if (CounterCatalog.TryParseNodeName(command, out int counter))
            {
                ImportCounter(statement, counter);
                return;
            }

            if (ExtraNodeCatalog.TryParseNodeName(
                    LogicNodeKind.CanStream,
                    command,
                    out int stream))
            {
                ImportCanStream(statement, stream);
                return;
            }

            if (ExtraNodeCatalog.TryParseNodeName(
                    LogicNodeKind.Can1Out,
                    command,
                    out int can1Out))
            {
                ImportCanOut(statement, LogicNodeKind.Can1Out, can1Out);
                return;
            }

            if (ExtraNodeCatalog.TryParseNodeName(
                    LogicNodeKind.Can2Out,
                    command,
                    out int can2Out))
            {
                ImportCanOut(statement, LogicNodeKind.Can2Out, can2Out);
                return;
            }

            if (ExtraNodeCatalog.TryParseNodeName(
                    LogicNodeKind.Peak,
                    command,
                    out int peak))
            {
                ImportPeak(statement, peak);
                return;
            }

            if (ExtraNodeCatalog.TryParseNodeName(
                    LogicNodeKind.Math,
                    command,
                    out int math))
            {
                ImportMath(statement, math);
                return;
            }

            if (ExtraNodeCatalog.TryParseNodeName(
                    LogicNodeKind.Memory,
                    command,
                    out int memory))
            {
                ImportMemory(statement, memory);
                return;
            }

            if (ExtraNodeCatalog.TryParseNodeName(
                    LogicNodeKind.Led,
                    command,
                    out int led))
            {
                ImportLed(statement, led);
                return;
            }

            if (command.Equals("TV_SETUP", System.StringComparison.OrdinalIgnoreCase))
            {
                ImportTvSetup(statement);
                return;
            }

            Warn(statement, $"Логическая команда {command} пока не импортируется.");
        }

        private void ImportWifi(ScrStatement statement)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == LogicNodeKind.Wifi);

            if (node is null)
                node = AddNode(LogicNodeKind.Wifi, statement);
            else
                Warn(statement, "Повторный WIFI_SETUP: используется первый.");

            foreach (var definition in WifiCatalog.Fields)
            {
                string? value = Field(statement, definition.Key);
                if (value is null)
                    continue;

                var field = node.Fields.FirstOrDefault(item =>
                    item.Key == definition.Key);

                if (field is not null)
                    field.Value = value.Trim();
            }

            WifiCatalog.EnsureFields(node);
        }

        private void ImportLoggerSetup(ScrStatement statement)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == LogicNodeKind.LoggerSetup);

            if (node is null)
                node = AddNode(LogicNodeKind.LoggerSetup, statement);
            else
                Warn(statement, "Повторный LOGGER_SETUP: используется первый.");

            string? enable = Field(statement, "ENABLE");
            if (string.IsNullOrWhiteSpace(enable))
            {
                Warn(statement, "LOGGER_SETUP без ENABLE.");
                return;
            }

            _pending.Add(new PendingConnection(
                node,
                LogicState.EnablePortId,
                enable,
                statement));
        }

        private void ImportLoggerItem(ScrStatement statement)
        {
            var node = AddNode(LogicNodeKind.LoggerItem, statement);

            foreach (var key in new[]
                     {
                         LoggerCatalog.NameKey,
                         LoggerCatalog.UnitKey,
                         LoggerCatalog.RateKey,
                         LoggerCatalog.DataTypeKey,
                         LoggerCatalog.DecimalKey,
                         LoggerCatalog.MinKey,
                         LoggerCatalog.MaxKey
                     })
            {
                string? value = Field(statement, key);
                if (value is null)
                    continue;

                var field = node.Fields.FirstOrDefault(item => item.Key == key);
                if (field is null)
                    continue;

                if (!_logic.TrySetLoggerField(node, field, value, out string error))
                    Warn(statement, error);
            }

            string? input = Field(statement, "INPUT");
            if (string.IsNullOrWhiteSpace(input))
            {
                Warn(statement, "LOGGER_ITEM без INPUT.");
                return;
            }

            _pending.Add(new PendingConnection(
                node,
                LogicState.InputPortId,
                input,
                statement));
        }

        private void ImportDash(ScrStatement statement, string signal)
        {
            if (!DashSignalCatalog.IsKnown(signal))
            {
                Warn(statement, $"Неизвестная DASH-переменная {signal}.");
                return;
            }

            string normalized = DashSignalCatalog.Normalize(signal);
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == LogicNodeKind.Dash &&
                LogicState.GetDashSignal(item) == normalized);

            if (node is null)
            {
                node = AddNode(LogicNodeKind.Dash, statement);
                _logic.SetDashSignal(node, normalized);
            }
            else
            {
                Warn(statement, $"Повторное назначение {normalized}: используется первое.");
            }

            string input = (statement.Value ?? "").Trim();
            if (input.Length == 0)
            {
                Warn(statement, $"{normalized} без источника.");
                return;
            }

            _pending.Add(new PendingConnection(
                node,
                LogicState.InputPortId,
                input,
                statement));
        }

        private void ImportCan(
            ScrStatement statement,
            LogicNodeKind kind,
            int channel)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == kind &&
                LogicState.GetCanChannel(item) == channel);

            if (node is null)
            {
                node = AddNode(kind, statement);
                var channelField = node.Fields.FirstOrDefault(field =>
                    field.Key == CanChannelCatalog.ChannelKey);
                string channelError = "";

                if (channelField is null ||
                    !_logic.TrySetCanField(
                        node,
                        channelField,
                        channel.ToString(CultureInfo.InvariantCulture),
                        out channelError))
                {
                    Warn(statement, channelError);
                    return;
                }
            }

            bool advanced = statement.Fields.Any(field =>
                CanChannelCatalog.IsAdvancedField(field.Key));
            var advancedField = node.Fields.FirstOrDefault(field =>
                field.Key == CanChannelCatalog.AdvancedKey);
            if (advanced && advancedField is not null)
                _logic.TrySetCanField(node, advancedField, "1", out _);

            foreach (var field in statement.Fields.Where(field =>
                         !field.IsBare &&
                         !string.Equals(field.Key, CanChannelCatalog.ChannelKey, StringComparison.OrdinalIgnoreCase)))
            {
                var nodeField = node.Fields.FirstOrDefault(item =>
                    string.Equals(item.Key, field.Key, StringComparison.OrdinalIgnoreCase));

                if (nodeField is null)
                {
                    Warn(statement, $"Неизвестное поле CAN: {field.Key}.");
                    continue;
                }

                if (!_logic.TrySetCanField(node, nodeField, field.Value, out string error))
                    Warn(statement, error);
            }
        }

        private void ImportAxis(ScrStatement statement, int number)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == LogicNodeKind.Axis &&
                LogicState.GetAxisNumber(item) == number);

            if (node is null)
            {
                node = AddNode(LogicNodeKind.Axis, statement);
                var numberField = node.Fields.FirstOrDefault(field =>
                    field.Key == AxisCatalog.NumberKey);
                string error = "";

                if (numberField is null ||
                    !_logic.TrySetAxisField(
                        node,
                        numberField,
                        number.ToString(CultureInfo.InvariantCulture),
                        out error))
                {
                    Warn(statement, error);
                    return;
                }
            }

            string values = string.Join(
                "|",
                statement.Fields.Where(field => field.IsBare)
                    .Select(field => field.Value));

            if (values.Length == 0)
                values = statement.Value ?? "";

            var valuesField = node.Fields.FirstOrDefault(field =>
                field.Key == AxisCatalog.ValuesKey);
            string valuesError = "";

            if (valuesField is null ||
                !_logic.TrySetAxisField(node, valuesField, values, out valuesError))
            {
                Warn(statement, valuesError);
            }
        }

        private void ImportConvert(ScrStatement statement, int number)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == LogicNodeKind.Convert &&
                LogicState.GetConvertNumber(item) == number);

            if (node is null)
            {
                node = AddNode(LogicNodeKind.Convert, statement);
                var numberField = node.Fields.FirstOrDefault(field =>
                    field.Key == ConvertCatalog.NumberKey);
                string error = "";

                if (numberField is null ||
                    !_logic.TrySetConvertField(
                        node,
                        numberField,
                        number.ToString(CultureInfo.InvariantCulture),
                        out error))
                {
                    Warn(statement, error);
                    return;
                }
            }

            AddFieldConnection(statement, node, LogicState.InputPortId, "INPUT");
            AddFieldConnection(
                statement,
                node,
                LogicState.AxisXPortId,
                "AXIS_X",
                isAxisReference: true);
            AddFieldConnection(
                statement,
                node,
                LogicState.AxisYPortId,
                "AXIS_Y",
                isAxisReference: true);
        }

        private void ImportCompare(ScrStatement statement, int number)
        {
            var node = GetOrCreateGate(LogicNodeKind.Compare, number, statement);
            var bare = BareValues(statement).ToList();
            string expression = bare.FirstOrDefault() ?? (statement.Value ?? "").Trim();

            int operatorIndex = FindComparisonOperator(expression);
            if (operatorIndex <= 0 || operatorIndex >= expression.Length - 1)
            {
                Warn(statement, "COMPARE без корректного сравнения.");
                return;
            }

            string left = expression[..operatorIndex].Trim();
            string right = expression[(operatorIndex + 1)..].Trim();
            string op = expression[operatorIndex].ToString();

            SetGateField(node, GateCatalog.OperatorKey, op, statement);

            if (bare.Count > 1)
                SetGateField(node, GateCatalog.DecimalsKey, bare[1], statement);

            if (GateCatalog.TryParseValue(left, out _))
                SetGateField(node, GateCatalog.LeftValueKey, left, statement);
            else
                AddConnection(statement, node, LogicState.LeftPortId, left);

            if (GateCatalog.TryParseValue(right, out _))
                SetGateField(node, GateCatalog.RightValueKey, right, statement);
            else
                AddConnection(statement, node, LogicState.RightPortId, right);
        }

        private void ImportMultiGate(
            ScrStatement statement,
            LogicNodeKind kind,
            int number)
        {
            var node = GetOrCreateGate(kind, number, statement);
            var inputs = BareValues(statement).ToList();

            if (inputs.Count < GateCatalog.MinInputs)
            {
                Warn(statement, $"{kind} содержит меньше {GateCatalog.MinInputs} входов.");
                return;
            }

            SetGateField(
                node,
                GateCatalog.InputCountKey,
                Math.Min(inputs.Count, GateCatalog.MaxInputs).ToString(
                    CultureInfo.InvariantCulture),
                statement);

            for (int index = 0; index < inputs.Count; index++)
            {
                if (index >= GateCatalog.MaxInputs)
                    break;

                AddConnection(
                    statement,
                    node,
                    LogicState.GetGateInputPortId(index + 1),
                    inputs[index]);
            }
        }

        private void ImportNot(ScrStatement statement, int number)
        {
            var node = GetOrCreateGate(LogicNodeKind.Not, number, statement);
            string input = BareValues(statement).FirstOrDefault() ??
                           (statement.Value ?? "").Trim();

            if (input.Length == 0)
            {
                Warn(statement, "NOT без входа.");
                return;
            }

            AddConnection(statement, node, LogicState.InputPortId, input);
        }

        private void ImportCheckBit(ScrStatement statement, int number)
        {
            var node = GetOrCreateGate(LogicNodeKind.CheckBit, number, statement);
            string? bit = Field(statement, "BIT");

            if (!string.IsNullOrWhiteSpace(bit))
                SetGateField(node, GateCatalog.BitKey, bit, statement);

            AddFieldConnection(
                statement,
                node,
                LogicState.InputPortId,
                "INPUT");
        }

        private void ImportTimer(ScrStatement statement, int number)
        {
            var node = GetOrCreateNumberedNode(
                LogicNodeKind.Timer,
                number,
                statement);

            SetTimerFieldIfPresent(statement, node, TimerCatalog.HighKey, "HI");
            SetTimerFieldIfPresent(statement, node, TimerCatalog.LowKey, "LO");

            AddFieldConnection(
                statement,
                node,
                LogicState.EnablePortId,
                "ENABLE");
        }

        private void ImportCounter(ScrStatement statement, int number)
        {
            var node = GetOrCreateNumberedNode(
                LogicNodeKind.Counter,
                number,
                statement);

            SetCounterFieldIfPresent(statement, node, CounterCatalog.DefaultKey, "DEF");
            SetCounterFieldIfPresent(statement, node, CounterCatalog.MinKey, "MIN");
            SetCounterFieldIfPresent(statement, node, CounterCatalog.MaxKey, "MAX");
            SetCounterFieldIfPresent(statement, node, CounterCatalog.TypeKey, "TYPE");
            SetCounterFieldIfPresent(statement, node, CounterCatalog.RememberKey, "REMEMBER");

            AddRequiredConnection(
                statement,
                node,
                LogicState.UpPortId,
                "UP");

            AddOptionalConnection(
                statement,
                node,
                LogicState.DownPortId,
                "DOWN_F",
                "DOWN");

            AddOptionalConnection(
                statement,
                node,
                LogicState.ResetPortId,
                "RESET_F",
                "RESET");
        }

        private LogicNode GetOrCreateNumberedNode(
            LogicNodeKind kind,
            int number,
            ScrStatement statement)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == kind &&
                GetNumberedNodeNumber(item) == number);

            if (node is not null)
                return node;

            node = AddNode(kind, statement);
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == NumberKeyFor(kind));

            if (field is null)
                return node;

            string value = number.ToString(CultureInfo.InvariantCulture);
            string error = "";

            bool applied = kind == LogicNodeKind.Timer
                ? _logic.TrySetTimerField(node, field, value, out error)
                : _logic.TrySetCounterField(node, field, value, out error);

            if (!applied && error.Length > 0)
                Warn(statement, error);

            return node;
        }

        private static int GetNumberedNodeNumber(LogicNode node) =>
            node.Kind == LogicNodeKind.Timer
                ? LogicState.GetTimerNumber(node)
                : LogicState.GetCounterNumber(node);

        private static string NumberKeyFor(LogicNodeKind kind) =>
            kind == LogicNodeKind.Timer
                ? TimerCatalog.NumberKey
                : CounterCatalog.NumberKey;

        private void SetTimerFieldIfPresent(
            ScrStatement statement,
            LogicNode node,
            string key,
            string fieldName)
        {
            string? value = Field(statement, fieldName);
            if (string.IsNullOrWhiteSpace(value))
                return;

            var field = node.Fields.FirstOrDefault(item => item.Key == key);
            string error = "";

            if (field is null || !_logic.TrySetTimerField(node, field, value, out error))
            {
                Warn(statement, string.IsNullOrWhiteSpace(error)
                    ? $"Поле {fieldName} не найдено."
                    : error);
            }
        }

        private void SetCounterFieldIfPresent(
            ScrStatement statement,
            LogicNode node,
            string key,
            string fieldName)
        {
            string? value = Field(statement, fieldName);
            if (string.IsNullOrWhiteSpace(value))
                return;

            var field = node.Fields.FirstOrDefault(item => item.Key == key);
            string error = "";

            if (field is null || !_logic.TrySetCounterField(node, field, value, out error))
            {
                Warn(statement, string.IsNullOrWhiteSpace(error)
                    ? $"Поле {fieldName} не найдено."
                    : error);
            }
        }

        private void AddRequiredConnection(
            ScrStatement statement,
            LogicNode node,
            string portId,
            string fieldName)
        {
            string? value = Field(statement, fieldName);

            if (string.IsNullOrWhiteSpace(value) ||
                string.Equals(value.Trim(), "NULL", StringComparison.OrdinalIgnoreCase))
            {
                Warn(statement, $"{node.Title} без {fieldName}.");
                return;
            }

            AddConnection(statement, node, portId, value);
        }

        private void AddOptionalConnection(
            ScrStatement statement,
            LogicNode node,
            string portId,
            params string[] fieldNames)
        {
            foreach (string fieldName in fieldNames)
            {
                string? value = Field(statement, fieldName);
                if (string.IsNullOrWhiteSpace(value))
                    continue;

                if (string.Equals(value.Trim(), "NULL", StringComparison.OrdinalIgnoreCase))
                    return;

                AddConnection(statement, node, portId, value);
                return;
            }
        }

        private LogicNode GetOrCreateGate(
            LogicNodeKind kind,
            int number,
            ScrStatement statement)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == kind &&
                LogicState.GetGateNumber(item) == number);

            if (node is not null)
                return node;

            node = AddNode(kind, statement);
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.NumberKey);

            if (field is not null)
            {
                string value = number.ToString(CultureInfo.InvariantCulture);
                _logic.TrySetGateField(node, field, value, out _);
            }

            return node;
        }

        private void SetGateField(
            LogicNode node,
            string key,
            string value,
            ScrStatement statement)
        {
            var field = node.Fields.FirstOrDefault(item => item.Key == key);
            string error = "";

            if (field is null ||
                !_logic.TrySetGateField(node, field, value, out error))
            {
                Warn(statement, string.IsNullOrWhiteSpace(error)
                    ? $"Поле {key} не найдено."
                    : error);
            }
        }

        private void AddFieldConnection(
            ScrStatement statement,
            LogicNode node,
            string portId,
            string key,
            bool isAxisReference = false)
        {
            string? value = Field(statement, key);
            if (string.IsNullOrWhiteSpace(value))
            {
                Warn(statement, $"Не указано поле {key}.");
                return;
            }

            if (isAxisReference)
                value = NormalizeAxisReference(value);

            AddConnection(statement, node, portId, value);
        }

        private static string NormalizeAxisReference(string value)
        {
            string trimmed = value.Trim();

            if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                return AxisCatalog.FormatNodeName(number);

            return trimmed;
        }

        private void AddConnection(
            ScrStatement statement,
            LogicNode node,
            string portId,
            string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return;

            _pending.Add(new PendingConnection(node, portId, expression, statement));
        }

        private void ApplyConnections()
        {
            foreach (var pending in _pending)
            {
                var source = _logic.EnsureSourceNodeForExpression(
                    pending.Expression,
                    NextX(),
                    NextY());

                if (source is null)
                {
                    Warn(pending.Statement,
                        $"Не удалось найти источник {pending.Expression}.");
                    continue;
                }

                var targetPort = pending.Target.Inputs.FirstOrDefault(port =>
                    port.Id == pending.PortId);
                var sourcePort = source.Outputs.FirstOrDefault();

                if (targetPort is null || sourcePort is null)
                {
                    Warn(pending.Statement,
                        $"Не удалось подключить {pending.Expression}.");
                    continue;
                }

                if (!LogicState.CanConnect(
                        sourcePort.ValueType,
                        targetPort.ValueType))
                {
                    Warn(pending.Statement,
                        $"Несовместимые типы: {pending.Expression} → " +
                        $"{pending.Target.Title}.{targetPort.Name}.");
                    continue;
                }

                // Один выход в редакторе подключается к одному входу.
                // Для импорта повторное использование сигнала получает
                // отдельный экземпляр-копию с теми же настройками.
                if (_logic.Connections.Any(connection =>
                        connection.SourceNodeId == source.Id))
                {
                    var copy = _logic.DuplicateNode(source);
                    if (copy is not null)
                    {
                        source = copy;
                        sourcePort = source.Outputs.FirstOrDefault();
                        if (sourcePort is null)
                            continue;
                    }
                }

                _logic.Connect(source, sourcePort, pending.Target, targetPort);
            }
        }

        private LogicNode AddNode(LogicNodeKind kind, ScrStatement statement)
        {
            var node = _logic.AddInputNode(kind, NextX(), NextY());
            _nodeIndex++;

            if (!string.IsNullOrWhiteSpace(statement.TrailingComment))
                node.DisplayName = statement.TrailingComment.Trim();

            return node;
        }

        private double NextX() => 60 + (_nodeIndex % 6) * 220;

        private double NextY() => 60 + (_nodeIndex / 6) * 110;

        private static string? Field(ScrStatement statement, string key) =>
            statement.GetFieldValue(key);

        private static IEnumerable<string> BareValues(ScrStatement statement) =>
            statement.Fields
                .Where(field => field.IsBare)
                .Select(field => field.Value);

        private static int FindComparisonOperator(string expression)
        {
            for (int index = 0; index < expression.Length; index++)
            {
                if (expression[index] is '>' or '<' or '=')
                    return index;
            }

            return -1;
        }

        private static bool TryParseCan(
            string command,
            LogicNodeKind kind,
            out int channel) =>
            CanChannelCatalog.TryParseNodeName(command, kind, out channel);

        private void Warn(ScrStatement statement, string message)
        {
            _diagnostics.Add(new ScrDiagnostic
            {
                LineNumber = statement.LineNumber,
                Message = message,
                SourceLine = statement.RawLine,
                IsError = false
            });
        }

        private sealed record PendingConnection(
            LogicNode Target,
            string PortId,
            string Expression,
            ScrStatement Statement);
    }
}
