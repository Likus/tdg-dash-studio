// ============================================================================
// SignalSettingsService.cs
// ============================================================================
// Сигналы DASH, GPS и ALARM: выбор, запись и поиск источника.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Настройки системных сигналов панели.
    /// </summary>
    internal sealed class SignalSettingsService
    {
        private readonly LogicState _owner;

        public SignalSettingsService(LogicState owner)
        {
            _owner = owner;
        }

        public static string GetDashSignal(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == LogicState.DashSignalFieldKey);

            if (DashSignalCatalog.IsKnown(field?.Value))
                return DashSignalCatalog.Normalize(field!.Value);

            if (DashSignalCatalog.IsKnown(node.Title))
                return DashSignalCatalog.Normalize(node.Title);

            return DashSignalCatalog.DefaultSignal;
        }

        public static string GetGpsSignal(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == LogicState.GpsSignalFieldKey);

            if (GpsSignalCatalog.IsKnown(field?.Value))
                return GpsSignalCatalog.Normalize(field!.Value);

            if (GpsSignalCatalog.IsKnown(node.Title))
                return GpsSignalCatalog.Normalize(node.Title);

            return GpsSignalCatalog.DefaultSignal;
        }

        public void SetGpsSignal(LogicNode node, string signal)
        {
            if (node.Kind != LogicNodeKind.Gps)
                return;

            string normalized = GpsSignalCatalog.Normalize(signal);

            LogicNodeFactory.EnsureEnumField(
                node,
                LogicState.GpsSignalFieldKey,
                "Сигнал",
                normalized,
                GpsSignalCatalog.Names.ToList());

            node.Title = normalized;
            _owner.NotifyChanged();
        }

        public static string GetAlarmSignal(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == LogicState.AlarmSignalFieldKey);

            if (NativeSignalCatalog.IsAlarm(field?.Value))
                return NativeSignalCatalog.Normalize(field!.Value);

            if (NativeSignalCatalog.IsAlarm(node.Title))
                return NativeSignalCatalog.Normalize(node.Title);

            return NativeSignalCatalog.DefaultAlarm;
        }

        public void SetAlarmSignal(LogicNode node, string signal)
        {
            if (node.Kind != LogicNodeKind.AlarmSignal)
                return;

            string normalized = NativeSignalCatalog.NormalizeAlarm(signal);

            LogicNodeFactory.EnsureEnumField(
                node,
                LogicState.AlarmSignalFieldKey,
                "Сигнал",
                normalized,
                NativeSignalCatalog.GetAlarmOptions(normalized));

            node.Title = normalized;
            _owner.NotifyChanged();
        }

        public void SetDashSignal(LogicNode node, string signal)
        {
            if (node.Kind != LogicNodeKind.Dash)
                return;

            string normalized = DashSignalCatalog.Normalize(signal);
            string current = GetDashSignal(node);
            if (current == normalized)
                return;

            if (_owner.ConnectionService.HasConnection(
                    node.Id,
                    LogicState.InputPortId))
            {
                var oldReplacement = _owner.Nodes.FirstOrDefault(other =>
                    other.Id != node.Id &&
                    other.Kind == LogicNodeKind.Dash &&
                    GetDashSignal(other) == current &&
                    !_owner.ConnectionService.HasConnection(
                        other.Id,
                        LogicState.InputPortId));

                var connection = _owner.Connections.FirstOrDefault(item =>
                    item.TargetNodeId == node.Id &&
                    item.TargetPortId == LogicState.InputPortId);

                if (oldReplacement is not null && connection is not null)
                {
                    connection.TargetNodeId = oldReplacement.Id;
                    connection.TargetPortId = LogicState.InputPortId;
                }
            }

            var field = node.Fields.FirstOrDefault(item =>
                item.Key == LogicState.DashSignalFieldKey);

            if (field is null)
            {
                field = new LogicField
                {
                    Key = LogicState.DashSignalFieldKey,
                    Label = "Сигнал",
                    FieldType = LogicFieldType.Enum,
                    Options = DashSignalCatalog.Names.ToList()
                };
                node.Fields.Add(field);
            }

            field.Value = normalized;
            node.Title = normalized;

            bool hasExistingWriter = _owner.Nodes.Any(other =>
                other.Id != node.Id &&
                other.Kind == LogicNodeKind.Dash &&
                GetDashSignal(other) == normalized &&
                _owner.ConnectionService.HasConnection(
                    other.Id,
                    LogicState.InputPortId));

            if (hasExistingWriter)
                _owner.ConnectionService.DetachInputConnection(node);

            _owner.NotifyChanged();
        }

        public int CountDashInstances(string signal)
        {
            string normalized = DashSignalCatalog.Normalize(signal);
            return _owner.Nodes.Count(node =>
                node.Kind == LogicNodeKind.Dash &&
                GetDashSignal(node) == normalized);
        }

        public LogicNode? FindDashWriter(string signal)
        {
            string normalized = DashSignalCatalog.Normalize(signal);

            var writer = _owner.Nodes.FirstOrDefault(node =>
                node.Kind == LogicNodeKind.Dash &&
                GetDashSignal(node) == normalized &&
                _owner.ConnectionService.HasConnection(
                    node.Id,
                    LogicState.InputPortId));

            if (writer is null)
                return null;

            var connection = _owner.Connections.First(connection =>
                connection.TargetNodeId == writer.Id &&
                connection.TargetPortId == LogicState.InputPortId);

            return _owner.FindNode(connection.SourceNodeId);
        }

        public string? GetDashWriterExpression(string signal) =>
            FindDashWriter(signal) is { } source
                ? LogicState.GetSourceExpression(source)
                : null;
    }
}
