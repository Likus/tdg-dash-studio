// ============================================================================
// ScrLogicImporter.Extra.cs
// ============================================================================
// Импорт дополнительных нод: CAN_STREAM, CAN1_OUT/CAN2_OUT, PEAK,
// MATH, MEMORY, LED, TV_SETUP.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Globalization;
using System.Linq;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Services.Import
{
    public sealed partial class ScrLogicImporter
    {
        private void ImportCanStream(ScrStatement statement, int number)
        {
            var node = AddNode(LogicNodeKind.CanStream, statement);
            SetExtraNumber(node, number, statement);

            foreach (var field in statement.Fields.Where(field =>
                         !field.IsBare &&
                         field.Key.StartsWith("BIT_", StringComparison.OrdinalIgnoreCase)))
            {
                var port = node.Inputs.FirstOrDefault(item =>
                    string.Equals(
                        item.Name,
                        field.Key,
                        StringComparison.OrdinalIgnoreCase));

                if (port is null)
                {
                    Warn(statement, $"Неизвестный бит CAN_STREAM: {field.Key}.");
                    continue;
                }

                AddConnection(statement, node, port.Id, field.Value);
            }
        }

        private void ImportCanOut(
            ScrStatement statement,
            LogicNodeKind kind,
            int number)
        {
            var node = AddNode(kind, statement);
            SetExtraNumber(node, number, statement);

            CopyFields(
                statement,
                node,
                "ENABLE",
                "INPUT");

            AddOptionalConnection(statement, node, LogicState.EnablePortId, "ENABLE");
            AddRequiredConnection(statement, node, LogicState.InputPortId, "INPUT");
        }

        private void ImportPeak(ScrStatement statement, int number)
        {
            var node = AddNode(LogicNodeKind.Peak, statement);
            SetExtraNumber(node, number, statement);

            CopyFields(
                statement,
                node,
                "ENABLE",
                "INPUT",
                "RESET");

            AddOptionalConnection(statement, node, LogicState.EnablePortId, "ENABLE");
            AddRequiredConnection(statement, node, LogicState.InputPortId, "INPUT");
            AddOptionalConnection(statement, node, LogicState.ResetPortId, "RESET");
        }

        private void ImportMath(ScrStatement statement, int number)
        {
            var node = AddNode(LogicNodeKind.Math, statement);
            SetExtraNumber(node, number, statement);

            string expression = (statement.Value ?? "").Trim();

            var field = node.Fields.FirstOrDefault(item =>
                item.Key == ExtraNodeCatalog.ExpressionKey);

            if (field is null)
                return;

            if (!ExtraNodeCatalog.TrySetField(
                    node,
                    field,
                    expression,
                    out string error))
            {
                Warn(statement, error);
            }
        }

        private void ImportMemory(ScrStatement statement, int number)
        {
            var node = AddNode(LogicNodeKind.Memory, statement);
            SetExtraNumber(node, number, statement);

            CopyFields(
                statement,
                node,
                "WRITE",
                "INPUT");

            AddRequiredConnection(
                statement,
                node,
                ExtraNodeCatalog.WritePortId,
                "WRITE");
            AddRequiredConnection(statement, node, LogicState.InputPortId, "INPUT");
        }

        private void ImportLed(ScrStatement statement, int number)
        {
            var node = AddNode(LogicNodeKind.Led, statement);
            SetExtraNumber(node, number, statement);

            CopyFields(statement, node, "ENABLE");
            AddOptionalConnection(statement, node, LogicState.EnablePortId, "ENABLE");
        }

        private void ImportTvSetup(ScrStatement statement)
        {
            var node = _logic.Nodes.FirstOrDefault(item =>
                item.Kind == LogicNodeKind.TvSetup);

            if (node is null)
                node = AddNode(LogicNodeKind.TvSetup, statement);
            else
                Warn(statement, "Повторный TV_SETUP: используется первый.");

            CopyFields(statement, node, "ENABLE");
            AddOptionalConnection(statement, node, LogicState.EnablePortId, "ENABLE");
        }

        private void SetExtraNumber(
            LogicNode node,
            int number,
            ScrStatement statement)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == ExtraNodeCatalog.NumberKey);

            if (field is null)
            {
                Warn(statement, "Не найдено поле номера.");
                return;
            }

            if (!ExtraNodeCatalog.TrySetField(
                    node,
                    field,
                    number.ToString(CultureInfo.InvariantCulture),
                    out string error))
            {
                Warn(statement, error);
            }
        }

        /// <summary>
        /// Переносит поля строки в ноду, кроме полей-портов.
        /// </summary>
        private void CopyFields(
            ScrStatement statement,
            LogicNode node,
            params string[] connectionKeys)
        {
            var skip = connectionKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var field in statement.Fields.Where(field => !field.IsBare))
            {
                if (skip.Contains(field.Key))
                    continue;

                var nodeField = node.Fields.FirstOrDefault(item =>
                    string.Equals(
                        item.Key,
                        field.Key,
                        StringComparison.OrdinalIgnoreCase));

                if (nodeField is null)
                {
                    Warn(statement, $"Неизвестное поле {node.Title}: {field.Key}.");
                    continue;
                }

                if (!ExtraNodeCatalog.TrySetField(
                        node,
                        nodeField,
                        field.Value,
                        out string error))
                {
                    Warn(statement, error);
                }
            }
        }
    }
}
