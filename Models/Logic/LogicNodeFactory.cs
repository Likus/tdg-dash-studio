// ============================================================================
// LogicNodeFactory.cs
// ============================================================================
// Создание нод графа логики, их полей и портов, а также приведение
// загруженных нод к актуальному виду. LogicState оставляет за собой
// связи, группы, настройки и публичный API.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Фабрика нод логики: типы, поля, порты и нормализация.
    /// </summary>
    internal static partial class LogicNodeFactory
    {
        /// <summary>
        /// Создаёт ноду-источник или промежуточную ноду.
        /// </summary>
        public static LogicNode Create(
            LogicState owner,
            LogicNodeKind kind,
            double x,
            double y,
            int adcChannel = 1)
        {
            if (ExtraNodeCatalog.IsExtraKind(kind))
                return CreateExtraNode(owner, kind, x, y);

            if (CanChannelCatalog.IsCanKind(kind))
                return CreateCanChannelNode(owner, kind, x, y);

            if (kind == LogicNodeKind.Axis)
                return CreateAxisNode(owner, x, y);

            if (kind == LogicNodeKind.Convert)
                return CreateConvertNode(owner, x, y);

            if (GateCatalog.IsGateKind(kind))
                return CreateGateNode(owner, kind, x, y);

            if (kind == LogicNodeKind.Timer)
                return CreateTimerNode(owner, x, y);

            if (kind == LogicNodeKind.Counter)
                return CreateCounterNode(owner, x, y);

            if (LoggerCatalog.IsLoggerKind(kind))
            {
                return kind == LogicNodeKind.LoggerSetup
                    ? CreateLoggerSetupNode(x, y)
                    : CreateLoggerItemNode(x, y);
            }

            if (kind == LogicNodeKind.Dash)
                return CreateDashNode(x, y, DashSignalCatalog.DefaultSignal);

            if (kind == LogicNodeKind.AlarmSignal)
                return CreateAlarmNode(x, y, NativeSignalCatalog.DefaultAlarm);

            if (kind == LogicNodeKind.Wifi)
                return CreateWifiNode(x, y);

            if (kind == LogicNodeKind.Di)
                return CreateDiNode(x, y, 1);

            if (SystemSignalCatalog.GetName(kind) is { } systemName)
                return CreateReadOnlyValueNode(kind, systemName, x, y);

            if (kind == LogicNodeKind.Gps)
                return CreateGpsNode(x, y, GpsSignalCatalog.DefaultSignal);

            if (kind == LogicNodeKind.Adc)
            {
                var adc = new LogicNode
                {
                    Kind = LogicNodeKind.Adc,
                    Title = $"ADC.{adcChannel}",
                    X = x,
                    Y = y,
                    IsFixed = false,
                    Outputs =
                    {
                        new LogicPort
                        {
                            Id = LogicState.ValuePortId,
                            Name = "",
                            ValueType = LogicValueType.Numeric
                        }
                    }
                };

                adc.Fields.Add(new LogicField
                {
                    Key = LogicState.AdcChannelFieldKey,
                    Label = "Канал",
                    FieldType = LogicFieldType.Enum,
                    Value = adcChannel.ToString(CultureInfo.InvariantCulture),
                    Options = Enumerable.Range(1, 8)
                        .Select(value => value.ToString(CultureInfo.InvariantCulture))
                        .ToList()
                });

                return adc;
            }

            return new LogicNode
            {
                Kind = kind,
                Title = kind switch
                {
                    LogicNodeKind.ConstantTrue => "HI",
                    LogicNodeKind.ConstantFalse => "LO",
                    LogicNodeKind.IgnitionSt => "IGNITION_ST",
                    _ => kind.ToString()
                },
                X = x,
                Y = y,
                IsFixed = false,
                Outputs =
                {
                    new LogicPort
                    {
                        Id = LogicState.ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Logical
                    }
                }
            };
        }

        /// <summary>
        /// Восстанавливает подписи, поля и порты ноды после загрузки.
        /// </summary>
        public static void Normalize(LogicState owner, LogicNode node)
        {
            if (ExtraNodeCatalog.IsExtraKind(node.Kind))
            {
                NormalizeExtraNode(node);
                return;
            }

            switch (node.Kind)
            {
                case LogicNodeKind.Adc:
                {
                    int channel = LogicState.GetAdcChannel(node);
                    node.Title = $"ADC.{channel}";
                    EnsureEnumField(
                        node,
                        LogicState.AdcChannelFieldKey,
                        "Канал",
                        channel.ToString(CultureInfo.InvariantCulture),
                        Enumerable.Range(1, 8)
                            .Select(value => value.ToString(CultureInfo.InvariantCulture))
                            .ToList());
                    break;
                }

                case LogicNodeKind.Di:
                {
                    int channel = LogicState.GetDiChannel(node);
                    node.Title = $"DI.{channel}";
                    EnsureEnumField(
                        node,
                        LogicState.DiChannelFieldKey,
                        "Канал",
                        channel.ToString(CultureInfo.InvariantCulture),
                        Enumerable.Range(1, LogicState.DiChannelCount)
                            .Select(value => value.ToString(CultureInfo.InvariantCulture))
                            .ToList());
                    break;
                }

                case LogicNodeKind.Dash:
                {
                    string signal = LogicState.GetDashSignal(node);
                    node.Title = signal;
                    EnsureEnumField(
                        node,
                        LogicState.DashSignalFieldKey,
                        "Сигнал",
                        signal,
                        DashSignalCatalog.Names.ToList());
                    break;
                }

                case LogicNodeKind.IgnitionSt:
                {
                    node.Title = "IGNITION_ST";
                    node.Inputs.Clear();
                    EnsureLogicalOutput(node);
                    break;
                }

                case LogicNodeKind.AlarmSignal:
                {
                    string signal = LogicState.GetAlarmSignal(node);
                    EnsureEnumField(
                        node,
                        LogicState.AlarmSignalFieldKey,
                        "Сигнал",
                        signal,
                        NativeSignalCatalog.GetAlarmOptions(signal));
                    node.Title = signal;
                    node.Inputs.Clear();
                    EnsureLogicalOutput(node);
                    break;
                }

                case LogicNodeKind.Laptime:
                {
                    node.Title = NativeSignalCatalog.Normalize(node.Title);
                    node.Inputs.Clear();
                    EnsureReadOnlyNumericOutput(node);
                    break;
                }

                case LogicNodeKind.Data:
                case LogicNodeKind.TimeHHMM:
                case LogicNodeKind.TimeHHMMSS:
                {
                    NormalizeReadOnlyValueNode(
                        node,
                        SystemSignalCatalog.GetName(node.Kind)!);
                    break;
                }

                case LogicNodeKind.Gps:
                {
                    string signal = LogicState.GetGpsSignal(node);
                    node.Title = signal;
                    node.Inputs.Clear();
                    EnsureReadOnlyNumericOutput(node);
                    EnsureEnumField(
                        node,
                        LogicState.GpsSignalFieldKey,
                        "Сигнал",
                        signal,
                        GpsSignalCatalog.Names.ToList());
                    break;
                }

                case LogicNodeKind.Can1Channel:
                case LogicNodeKind.Can2Channel:
                {
                    NormalizeCanChannelNode(node);
                    break;
                }

                case LogicNodeKind.Axis:
                {
                    int number = LogicState.GetAxisNumber(node);
                    node.Title = AxisCatalog.FormatNodeName(number);
                    node.Inputs.Clear();
                    EnsureAxisOutput(node);
                    EnsureAxisFields(node, number);
                    break;
                }

                case LogicNodeKind.Convert:
                {
                    int number = LogicState.GetConvertNumber(node);
                    node.Title = ConvertCatalog.FormatNodeName(number);
                    EnsureConvertFields(node, number);
                    EnsureConvertPorts(node);
                    break;
                }

                case LogicNodeKind.Compare:
                case LogicNodeKind.And:
                case LogicNodeKind.Or:
                case LogicNodeKind.Not:
                case LogicNodeKind.CheckBit:
                {
                    NormalizeGateNode(owner, node);
                    break;
                }

                case LogicNodeKind.LoggerSetup:
                {
                    node.Title = LoggerCatalog.SetupTitle;
                    EnsureLoggerSetupPorts(node);
                    break;
                }

                case LogicNodeKind.LoggerItem:
                {
                    EnsureLoggerItemFields(node);
                    EnsureLoggerItemPorts(node);
                    UpdateLoggerItemTitle(node);
                    break;
                }

                case LogicNodeKind.Wifi:
                {
                    WifiCatalog.EnsureFields(node);
                    break;
                }

                case LogicNodeKind.Timer:
                {
                    int number = LogicState.GetTimerNumber(node);
                    node.Title = TimerCatalog.FormatNodeName(number);
                    EnsureTimerFields(node, number);
                    EnsureTimerPorts(node);
                    break;
                }

                case LogicNodeKind.Counter:
                {
                    int number = LogicState.GetCounterNumber(node);
                    node.Title = CounterCatalog.FormatNodeName(number);
                    EnsureCounterFields(node, number);
                    EnsureCounterPorts(node);
                    break;
                }
            }
        }

        // --------------------------------------------------------------------
        // Общие помощники
        // --------------------------------------------------------------------

        private static void NormalizeReadOnlyValueNode(
            LogicNode node,
            string name)
        {
            node.Title = name;
            node.Inputs.Clear();
            EnsureReadOnlyNumericOutput(node);
        }

        private static void EnsureReadOnlyNumericOutput(LogicNode node)
        {
            if (node.Outputs.Count == 0)
            {
                node.Outputs.Add(new LogicPort
                {
                    Id = LogicState.ValuePortId,
                    Name = "",
                    ValueType = LogicValueType.Numeric
                });
            }
            else
            {
                node.Outputs[0].ValueType = LogicValueType.Numeric;
            }
        }

        private static void EnsureLogicalOutput(LogicNode node)
        {
            var port = node.Outputs.FirstOrDefault();

            if (port is null)
            {
                node.Outputs.Add(new LogicPort
                {
                    Id = LogicState.ValuePortId,
                    Name = "",
                    ValueType = LogicValueType.Logical
                });
                return;
            }

            port.Id = LogicState.ValuePortId;
            port.Name = "";
            port.ValueType = LogicValueType.Logical;
        }

        internal static void EnsureEnumField(
            LogicNode node,
            string key,
            string label,
            string value,
            List<string> options)
        {
            var field = node.Fields.FirstOrDefault(item => item.Key == key);

            if (field is null)
            {
                field = new LogicField
                {
                    Key = key,
                    Label = label,
                    FieldType = LogicFieldType.Enum,
                    Options = options
                };
                node.Fields.Add(field);
            }

            field.Value = value;

            if (field.Options.Count == 0)
                field.Options = options;
        }
    }
}
