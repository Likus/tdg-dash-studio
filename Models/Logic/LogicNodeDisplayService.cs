// ============================================================================
// LogicNodeDisplayService.cs
// ============================================================================
// Имена нод и выражения источников для нативного текста.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Отображаемые имена нод и строковые выражения сигналов.
    /// </summary>
    internal static class LogicNodeDisplayService
    {
        public static string GetDisplayName(LogicNode node)
        {
            string custom = (node.DisplayName ?? "").Trim();
            return custom.Length > 0 ? custom : GetDefaultDisplayName(node);
        }

        public static void SetDisplayName(
            LogicState owner,
            LogicNode node,
            string? name)
        {
            string value = (name ?? "").Trim();

            if (string.Equals(
                    (node.DisplayName ?? "").Trim(),
                    value,
                    StringComparison.Ordinal))
            {
                return;
            }

            node.DisplayName = value;
            owner.NotifyChanged();
        }

        public static string GetDefaultDisplayName(LogicNode node)
        {
            if (node.Kind == LogicNodeKind.ElementSink)
                return string.IsNullOrWhiteSpace(node.Title) ? "Элемент" : node.Title;

            string? name = node.Kind switch
            {
                LogicNodeKind.ConstantTrue => "Всегда включено",
                LogicNodeKind.ConstantFalse => "Всегда выключено",
                LogicNodeKind.IgnitionSt => "Зажигание",
                LogicNodeKind.Adc => $"Аналоговый вход {LogicState.GetAdcChannel(node)}",
                LogicNodeKind.Di => $"Цифровой вход {LogicState.GetDiChannel(node)}",
                LogicNodeKind.Data => "Дата",
                LogicNodeKind.TimeHHMM => "Время ЧЧ:ММ",
                LogicNodeKind.TimeHHMMSS => "Время ЧЧ:ММ:СС",
                LogicNodeKind.Gps => GpsSignalCatalog.GetDescription(
                    LogicState.GetGpsSignal(node)),
                LogicNodeKind.AlarmSignal => NativeSignalCatalog.GetAlarmDescription(
                    LogicState.GetAlarmSignal(node)),
                LogicNodeKind.Laptime => "Время круга",
                LogicNodeKind.Dash => DashSignalCatalog.GetDescription(
                    LogicState.GetDashSignal(node)),
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel =>
                    $"CAN {CanChannelCatalog.GetBusNumber(node.Kind)}, " +
                    $"канал {LogicState.GetCanChannel(node)}",
                LogicNodeKind.Axis => $"Ось {LogicState.GetAxisNumber(node)}",
                LogicNodeKind.Convert => $"Преобразование {LogicState.GetConvertNumber(node)}",
                LogicNodeKind.Compare => $"Сравнение {LogicState.GetGateNumber(node)}",
                LogicNodeKind.And => $"Логическое И {LogicState.GetGateNumber(node)}",
                LogicNodeKind.Or => $"Логическое ИЛИ {LogicState.GetGateNumber(node)}",
                LogicNodeKind.Not => $"Логическое НЕ {LogicState.GetGateNumber(node)}",
                LogicNodeKind.CheckBit => $"Проверка бита {LogicState.GetGateNumber(node)}",
                LogicNodeKind.LoggerSetup => "Включение логгера",
                LogicNodeKind.LoggerItem => GetLoggerDisplayName(node),
                LogicNodeKind.Wifi => "Wi-Fi",
                LogicNodeKind.Timer => $"Таймер {LogicState.GetTimerNumber(node)}",
                LogicNodeKind.Counter => $"Счётчик {LogicState.GetCounterNumber(node)}",
                LogicNodeKind.CanStream => $"CAN-поток {ExtraNodeCatalog.GetNumber(node)}",
                LogicNodeKind.Can1Out => $"CAN1 отправка {ExtraNodeCatalog.GetNumber(node)}",
                LogicNodeKind.Can2Out => $"CAN2 отправка {ExtraNodeCatalog.GetNumber(node)}",
                LogicNodeKind.Peak => $"Пик {ExtraNodeCatalog.GetNumber(node)}",
                LogicNodeKind.Math => $"Выражение {ExtraNodeCatalog.GetNumber(node)}",
                LogicNodeKind.Memory => $"Память {ExtraNodeCatalog.GetNumber(node)}",
                LogicNodeKind.Led => $"Светодиод {ExtraNodeCatalog.GetNumber(node)}",
                LogicNodeKind.TvSetup => "Настройка видео",
                _ => null
            };

            return string.IsNullOrWhiteSpace(name) ? node.Title : name;
        }

        private static string GetLoggerDisplayName(LogicNode node)
        {
            string name = node.Fields
                              .FirstOrDefault(field =>
                                  field.Key == LoggerCatalog.NameKey)
                              ?.Value
                              ?.Trim()
                          ?? "";

            return name.Length > 0 ? name : "Параметр логгера";
        }

        public static string GetSourceExpression(LogicNode source) => source.Kind switch
        {
            LogicNodeKind.ConstantTrue => "HI",
            LogicNodeKind.ConstantFalse => "LO",
            LogicNodeKind.Adc => $"ADC.{LogicState.GetAdcChannel(source)}",
            LogicNodeKind.Di => $"DI.{LogicState.GetDiChannel(source)}",
            LogicNodeKind.Dash => LogicState.GetDashSignal(source),
            LogicNodeKind.Data => SystemSignalCatalog.Data,
            LogicNodeKind.TimeHHMM => SystemSignalCatalog.TimeHHMM,
            LogicNodeKind.TimeHHMMSS => SystemSignalCatalog.TimeHHMMSS,
            LogicNodeKind.Gps => LogicState.GetGpsSignal(source),
            LogicNodeKind.AlarmSignal => LogicState.GetAlarmSignal(source),
            LogicNodeKind.Laptime => NativeSignalCatalog.Normalize(source.Title),
            LogicNodeKind.Wifi => WifiCatalog.Title,
            LogicNodeKind.IgnitionSt => "IGNITION_ST",
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel =>
                CanChannelCatalog.FormatNodeName(
                    source.Kind,
                    LogicState.GetCanChannel(source)),
            LogicNodeKind.Axis => AxisCatalog.FormatNodeName(
                LogicState.GetAxisNumber(source)),
            LogicNodeKind.Convert => ConvertCatalog.FormatNodeName(
                LogicState.GetConvertNumber(source)),
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit =>
                GateCatalog.FormatNodeName(
                    source.Kind,
                    LogicState.GetGateNumber(source)),
            LogicNodeKind.Timer => TimerCatalog.FormatNodeName(
                LogicState.GetTimerNumber(source)),
            LogicNodeKind.Counter => CounterCatalog.FormatNodeName(
                LogicState.GetCounterNumber(source)),
            LogicNodeKind.CanStream => ExtraNodeCatalog.FormatNodeName(
                LogicNodeKind.CanStream,
                ExtraNodeCatalog.GetNumber(source)),
            LogicNodeKind.Peak => ExtraNodeCatalog.FormatNodeName(
                LogicNodeKind.Peak,
                ExtraNodeCatalog.GetNumber(source)),
            LogicNodeKind.Math => ExtraNodeCatalog.FormatNodeName(
                LogicNodeKind.Math,
                ExtraNodeCatalog.GetNumber(source)),
            LogicNodeKind.Memory => ExtraNodeCatalog.FormatNodeName(
                LogicNodeKind.Memory,
                ExtraNodeCatalog.GetNumber(source)),
            _ => source.Title
        };
    }
}
