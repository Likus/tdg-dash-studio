// ============================================================================
// LogicTextGenerator.Extra.cs
// ============================================================================
// Экспорт дополнительных нод логики: CAN_STREAM, CAN1_OUT/CAN2_OUT,
// PEAK, MATH, MEMORY, LED, TV_SETUP.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Services.Export
{
    public static partial class LogicTextGenerator
    {
        private static string? BuildCanStreamLine(
            LogicState logic,
            LogicNode node)
        {
            int number = ExtraNodeCatalog.GetNumber(node);

            var first = logic.Nodes
                .Where(item =>
                    item.Kind == LogicNodeKind.CanStream &&
                    ExtraNodeCatalog.GetNumber(item) == number)
                .FirstOrDefault(item => HasStreamBits(logic, item));

            if (first is not null && !ReferenceEquals(first, node))
                return null;

            var parts = new List<string>();

            foreach (var port in node.Inputs
                         .OrderByDescending(port =>
                             ExtraNodeCatalog.TryGetBitIndex(port.Id, out int bit)
                                 ? bit
                                 : -1))
            {
                string? expression = logic.GetInputExpression(node, port.Id);

                if (expression is not null)
                    parts.Add($"{port.Name}:{expression}");
            }

            if (parts.Count == 0)
                return null;

            return $"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.CanStream, number)}=" +
                   $"{string.Join("|", parts)};";
        }

        private static bool HasStreamBits(LogicState logic, LogicNode node) =>
            node.Inputs.Any(port =>
                logic.GetInputExpression(node, port.Id) is not null);

        private static string? BuildCanOutLine(
            LogicState logic,
            LogicNode node)
        {
            int number = ExtraNodeCatalog.GetNumber(node);

            var group = logic.Nodes
                .Where(item =>
                    item.Kind == node.Kind &&
                    ExtraNodeCatalog.GetNumber(item) == number)
                .ToList();

            var header = group.FirstOrDefault(item =>
                logic.GetInputExpression(item, LogicState.InputPortId) is not null);

            if (header is null)
                return null;

            string? input = logic.GetInputExpression(
                node,
                LogicState.InputPortId);

            if (input is null)
                return null;

            bool isFirst = ReferenceEquals(header, node);
            var parts = new List<string>();

            if (isFirst)
            {
                string enable = logic.GetInputExpression(
                    node,
                    LogicState.EnablePortId) ?? "HI";

                parts.Add($"ENABLE:{enable}");
                parts.Add($"STD_ID:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.StdIdKey, "0x000")}");
                parts.Add($"DLC:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.DlcKey, "8")}");
                parts.Add($"PERIOD:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.PeriodKey, "100")}");
            }

            parts.Add($"BYTE_ORDER:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.ByteOrderKey, "LS")}");
            parts.Add($"INPUT:{input}");
            parts.Add($"START_POS:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.StartPosKey, "0")}");
            parts.Add($"DATA_TYPE:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.DataTypeKey, "U16")}");
            parts.Add($"MULTIPLIER:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.MultiplierKey, "1")}");
            parts.Add($"DIVIDER:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.DividerKey, "1")}");
            parts.Add($"OFFSET:{ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.OffsetKey, "0")}");

            return $"{ExtraNodeCatalog.FormatNodeName(node.Kind, number)}=" +
                   $"{string.Join("|", parts)};";
        }

        private static string? BuildPeakLine(
            LogicState logic,
            LogicNode node)
        {
            string? input = logic.GetInputExpression(
                node,
                LogicState.InputPortId);

            if (input is null)
                return null;

            string enable = logic.GetInputExpression(
                node,
                LogicState.EnablePortId) ?? "HI";

            string reset = logic.GetInputExpression(
                node,
                LogicState.ResetPortId) ?? "LO";

            string remember = ExtraNodeCatalog.GetBool(
                node,
                ExtraNodeCatalog.RememberKey)
                ? "1"
                : "0";

            string type = ExtraNodeCatalog.GetValue(
                node,
                ExtraNodeCatalog.PeakTypeKey,
                "MAX");

            string resetValue = ExtraNodeCatalog.GetValue(
                node,
                ExtraNodeCatalog.ResetValueKey,
                "0");

            return $"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Peak, ExtraNodeCatalog.GetNumber(node))}=" +
                   $"ENABLE:{enable}|INPUT:{input}|REMEMBER:{remember}|" +
                   $"RESET:{reset}|RESET_VALUE:{resetValue}|TYPE:{type};";
        }

        private static string? BuildMathLine(LogicNode node)
        {
            string expression = ExtraNodeCatalog.GetValue(
                node,
                ExtraNodeCatalog.ExpressionKey,
                "");

            if (expression.Length == 0)
                return null;

            return $"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Math, ExtraNodeCatalog.GetNumber(node))}=" +
                   $"{expression};";
        }

        private static string? BuildMemoryLine(
            LogicState logic,
            LogicNode node)
        {
            string? write = logic.GetInputExpression(
                node,
                ExtraNodeCatalog.WritePortId);

            string? input = logic.GetInputExpression(
                node,
                LogicState.InputPortId);

            if (write is null || input is null)
                return null;

            string delay = ExtraNodeCatalog.GetValue(
                node,
                ExtraNodeCatalog.DelayKey,
                "100");

            return $"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Memory, ExtraNodeCatalog.GetNumber(node))}=" +
                   $"WRITE:{write}|INPUT:{input}|DELAY:{delay};";
        }

        private static string? BuildLedLine(
            LogicState logic,
            LogicNode node)
        {
            string enable = logic.GetInputExpression(
                node,
                LogicState.EnablePortId) ?? "HI";

            string color = ExtraNodeCatalog.GetValue(
                node,
                ExtraNodeCatalog.ColorKey,
                "0x00FF00");

            return $"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Led, ExtraNodeCatalog.GetNumber(node))}=" +
                   $"COLOR:{color}|ENABLE:{enable};";
        }

        private static string? BuildTvSetupLine(
            LogicState logic,
            LogicNode node)
        {
            var first = logic.Nodes.FirstOrDefault(item =>
                item.Kind == LogicNodeKind.TvSetup);

            if (first is not null && !ReferenceEquals(first, node))
                return null;

            string enable = logic.GetInputExpression(
                node,
                LogicState.EnablePortId) ?? "HI";

            string type = ExtraNodeCatalog.GetValue(
                node,
                ExtraNodeCatalog.TvTypeKey,
                "NTSC");

            string flip = ExtraNodeCatalog.GetValue(
                node,
                ExtraNodeCatalog.FlipKey,
                "VH");

            return $"TV_SETUP=ENABLE:{enable}|TYPE:{type}|FLIP:{flip};";
        }
    }
}
