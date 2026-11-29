// ============================================================================
// LogicNodeFactory.Gates.cs
// ============================================================================
// Создание логических шлюзов, TIM и COUNTER.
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
    internal static partial class LogicNodeFactory
    {
        // --------------------------------------------------------------------
        // Логические шлюзы
        // --------------------------------------------------------------------

        internal static LogicNode CreateGateNode(
            LogicState owner,
            LogicNodeKind kind,
            double x,
            double y)
        {
            int number = owner.NextFreeGateNumber(kind);

            var node = new LogicNode
            {
                Kind = kind,
                Title = GateCatalog.FormatNodeName(kind, number),
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureGateFields(node, number);
            EnsureGatePorts(owner, node);
            return node;
        }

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

        private static void EnsureGatePorts(LogicState owner, LogicNode node)
        {
            switch (node.Kind)
            {
                case LogicNodeKind.Compare:
                    EnsureComparePorts(node);
                    break;
                case LogicNodeKind.And:
                case LogicNodeKind.Or:
                    EnsureAndOrPorts(owner, node, LogicState.GetGateInputCount(node));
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
                Id = LogicState.LeftPortId,
                Name = "LEFT",
                ValueType = LogicValueType.Numeric
            });
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.RightPortId,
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
                Id = LogicState.InputPortId,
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
                Id = LogicState.InputPortId,
                Name = "INPUT",
                ValueType = LogicValueType.Numeric
            });

            EnsureLogicalOutput(node);
        }

        internal static void EnsureAndOrPorts(
            LogicState owner,
            LogicNode node,
            int count)
        {
            count = Math.Clamp(
                count,
                GateCatalog.MinInputs,
                GateCatalog.MaxInputs);

            var allowed = Enumerable.Range(1, count)
                .Select(LogicState.GetGateInputPortId)
                .ToHashSet();

            var groupIds = owner.GetSharedGroupIds(node);

            var invalid = owner.Connections
                .Where(connection =>
                    groupIds.Contains(connection.TargetNodeId) &&
                    !allowed.Contains(connection.TargetPortId))
                .ToList();

            foreach (var connection in invalid)
                owner.Connections.Remove(connection);

            node.Inputs.Clear();

            for (int index = 1; index <= count; index++)
            {
                node.Inputs.Add(new LogicPort
                {
                    Id = LogicState.GetGateInputPortId(index),
                    Name = $"IN{index}",
                    ValueType = LogicValueType.Logical
                });
            }

            EnsureLogicalOutput(node);
        }

        private static void NormalizeGateNode(LogicState owner, LogicNode node)
        {
            int number = LogicState.GetGateNumber(node);
            node.Title = GateCatalog.FormatNodeName(node.Kind, number);
            EnsureGateFields(node, number);
            EnsureGatePorts(owner, node);
        }

        // --------------------------------------------------------------------
        // TIM и COUNTER
        // --------------------------------------------------------------------

        internal static LogicNode CreateTimerNode(
            LogicState owner,
            double x,
            double y)
        {
            int number = owner.NextFreeTimerNumber();

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Timer,
                Title = TimerCatalog.FormatNodeName(number),
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureTimerFields(node, number);
            EnsureTimerPorts(node);
            return node;
        }

        private static void EnsureTimerFields(LogicNode node, int number)
        {
            var fields = new List<LogicField>();

            var numberField = GetOrCreateTimerField(
                node,
                TimerCatalog.NumberKey,
                "Номер",
                LogicFieldType.Number);
            numberField.Value = number.ToString(CultureInfo.InvariantCulture);
            fields.Add(numberField);

            fields.Add(EnsureTimerDurationField(
                node,
                TimerCatalog.HighKey,
                "HI, мс или R",
                TimerCatalog.DefaultHigh));

            fields.Add(EnsureTimerDurationField(
                node,
                TimerCatalog.LowKey,
                "LO, мс или R",
                TimerCatalog.DefaultLow));

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        private static LogicField EnsureTimerDurationField(
            LogicNode node,
            string key,
            string label,
            string fallback)
        {
            var field = GetOrCreateTimerField(
                node,
                key,
                label,
                LogicFieldType.Text);

            field.Value = TimerCatalog.TryNormalizeDuration(
                field.Value,
                out string normalized)
                ? normalized
                : fallback;

            return field;
        }

        private static LogicField GetOrCreateTimerField(
            LogicNode node,
            string key,
            string label,
            LogicFieldType fieldType)
        {
            var field = node.Fields.Find(item => item.Key == key) ?? new LogicField
            {
                Key = key
            };

            field.Label = label;
            field.FieldType = fieldType;
            return field;
        }

        private static void EnsureTimerPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.EnablePortId,
                Name = "ENABLE",
                ValueType = LogicValueType.Logical
            });

            EnsureLogicalOutput(node);
        }

        internal static LogicNode CreateCounterNode(
            LogicState owner,
            double x,
            double y)
        {
            int number = owner.NextFreeCounterNumber();

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Counter,
                Title = CounterCatalog.FormatNodeName(number),
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureCounterFields(node, number);
            EnsureCounterPorts(node);
            return node;
        }

        private static void EnsureCounterFields(LogicNode node, int number)
        {
            var fields = new List<LogicField>();

            var numberField = GetOrCreateTimerField(
                node,
                CounterCatalog.NumberKey,
                "Номер",
                LogicFieldType.Number);
            numberField.Value = number.ToString(CultureInfo.InvariantCulture);
            fields.Add(numberField);

            fields.Add(EnsureCounterIntField(
                node,
                CounterCatalog.DefaultKey,
                "Начальное значение",
                CounterCatalog.DefaultValue));

            fields.Add(EnsureCounterIntField(
                node,
                CounterCatalog.MinKey,
                "Минимум",
                CounterCatalog.DefaultMin));

            fields.Add(EnsureCounterIntField(
                node,
                CounterCatalog.MaxKey,
                "Максимум",
                CounterCatalog.DefaultMax));

            var typeField = GetOrCreateTimerField(
                node,
                CounterCatalog.TypeKey,
                "Тип",
                LogicFieldType.Enum);
            typeField.Options = CounterCatalog.Types.ToList();
            typeField.Value = CounterCatalog.TryNormalizeType(
                typeField.Value,
                out string normalizedType)
                ? normalizedType
                : CounterCatalog.DefaultType;
            fields.Add(typeField);

            var rememberField = GetOrCreateTimerField(
                node,
                CounterCatalog.RememberKey,
                "Запоминать значение",
                LogicFieldType.Boolean);
            rememberField.BoolValue = CounterCatalog.GetRemember(node);
            fields.Add(rememberField);

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        private static LogicField EnsureCounterIntField(
            LogicNode node,
            string key,
            string label,
            int fallback)
        {
            var field = GetOrCreateTimerField(
                node,
                key,
                label,
                LogicFieldType.Number);

            field.Value = CounterCatalog.TryParseInt(field.Value, out int value)
                ? value.ToString(CultureInfo.InvariantCulture)
                : fallback.ToString(CultureInfo.InvariantCulture);

            return field;
        }

        private static void EnsureCounterPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.UpPortId,
                Name = "UP",
                ValueType = LogicValueType.Logical
            });
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.DownPortId,
                Name = "DOWN",
                ValueType = LogicValueType.Logical
            });
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.ResetPortId,
                Name = "RESET",
                ValueType = LogicValueType.Logical
            });

            EnsureReadOnlyNumericOutput(node);
        }
    }
}
