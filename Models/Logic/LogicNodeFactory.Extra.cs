// ============================================================================
// LogicNodeFactory.Extra.cs
// ============================================================================
// Создание и нормализация дополнительных нод логики:
// CAN_STREAM, CAN1_OUT/CAN2_OUT, PEAK, MATH, MEMORY, LED, TV_SETUP.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

namespace tdg_dash_studio.Models.Logic
{
    internal static partial class LogicNodeFactory
    {
        internal static LogicNode CreateExtraNode(
            LogicState owner,
            LogicNodeKind kind,
            double x,
            double y)
        {
            int number = ExtraNodeCatalog.IsNumberedKind(kind)
                ? ExtraNodeCatalog.NextFreeNumber(owner.Nodes, kind)
                : 0;

            var node = new LogicNode
            {
                Kind = kind,
                Title = ExtraNodeCatalog.FormatNodeName(kind, number),
                X = x,
                Y = y,
                IsFixed = false
            };

            ExtraNodeCatalog.EnsureFields(node, number);
            ExtraNodeCatalog.EnsurePorts(node);
            return node;
        }

        private static void NormalizeExtraNode(LogicNode node)
        {
            int number = ExtraNodeCatalog.GetNumber(node);
            node.Title = ExtraNodeCatalog.FormatNodeName(node.Kind, number);
            ExtraNodeCatalog.EnsureFields(node, number);
            ExtraNodeCatalog.EnsurePorts(node);
        }
    }
}
