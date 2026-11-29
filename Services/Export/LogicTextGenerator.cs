// ============================================================================
// LogicTextGenerator.cs
// ============================================================================
// Генерация нативного текста логики для блока после GREND;.
// Генерируются назначения DASH_*, строки CAN, AXIS, CONVERT,
// COMPARE, AND/OR/NOT, CHECK_BIT, TIM, COUNTER и логгера.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Services.Export
{
    /// <summary>
    /// Собирает строки логики и отладочный текст графа.
    /// </summary>
    public static partial class LogicTextGenerator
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
                {
                    string dashLine = $"{signal}={expression};";
                    var dashNode = logic.Nodes.FirstOrDefault(node =>
                        node.Kind == LogicNodeKind.Dash &&
                        string.Equals(
                            LogicState.GetDashSignal(node),
                            signal,
                            StringComparison.OrdinalIgnoreCase));

                    lines.Add(dashNode is null
                        ? dashLine
                        : WithDisplayName(dashLine, dashNode));
                }
            }

            var exportedCanChannels = new HashSet<(LogicNodeKind, int)>();
            var exportedAxes = new HashSet<int>();
            var exportedConverts = new HashSet<int>();
            var exportedGates = new HashSet<(LogicNodeKind, int)>();
            var exportedTimers = new HashSet<int>();
            var exportedCounters = new HashSet<int>();
            bool loggerSetupExported = false;
            bool wifiExported = false;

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
                         .ThenBy(node => node.Kind == LogicNodeKind.Timer
                             ? LogicState.GetTimerNumber(node)
                             : 0)
                         .ThenBy(node => node.Kind == LogicNodeKind.Counter
                             ? LogicState.GetCounterNumber(node)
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
                    lines.Add(WithDisplayName(convertLine, node));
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
                    lines.Add(WithDisplayName(gateLine, node));
                    continue;
                }

                if (node.Kind == LogicNodeKind.Timer)
                {
                    int number = LogicState.GetTimerNumber(node);
                    if (exportedTimers.Contains(number))
                        continue;

                    string? timerLine = BuildTimerLine(logic, node);
                    if (timerLine is null)
                        continue;

                    exportedTimers.Add(number);
                    lines.Add(WithDisplayName(timerLine, node));
                    continue;
                }

                if (node.Kind == LogicNodeKind.Counter)
                {
                    int number = LogicState.GetCounterNumber(node);
                    if (exportedCounters.Contains(number))
                        continue;

                    string? counterLine = BuildCounterLine(logic, node);
                    if (counterLine is null)
                        continue;

                    exportedCounters.Add(number);
                    lines.Add(WithDisplayName(counterLine, node));
                    continue;
                }

                if (node.Kind == LogicNodeKind.LoggerSetup && loggerSetupExported)
                    continue;

                if (node.Kind == LogicNodeKind.Wifi && wifiExported)
                    continue;

                string? line = BuildNodeLine(logic, node);
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (node.Kind == LogicNodeKind.LoggerSetup)
                    loggerSetupExported = true;

                if (node.Kind == LogicNodeKind.Wifi)
                    wifiExported = true;

                lines.Add(WithDisplayName(line, node));
            }

            return lines;
        }

        /// <summary>
        /// Добавляет к строке логики имя ноды как комментарий.
        /// </summary>
        private static string WithDisplayName(string line, LogicNode node)
        {
            string name = SanitizeComment(LogicState.GetDisplayName(node));
            return name.Length == 0 ? line : $"{line} // {name}";
        }

        private static string SanitizeComment(string? name)
        {
            string value = (name ?? "")
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Trim();

            while (value.Contains("  ", StringComparison.Ordinal))
                value = value.Replace("  ", " ", StringComparison.Ordinal);

            return value;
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
        private static string? BuildNodeLine(
            LogicState logic,
            LogicNode node) => node.Kind switch
        {
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel =>
                BuildCanChannelLine(node),
            LogicNodeKind.Axis => BuildAxisLine(node),
            LogicNodeKind.LoggerSetup => BuildLoggerSetupLine(logic, node),
            LogicNodeKind.LoggerItem => BuildLoggerItemLine(logic, node),
            LogicNodeKind.Wifi => WifiCatalog.FormatLine(node),
            LogicNodeKind.CanStream => BuildCanStreamLine(logic, node),
            LogicNodeKind.Can1Out or LogicNodeKind.Can2Out =>
                BuildCanOutLine(logic, node),
            LogicNodeKind.Peak => BuildPeakLine(logic, node),
            LogicNodeKind.Math => BuildMathLine(node),
            LogicNodeKind.Memory => BuildMemoryLine(logic, node),
            LogicNodeKind.Led => BuildLedLine(logic, node),
            LogicNodeKind.TvSetup => BuildTvSetupLine(logic, node),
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
        /// Строка таймера TIM.N.
        /// </summary>
        private static string? BuildTimerLine(
            LogicState logic,
            LogicNode node)
        {
            string? enable = logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            if (enable is null)
                return null;

            string hi = GetTimerDuration(node, TimerCatalog.HighKey, TimerCatalog.DefaultHigh);
            string lo = GetTimerDuration(node, TimerCatalog.LowKey, TimerCatalog.DefaultLow);

            return $"{LogicState.GetSourceExpression(node)}=" +
                   $"HI:{hi}|LO:{lo}|ENABLE:{enable};";
        }

        private static string GetTimerDuration(LogicNode node, string key, string fallback)
        {
            string value = TimerCatalog.GetValue(node, key, fallback);

            return TimerCatalog.TryNormalizeDuration(value, out string normalized)
                ? normalized
                : fallback;
        }

        /// <summary>
        /// Строка счётчика COUNTER.N.
        /// </summary>
        private static string? BuildCounterLine(
            LogicState logic,
            LogicNode node)
        {
            string? up = logic.GetInputExpression(node, LogicState.UpPortId);
            if (up is null)
                return null;

            string down = logic.GetInputExpression(node, LogicState.DownPortId) ?? "NULL";
            string reset = logic.GetInputExpression(node, LogicState.ResetPortId) ?? "NULL";

            int def = CounterCatalog.GetInt(
                node,
                CounterCatalog.DefaultKey,
                CounterCatalog.DefaultValue);
            int min = CounterCatalog.GetInt(
                node,
                CounterCatalog.MinKey,
                CounterCatalog.DefaultMin);
            int max = CounterCatalog.GetInt(
                node,
                CounterCatalog.MaxKey,
                CounterCatalog.DefaultMax);

            string line =
                $"{LogicState.GetSourceExpression(node)}=" +
                $"UP:{up}|DOWN_F:{down}|RESET_F:{reset}|" +
                $"DEF:{def.ToString(CultureInfo.InvariantCulture)}|" +
                $"MIN:{min.ToString(CultureInfo.InvariantCulture)}|" +
                $"MAX:{max.ToString(CultureInfo.InvariantCulture)}|" +
                $"TYPE:{CounterCatalog.GetType(node)}";

            if (CounterCatalog.GetRemember(node))
                line += "|REMEMBER:1";

            return line + ";";
        }

        /// <summary>
        /// Строка включения логгера.
        /// </summary>
        private static string? BuildLoggerSetupLine(
            LogicState logic,
            LogicNode node)
        {
            string? enable = logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            return enable is null
                ? null
                : $"LOGGER_SETUP=ENABLE:{enable};";
        }

        /// <summary>
        /// Строка записываемого параметра логгера.
        /// </summary>
        private static string? BuildLoggerItemLine(
            LogicState logic,
            LogicNode node)
        {
            string? input = logic.GetInputExpression(
                node,
                LogicState.InputPortId);

            if (input is null)
                return null;

            string name = GetLoggerText(
                node,
                LoggerCatalog.NameKey,
                LoggerCatalog.DefaultName);
            string unit = GetLoggerText(
                node,
                LoggerCatalog.UnitKey,
                LoggerCatalog.DefaultUnit);

            int rate = LoggerCatalog.TryParseRate(
                GetLoggerField(node, LoggerCatalog.RateKey),
                out int parsedRate)
                ? parsedRate
                : LoggerCatalog.DefaultRate;

            string dataType = LoggerCatalog.NormalizeDataType(
                GetLoggerField(node, LoggerCatalog.DataTypeKey));

            int decimals = LoggerCatalog.TryParseDecimal(
                GetLoggerField(node, LoggerCatalog.DecimalKey),
                out int parsedDecimals)
                ? parsedDecimals
                : LoggerCatalog.DefaultDecimal;

            double min = LoggerCatalog.TryParseValue(
                GetLoggerField(node, LoggerCatalog.MinKey),
                out double parsedMin)
                ? parsedMin
                : LoggerCatalog.DefaultMin;

            double max = LoggerCatalog.TryParseValue(
                GetLoggerField(node, LoggerCatalog.MaxKey),
                out double parsedMax)
                ? parsedMax
                : LoggerCatalog.DefaultMax;

            return $"LOGGER_ITEM=NAME:\"{EscapeLoggerText(name)}\"" +
                   $"|UNIT:\"{EscapeLoggerText(unit)}\"" +
                   $"|RATE:{rate}" +
                   $"|DATA_TYPE:{dataType}" +
                   $"|INPUT:{input}" +
                   $"|DECIMAL:{decimals}" +
                   $"|MIN:{LoggerCatalog.FormatNumber(min)}" +
                   $"|MAX:{LoggerCatalog.FormatNumber(max)};";
        }

        private static string GetLoggerField(LogicNode node, string key) =>
            node.Fields.FirstOrDefault(field => field.Key == key)?.Value ?? "";

        private static string GetLoggerText(
            LogicNode node,
            string key,
            string fallback)
        {
            string value = GetLoggerField(node, key).Trim();
            return value.Length == 0 ? fallback : value;
        }

        private static string EscapeLoggerText(string? value) =>
            (value ?? "").Replace("\"", "'");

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
