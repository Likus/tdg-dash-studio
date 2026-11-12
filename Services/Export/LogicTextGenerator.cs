// ============================================================================
// LogicTextGenerator.cs
// ============================================================================
// Генерация нативного текста логики для блока после GREND;.
// Генерируются назначения DASH_*, строки CAN, AXIS, CONVERT,
// COMPARE, AND/OR/NOT и CHECK_BIT. Строки TIM и COUNTER появятся
// вместе с этими нодами.
// 
// Автор: Likus
// 12.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Services.Export
{
    /// <summary>
    /// Собирает строки логики и отладочный текст графа.
    /// </summary>
    public static class LogicTextGenerator
    {
        /// <summary>
        /// Строки, которые вставляются в scr.txt после GREND;.
        /// Входные ноды HI/LO/ADC не генерируют строк: на них ссылаются
        /// поля ENABLE и INPUT команд элементов.
        /// </summary>
        public static IReadOnlyList<string> Generate(LogicState logic)
        {
            if (logic is null)
                return Array.Empty<string>();

            var lines = new List<string>();

            foreach (var signal in logic.Nodes
                         .Where(node => node.Kind == LogicNodeKind.Dash)
                         .Select(LogicState.GetDashSignal)
                         .Distinct()
                         .OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
            {
                string? expression = logic.GetDashWriterExpression(signal);
                if (expression is not null)
                    lines.Add($"{signal}={expression};");
            }

            var exportedCanChannels = new HashSet<(LogicNodeKind, int)>();
            var exportedAxes = new HashSet<int>();
            var exportedConverts = new HashSet<int>();
            var exportedGates = new HashSet<(LogicNodeKind, int)>();

            foreach (var node in logic.Nodes
                         .Where(node => !node.IsFixed)
                         .Where(node => !LogicState.IsInputSource(node))
                         .Where(node => node.Kind != LogicNodeKind.Dash)
                         .OrderBy(node => node.Kind)
                         .ThenBy(node => CanChannelCatalog.IsCanKind(node.Kind)
                             ? LogicState.GetCanChannel(node)
                             : 0)
                         .ThenBy(node => node.Kind == LogicNodeKind.Axis
                             ? LogicState.GetAxisNumber(node)
                             : 0)
                         .ThenBy(node => node.Kind == LogicNodeKind.Convert
                             ? LogicState.GetConvertNumber(node)
                             : 0)
                         .ThenBy(node => GateCatalog.IsGateKind(node.Kind)
                             ? LogicState.GetGateNumber(node)
                             : 0)
                         .ThenBy(node => node.Title, StringComparer.OrdinalIgnoreCase))
            {
                if (CanChannelCatalog.IsCanKind(node.Kind) &&
                    !exportedCanChannels.Add(
                        (node.Kind, LogicState.GetCanChannel(node))))
                {
                    continue;
                }

                if (node.Kind == LogicNodeKind.Axis &&
                    !exportedAxes.Add(LogicState.GetAxisNumber(node)))
                {
                    continue;
                }

                if (node.Kind == LogicNodeKind.Convert)
                {
                    int number = LogicState.GetConvertNumber(node);
                    if (exportedConverts.Contains(number))
                        continue;

                    string? convertLine = BuildConvertLine(logic, node);
                    if (convertLine is null)
                        continue;

                    exportedConverts.Add(number);
                    lines.Add(convertLine);
                    continue;
                }

                if (GateCatalog.IsGateKind(node.Kind))
                {
                    var key = (node.Kind, LogicState.GetGateNumber(node));
                    if (exportedGates.Contains(key))
                        continue;

                    string? gateLine = BuildGateLine(logic, node);
                    if (gateLine is null)
                        continue;

                    exportedGates.Add(key);
                    lines.Add(gateLine);
                    continue;
                }

                string? line = BuildNodeLine(node);
                if (!string.IsNullOrWhiteSpace(line))
                    lines.Add(line);
            }

            return lines;
        }

        /// <summary>
        /// Текст для вкладки «Текст»: логический блок и текущие привязки
        /// элементов. Это режим просмотра, а не готовый scr.txt.
        /// </summary>
        public static string BuildPreview(
            LogicState logic,
            IEnumerable<Element> elements)
        {
            var builder = new StringBuilder();
            var elementList = elements.ToList();

            builder.AppendLine("Логический блок после GREND;");
            builder.AppendLine("============================");

            var lines = Generate(logic);
            if (lines.Count == 0)
            {
                builder.AppendLine("// Назначений логики нет — блок пуст.");
            }
            else
            {
                foreach (var line in lines)
                    builder.AppendLine(line);
            }

            builder.AppendLine();
            builder.AppendLine("DASH-переменные");
            builder.AppendLine("===============");

            var dashGroups = logic.Nodes
                .Where(node => node.Kind == LogicNodeKind.Dash)
                .Select(node => LogicState.GetDashSignal(node))
                .Distinct()
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (dashGroups.Count == 0)
            {
                builder.AppendLine("// DASH-нод нет.");
            }
            else
            {
                foreach (var signal in dashGroups)
                {
                    int count = logic.CountDashInstances(signal);
                    string? expression = logic.GetDashWriterExpression(signal);

                    builder.AppendLine(expression is null
                        ? $"{signal}: {count} экз., значение от дисплея"
                        : $"{signal}: {count} экз., задаёт {expression}");
                }
            }

            builder.AppendLine();
            builder.AppendLine("Привязки элементов (ENABLE / INPUT)");
            builder.AppendLine("===================================");

            var sinks = logic.Nodes
                .Where(node => node.Kind == LogicNodeKind.ElementSink)
                .Select(node => (
                    Node: node,
                    Element: elementList.FirstOrDefault(element =>
                        element.Id == node.ElementId)))
                .Where(item => item.Element is not null)
                .OrderBy(item => item.Element!.Page)
                .ThenBy(item => item.Element!.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (sinks.Count == 0)
                builder.AppendLine("// Элементов нет.");
            else
            {
                foreach (var item in sinks)
                    builder.AppendLine(DescribeElementBindings(logic, item.Node, item.Element!));
            }

            return builder.ToString().TrimEnd();
        }

        private static string DescribeElementBindings(
            LogicState logic,
            LogicNode sink,
            Element element)
        {
            string enable = ResolveExpression(
                logic,
                sink,
                LogicState.EnablePortId,
                element.EnableExpression,
                "HI");

            if (element is not ISignalInput signalInput)
                return $"{element.Type} «{element.Name}»: ENABLE={enable}";

            string input = ResolveExpression(
                logic,
                sink,
                LogicState.InputPortId,
                signalInput.Input,
                "—");

            return $"{element.Type} «{element.Name}»: ENABLE={enable}, INPUT={input}";
        }

        private static string ResolveExpression(
            LogicState logic,
            LogicNode sink,
            string portId,
            string? fallback,
            string emptyValue)
        {
            var connection = logic.Connections.FirstOrDefault(item =>
                item.TargetNodeId == sink.Id &&
                item.TargetPortId == portId);

            var source = connection is null
                ? null
                : logic.FindNode(connection.SourceNodeId);

            if (source is not null)
                return LogicState.GetSourceExpression(source);

            string value = (fallback ?? "").Trim();
            return value.Length == 0 ? emptyValue : value;
        }

        /// <summary>
        /// Строка нативного текста для одной промежуточной ноды.
        /// </summary>
        private static string? BuildNodeLine(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel =>
                BuildCanChannelLine(node),
            LogicNodeKind.Axis => BuildAxisLine(node),
            _ => null
        };

        /// <summary>
        /// Строка таблицы AXIS.
        /// </summary>
        private static string? BuildAxisLine(LogicNode node)
        {
            if (!AxisCatalog.TryParseValues(
                    LogicState.GetAxisValues(node),
                    out List<double> values,
                    out _))
            {
                return null;
            }

            return $"{LogicState.GetSourceExpression(node)}=" +
                   $"{AxisCatalog.FormatValues(values)};";
        }

        /// <summary>
        /// Строка CONVERT. Неполные или несогласованные привязки
        /// не экспортируются: следующая нода с тем же номером
        /// может оказаться корректной.
        /// </summary>
        private static string? BuildConvertLine(LogicState logic, LogicNode node)
        {
            ConvertBinding binding = logic.GetConvertBinding(node);

            if (!binding.IsComplete)
                return null;

            return $"{LogicState.GetSourceExpression(node)}=" +
                   $"INPUT:{binding.InputExpression}|" +
                   $"AXIS_X:{binding.AxisXNumber}|" +
                   $"AXIS_Y:{binding.AxisYNumber};";
        }

        /// <summary>
        /// Строка логической ноды COMPARE / AND / OR / NOT.
        /// </summary>
        private static string? BuildGateLine(LogicState logic, LogicNode node)
        {
            GateBinding binding = logic.GetGateBinding(node);

            if (!binding.IsComplete)
                return null;

            string name = LogicState.GetSourceExpression(node);

            if (node.Kind == LogicNodeKind.CheckBit)
            {
                return $"{name}=INPUT:{binding.Inputs[0]}|BIT:{binding.Bit};";
            }

            if (node.Kind == LogicNodeKind.Compare)
            {
                return $"{name}={binding.LeftExpression}{binding.Operator}" +
                       $"{binding.RightExpression}|{binding.Decimals};";
            }

            if (GateCatalog.UsesInputCount(node.Kind))
                return $"{name}={string.Join("|", binding.Inputs)};";

            return $"{name}={binding.Inputs.FirstOrDefault()};";
        }

        /// <summary>
        /// Строка приёма CAN: основные поля и, при включённом флаге,
        /// расширенные поля фильтра кадра и таймаута.
        /// </summary>
        private static string BuildCanChannelLine(LogicNode node)
        {
            var parts = CanChannelCatalog.BaseFields
                .Select(definition => FormatCanField(node, definition))
                .ToList();

            if (LogicState.IsCanAdvanced(node))
            {
                parts.AddRange(CanChannelCatalog.AdvancedFields
                    .Select(definition => FormatCanField(node, definition)));
            }

            return $"{LogicState.GetSourceExpression(node)}=" +
                   $"{string.Join("|", parts)};";
        }

        private static string FormatCanField(
            LogicNode node,
            CanFieldDefinition definition)
        {
            string value = CanChannelCatalog.GetValue(node, definition);

            return CanChannelCatalog.TryNormalizeValue(
                    definition,
                    value,
                    out string normalized,
                    out _)
                ? $"{definition.Key}:{normalized}"
                : $"{definition.Key}:{definition.DefaultValue}";
        }
    }
}
