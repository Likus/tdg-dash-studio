// ============================================================================
// CanAxisConvertSettingsService.cs
// ============================================================================
// Настройки CAN-каналов, таблиц AXIS и преобразования CONVERT.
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
    /// Номера, проверка и сохранение полей CAN/AXIS/CONVERT.
    /// </summary>
    internal sealed class CanAxisConvertSettingsService
    {
        private readonly LogicState _owner;

        public CanAxisConvertSettingsService(LogicState owner)
        {
            _owner = owner;
        }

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

        public static bool IsCanAdvanced(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == CanChannelCatalog.AdvancedKey);

            return field?.BoolValue == true;
        }

        public int CountCanChannelInstances(LogicNodeKind kind, int channel) =>
            _owner.Nodes.Count(node =>
                node.Kind == kind &&
                GetCanChannel(node) == channel);

        public int NextFreeCanChannel(LogicNodeKind kind)
        {
            var used = _owner.Nodes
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

                var existing = _owner.Nodes.FirstOrDefault(other =>
                    other.Id != node.Id &&
                    other.Kind == node.Kind &&
                    GetCanChannel(other) == channel);

                field.Value = channel.ToString(CultureInfo.InvariantCulture);
                node.Title = CanChannelCatalog.FormatNodeName(node.Kind, channel);

                if (existing is not null)
                    CopyCanSettings(existing, node);

                _owner.NotifyChanged();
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
            _owner.NotifyChanged();
            return true;
        }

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

        private void CopyCanFieldToSharedNodes(
            LogicNode node,
            string key,
            string value)
        {
            int channel = GetCanChannel(node);

            foreach (var other in _owner.Nodes.Where(other =>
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

        public static string GetAxisValues(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == AxisCatalog.ValuesKey);

            return field?.Value ?? AxisCatalog.DefaultValues;
        }

        public int CountAxisInstances(int number) =>
            _owner.Nodes.Count(node =>
                node.Kind == LogicNodeKind.Axis &&
                GetAxisNumber(node) == number);

        public int NextFreeAxisNumber()
        {
            var used = _owner.Nodes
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

                var existing = _owner.Nodes.FirstOrDefault(other =>
                    other.Id != node.Id &&
                    other.Kind == LogicNodeKind.Axis &&
                    GetAxisNumber(other) == number);

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                node.Title = AxisCatalog.FormatNodeName(number);

                if (existing is not null)
                    CopyAxisSettings(existing, node);

                _owner.NotifyChanged();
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
                _owner.NotifyChanged();
                return true;
            }

            error = "Неизвестное поле AXIS.";
            return false;
        }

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

        private void CopyAxisValuesToSharedNodes(LogicNode node, string values)
        {
            int number = GetAxisNumber(node);

            foreach (var other in _owner.Nodes.Where(other =>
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

        public static bool HaveSameAxisSettings(LogicNode left, LogicNode right) =>
            string.Equals(
                GetAxisValues(left),
                GetAxisValues(right),
                StringComparison.Ordinal);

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

        public int CountConvertInstances(int number) =>
            _owner.Nodes.Count(node =>
                node.Kind == LogicNodeKind.Convert &&
                GetConvertNumber(node) == number);

        public int NextFreeConvertNumber()
        {
            var used = _owner.Nodes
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
                _owner.ConnectionService.DetachInputsForGroupChange(node);

            actualField.Value = number.ToString(CultureInfo.InvariantCulture);
            node.Title = ConvertCatalog.FormatNodeName(number);
            _owner.NotifyChanged();
            return true;
        }

        public ConvertBinding GetConvertBinding(LogicNode node)
        {
            if (node.Kind != LogicNodeKind.Convert)
            {
                return new ConvertBinding
                {
                    Error = "Нода не является CONVERT."
                };
            }

            var inputSource = _owner.ConnectionService.GetConnectionSource(
                node.Id,
                LogicState.InputPortId);
            var axisXSource = _owner.ConnectionService.GetConnectionSource(
                node.Id,
                LogicState.AxisXPortId);
            var axisYSource = _owner.ConnectionService.GetConnectionSource(
                node.Id,
                LogicState.AxisYPortId);

            string? inputExpression = inputSource is null
                ? null
                : LogicState.GetSourceExpression(inputSource);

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
    }
}
