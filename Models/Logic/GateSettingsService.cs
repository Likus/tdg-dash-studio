// ============================================================================
// GateSettingsService.cs
// ============================================================================
// Настройки логических шлюзов COMPARE/AND/OR/NOT/CHECK_BIT и логгера.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Проверка, сохранение и разрешение привязок логических нод.
    /// </summary>
    internal sealed class GateSettingsService
    {
        private readonly LogicState _owner;

        public GateSettingsService(LogicState owner)
        {
            _owner = owner;
        }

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

        public static int GetCheckBitBit(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.BitKey);

            return GateCatalog.TryParseBit(field?.Value, out int bit)
                ? bit
                : GateCatalog.DefaultBit;
        }

        public static int GetGateInputCount(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.InputCountKey);

            return GateCatalog.TryParseInputCount(field?.Value, out int count)
                ? count
                : GateCatalog.DefaultInputCount;
        }

        public int CountGateInstances(LogicNodeKind kind, int number) =>
            _owner.Nodes.Count(node =>
                node.Kind == kind &&
                GetGateNumber(node) == number);

        public int NextFreeGateNumber(LogicNodeKind kind)
        {
            var used = _owner.Nodes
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

                var existing = _owner.Nodes
                    .Where(other =>
                        other.Id != node.Id &&
                        other.Kind == node.Kind &&
                        GetGateNumber(other) == number)
                    .OrderByDescending(other => GetGateBinding(other).IsComplete)
                    .FirstOrDefault();

                if (GetGateNumber(node) != number)
                    _owner.ConnectionService.DetachInputsForGroupChange(node);

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                node.Title = GateCatalog.FormatNodeName(node.Kind, number);

                if (existing is not null)
                    CopyGateSettings(existing, node);

                _owner.NotifyChanged();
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
                    _owner.NotifyChanged();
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
                    _owner.NotifyChanged();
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
                    _owner.NotifyChanged();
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
                _owner.NotifyChanged();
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

                foreach (var other in _owner.Nodes.Where(other =>
                             other.Kind == node.Kind &&
                             GetGateNumber(other) == number))
                {
                    ApplyGateInputCount(other, count);
                }

                _owner.NotifyChanged();
                return true;
            }

            error = "Неизвестное поле логической ноды.";
            return false;
        }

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
                LogicNodeFactory.UpdateLoggerItemTitle(node);
                _owner.NotifyChanged();
                return true;
            }

            if (field.Key == LoggerCatalog.UnitKey)
            {
                field.Value = (value ?? "").Trim();
                _owner.NotifyChanged();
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
                _owner.NotifyChanged();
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
                _owner.NotifyChanged();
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
                _owner.NotifyChanged();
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
                _owner.NotifyChanged();
                return true;
            }

            error = "Неизвестное поле параметра логгера.";
            return false;
        }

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
            var leftSource = _owner.ConnectionService.GetConnectionSource(
                node.Id,
                LogicState.LeftPortId);
            var rightSource = _owner.ConnectionService.GetConnectionSource(
                node.Id,
                LogicState.RightPortId);

            string left = leftSource is not null
                ? LogicState.GetSourceExpression(leftSource)
                : GetGateNumberField(node, GateCatalog.LeftValueKey,
                    GateCatalog.DefaultLeftValue);

            string right = rightSource is not null
                ? LogicState.GetSourceExpression(rightSource)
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
                var source = _owner.ConnectionService.GetConnectionSource(
                    node.Id,
                    port.Id);
                if (source is not null)
                    inputs.Add(LogicState.GetSourceExpression(source));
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

        private GateBinding GetCheckBitBinding(LogicNode node)
        {
            var bitField = node.Fields.FirstOrDefault(field =>
                field.Key == GateCatalog.BitKey);
            bool hasBit = GateCatalog.TryParseBit(bitField?.Value, out int bit);
            int effectiveBit = hasBit ? bit : GateCatalog.DefaultBit;

            var source = _owner.ConnectionService.GetConnectionSource(
                node.Id,
                LogicState.InputPortId);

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
            binding.Inputs.Add(LogicState.GetSourceExpression(source));
            return binding;
        }

        private GateBinding GetNotBinding(LogicNode node)
        {
            var source = _owner.ConnectionService.GetConnectionSource(
                node.Id,
                LogicState.InputPortId);

            if (source is null)
            {
                return new GateBinding
                {
                    Error = "INPUT не подключён."
                };
            }

            var binding = new GateBinding();
            binding.Inputs.Add(LogicState.GetSourceExpression(source));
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

                foreach (var other in _owner.Nodes
                             .Where(other =>
                                 other.Kind == target.Kind &&
                                 GetGateNumber(other) == number)
                             .ToList())
                {
                    ApplyGateInputCount(other, count);
                }
            }
        }

        private void SyncGateField(LogicNode node, string key, string value)
        {
            int number = GetGateNumber(node);

            foreach (var other in _owner.Nodes.Where(other =>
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

        private void ApplyGateInputCount(LogicNode node, int count)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == GateCatalog.InputCountKey);

            if (field is not null)
                field.Value = count.ToString(CultureInfo.InvariantCulture);

            LogicNodeFactory.EnsureAndOrPorts(_owner, node, count);
        }
    }
}
