// ============================================================================
// LogicNodeFactory.Nodes.cs
// ============================================================================
// Создание входных и промежуточных нод: сигналы, CAN, AXIS, CONVERT, логгер.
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
    internal static partial class LogicNodeFactory
    {
        // --------------------------------------------------------------------
        // Сигналы и входные ноды
        // --------------------------------------------------------------------

        /// <summary>
        /// Создаёт ноду системной переменной DASH_*.
        /// У неё есть вход для назначения значения и выход для чтения.
        /// </summary>
        internal static LogicNode CreateDashNode(double x, double y, string signal)
        {
            string normalized = DashSignalCatalog.Normalize(signal);

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Dash,
                Title = normalized,
                X = x,
                Y = y,
                IsFixed = false,
                Inputs =
                {
                    new LogicPort
                    {
                        Id = LogicState.InputPortId,
                        Name = "Задать",
                        ValueType = LogicValueType.Numeric
                    }
                },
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

            node.Fields.Add(new LogicField
            {
                Key = LogicState.DashSignalFieldKey,
                Label = "Сигнал",
                FieldType = LogicFieldType.Enum,
                Value = normalized,
                Options = DashSignalCatalog.Names.ToList()
            });

            return node;
        }

        /// <summary>
        /// Создаёт ноду цифрового входа DI.1–DI.5.
        /// </summary>
        internal static LogicNode CreateDiNode(double x, double y, int channel)
        {
            int normalized = channel >= 1 && channel <= LogicState.DiChannelCount
                ? channel
                : 1;

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Di,
                Title = $"DI.{normalized}",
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

            node.Fields.Add(new LogicField
            {
                Key = LogicState.DiChannelFieldKey,
                Label = "Канал",
                FieldType = LogicFieldType.Enum,
                Value = normalized.ToString(CultureInfo.InvariantCulture),
                Options = Enumerable.Range(1, LogicState.DiChannelCount)
                    .Select(value => value.ToString(CultureInfo.InvariantCulture))
                    .ToList()
            });

            return node;
        }

        /// <summary>
        /// Создаёт ноду сигнала только для чтения (DATA/TIME).
        /// </summary>
        private static LogicNode CreateReadOnlyValueNode(
            LogicNodeKind kind,
            string name,
            double x,
            double y) => new()
        {
            Kind = kind,
            Title = name,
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

        /// <summary>
        /// Создаёт ноду нативного сигнала панели (ALARM_*, LAPTIME_*).
        /// </summary>
        internal static LogicNode CreateNativeSignalNode(
            LogicNodeKind kind,
            string name,
            LogicValueType valueType,
            double x,
            double y) => new()
        {
            Kind = kind,
            Title = name,
            X = x,
            Y = y,
            IsFixed = false,
            Outputs =
            {
                new LogicPort
                {
                    Id = LogicState.ValuePortId,
                    Name = "",
                    ValueType = valueType
                }
            }
        };

        /// <summary>
        /// Создаёт ноду сигнала аварии с выбором имени из списка.
        /// </summary>
        internal static LogicNode CreateAlarmNode(
            double x,
            double y,
            string signal)
        {
            string normalized = NativeSignalCatalog.NormalizeAlarm(signal);

            var node = CreateNativeSignalNode(
                LogicNodeKind.AlarmSignal,
                normalized,
                LogicValueType.Logical,
                x,
                y);

            node.Fields.Add(new LogicField
            {
                Key = LogicState.AlarmSignalFieldKey,
                Label = "Сигнал",
                FieldType = LogicFieldType.Enum,
                Value = normalized,
                Options = NativeSignalCatalog.GetAlarmOptions(normalized)
            });

            return node;
        }

        /// <summary>
        /// Создаёт ноду GPS с выбором сигнала из списка.
        /// </summary>
        internal static LogicNode CreateGpsNode(double x, double y, string signal)
        {
            string normalized = GpsSignalCatalog.Normalize(signal);

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Gps,
                Title = normalized,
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

            node.Fields.Add(new LogicField
            {
                Key = LogicState.GpsSignalFieldKey,
                Label = "Сигнал",
                FieldType = LogicFieldType.Enum,
                Value = normalized,
                Options = GpsSignalCatalog.Names.ToList()
            });

            return node;
        }

        /// <summary>
        /// Переносит старые отдельные GPS-ноды в общую ноду GPS.
        /// </summary>
        public static void MigrateLegacyGpsNode(LogicNode node)
        {
            string? legacySignal = (int)node.Kind switch
            {
                10 => "GPS_SatCount",
                11 => "GPS_Lon",
                12 => "GPS_Lat",
                13 => "GPS_Heading",
                14 => "GPS_Time",
                15 => "GPS_Date",
                _ => null
            };

            if (legacySignal is null)
                return;

            node.Kind = LogicNodeKind.Gps;
            node.Title = legacySignal;
        }

        // --------------------------------------------------------------------
        // CAN
        // --------------------------------------------------------------------

        /// <summary>
        /// Создаёт ноду приёма CAN1_CHANNEL / CAN2_CHANNEL.
        /// </summary>
        internal static LogicNode CreateCanChannelNode(
            LogicState owner,
            LogicNodeKind kind,
            double x,
            double y)
        {
            int channel = owner.NextFreeCanChannel(kind);

            var node = new LogicNode
            {
                Kind = kind,
                Title = CanChannelCatalog.FormatNodeName(kind, channel),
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

            EnsureCanFields(node, channel);
            return node;
        }

        private static void EnsureCanFields(LogicNode node, int channel)
        {
            var fields = new List<LogicField>
            {
                CreateCanField(CanChannelCatalog.ChannelField)
            };

            fields[0].Value = channel.ToString(CultureInfo.InvariantCulture);

            foreach (var definition in CanChannelCatalog.BaseFields)
                fields.Add(EnsureCanField(node, definition));

            fields.Add(EnsureCanField(node, CanChannelCatalog.AdvancedField));

            foreach (var definition in CanChannelCatalog.AdvancedFields)
                fields.Add(EnsureCanField(node, definition));

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        private static LogicField CreateCanField(CanFieldDefinition definition) => new()
        {
            Key = definition.Key,
            Label = definition.Label,
            FieldType = definition.FieldType,
            Value = definition.DefaultValue,
            Options = definition.Options.ToList()
        };

        private static LogicField EnsureCanField(
            LogicNode node,
            CanFieldDefinition definition)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == definition.Key) ?? new LogicField
            {
                Key = definition.Key
            };

            field.Label = definition.Label;
            field.FieldType = definition.FieldType;
            field.Options = definition.Options.ToList();

            if (!CanChannelCatalog.TryNormalizeValue(
                    definition,
                    field.Value,
                    out string normalized,
                    out _))
            {
                normalized = definition.DefaultValue;
            }

            field.Value = normalized;
            return field;
        }

        private static void NormalizeCanChannelNode(LogicNode node)
        {
            int channel = LogicState.GetCanChannel(node);
            node.Title = CanChannelCatalog.FormatNodeName(node.Kind, channel);
            node.Inputs.Clear();
            EnsureReadOnlyNumericOutput(node);
            EnsureCanFields(node, channel);
        }

        // --------------------------------------------------------------------
        // AXIS и CONVERT
        // --------------------------------------------------------------------

        internal static LogicNode CreateAxisNode(
            LogicState owner,
            double x,
            double y)
        {
            int number = owner.NextFreeAxisNumber();

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Axis,
                Title = AxisCatalog.FormatNodeName(number),
                X = x,
                Y = y,
                IsFixed = false,
                Outputs =
                {
                    new LogicPort
                    {
                        Id = LogicState.ValuePortId,
                        Name = "",
                        ValueType = LogicValueType.Axis
                    }
                }
            };

            EnsureAxisFields(node, number);
            return node;
        }

        private static void EnsureAxisOutput(LogicNode node)
        {
            var port = node.Outputs.FirstOrDefault();

            if (port is null)
            {
                node.Outputs.Add(new LogicPort
                {
                    Id = LogicState.ValuePortId,
                    Name = "",
                    ValueType = LogicValueType.Axis
                });
                return;
            }

            port.Id = LogicState.ValuePortId;
            port.Name = "";
            port.ValueType = LogicValueType.Axis;
        }

        private static void EnsureAxisFields(LogicNode node, int number)
        {
            var numberField = node.Fields.FirstOrDefault(field =>
                field.Key == AxisCatalog.NumberKey);

            if (numberField is null)
            {
                numberField = new LogicField
                {
                    Key = AxisCatalog.NumberKey,
                    Label = "Ось",
                    FieldType = LogicFieldType.Number
                };
                node.Fields.Add(numberField);
            }

            numberField.Label = "Ось";
            numberField.FieldType = LogicFieldType.Number;
            numberField.Value = number.ToString(CultureInfo.InvariantCulture);

            var valuesField = node.Fields.FirstOrDefault(field =>
                field.Key == AxisCatalog.ValuesKey);

            if (valuesField is null)
            {
                valuesField = new LogicField
                {
                    Key = AxisCatalog.ValuesKey,
                    Label = "Значения",
                    FieldType = LogicFieldType.Table
                };
                node.Fields.Add(valuesField);
            }

            valuesField.Label = "Значения";
            valuesField.FieldType = LogicFieldType.Table;

            if (!AxisCatalog.TryParseValues(
                    valuesField.Value,
                    out List<double> values,
                    out _))
            {
                valuesField.Value = AxisCatalog.DefaultValues;
            }
            else
            {
                valuesField.Value = AxisCatalog.FormatValues(values);
            }

            node.Fields.Remove(numberField);
            node.Fields.Remove(valuesField);
            node.Fields.Insert(0, valuesField);
            node.Fields.Insert(0, numberField);
        }

        internal static LogicNode CreateConvertNode(
            LogicState owner,
            double x,
            double y)
        {
            int number = owner.NextFreeConvertNumber();

            var node = new LogicNode
            {
                Kind = LogicNodeKind.Convert,
                Title = ConvertCatalog.FormatNodeName(number),
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureConvertFields(node, number);
            EnsureConvertPorts(node);
            return node;
        }

        private static void EnsureConvertFields(LogicNode node, int number)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == ConvertCatalog.NumberKey);

            if (field is null)
            {
                field = new LogicField
                {
                    Key = ConvertCatalog.NumberKey,
                    Label = "Номер",
                    FieldType = LogicFieldType.Number
                };
                node.Fields.Add(field);
            }

            field.Label = "Номер";
            field.FieldType = LogicFieldType.Number;
            field.Value = number.ToString(CultureInfo.InvariantCulture);
        }

        private static void EnsureConvertPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.InputPortId,
                Name = "INPUT",
                ValueType = LogicValueType.Numeric
            });
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.AxisXPortId,
                Name = "AXIS_X",
                ValueType = LogicValueType.Axis
            });
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.AxisYPortId,
                Name = "AXIS_Y",
                ValueType = LogicValueType.Axis
            });

            EnsureReadOnlyNumericOutput(node);
        }

        // --------------------------------------------------------------------
        // Логгер и Wi-Fi
        // --------------------------------------------------------------------

        private static LogicNode CreateWifiNode(double x, double y)
        {
            var node = new LogicNode
            {
                Kind = LogicNodeKind.Wifi,
                Title = WifiCatalog.Title,
                X = x,
                Y = y,
                IsFixed = false
            };

            WifiCatalog.EnsureFields(node);
            return node;
        }

        private static LogicNode CreateLoggerSetupNode(double x, double y)
        {
            var node = new LogicNode
            {
                Kind = LogicNodeKind.LoggerSetup,
                Title = LoggerCatalog.SetupTitle,
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureLoggerSetupPorts(node);
            return node;
        }

        private static LogicNode CreateLoggerItemNode(double x, double y)
        {
            var node = new LogicNode
            {
                Kind = LogicNodeKind.LoggerItem,
                Title = LoggerCatalog.ItemTitle,
                X = x,
                Y = y,
                IsFixed = false
            };

            EnsureLoggerItemFields(node);
            EnsureLoggerItemPorts(node);
            UpdateLoggerItemTitle(node);
            return node;
        }

        private static void EnsureLoggerSetupPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.EnablePortId,
                Name = "ENABLE",
                ValueType = LogicValueType.Logical
            });

            node.Outputs.Clear();
        }

        private static void EnsureLoggerItemPorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Inputs.Add(new LogicPort
            {
                Id = LogicState.InputPortId,
                Name = "INPUT",
                ValueType = LogicValueType.Numeric
            });

            node.Outputs.Clear();
        }

        private static void EnsureLoggerItemFields(LogicNode node)
        {
            var fields = new List<LogicField>();

            var name = GetOrCreateLoggerField(
                node,
                LoggerCatalog.NameKey,
                "Имя",
                LogicFieldType.Text);
            if (string.IsNullOrWhiteSpace(name.Value))
                name.Value = LoggerCatalog.DefaultName;
            fields.Add(name);

            var unit = GetOrCreateLoggerField(
                node,
                LoggerCatalog.UnitKey,
                "Единица",
                LogicFieldType.Text);
            fields.Add(unit);

            var rate = GetOrCreateLoggerField(
                node,
                LoggerCatalog.RateKey,
                "Частота, Гц",
                LogicFieldType.Enum);
            rate.Options = LoggerCatalog.Rates
                .Select(value => value.ToString(CultureInfo.InvariantCulture))
                .ToList();
            rate.Value = LoggerCatalog.TryParseRate(rate.Value, out int parsedRate)
                ? parsedRate.ToString(CultureInfo.InvariantCulture)
                : LoggerCatalog.DefaultRate.ToString(CultureInfo.InvariantCulture);
            fields.Add(rate);

            var dataType = GetOrCreateLoggerField(
                node,
                LoggerCatalog.DataTypeKey,
                "Тип данных",
                LogicFieldType.Enum);
            dataType.Options = LoggerCatalog.DataTypes.ToList();
            dataType.Value = LoggerCatalog.NormalizeDataType(dataType.Value);
            fields.Add(dataType);

            var decimals = GetOrCreateLoggerField(
                node,
                LoggerCatalog.DecimalKey,
                "Знаков после запятой",
                LogicFieldType.Number);
            decimals.Value = LoggerCatalog.TryParseDecimal(
                decimals.Value,
                out int parsedDecimals)
                ? parsedDecimals.ToString(CultureInfo.InvariantCulture)
                : LoggerCatalog.DefaultDecimal.ToString(CultureInfo.InvariantCulture);
            fields.Add(decimals);

            var min = GetOrCreateLoggerField(
                node,
                LoggerCatalog.MinKey,
                "MIN",
                LogicFieldType.Number);
            min.Value = LoggerCatalog.TryParseValue(min.Value, out double parsedMin)
                ? LoggerCatalog.FormatNumber(parsedMin)
                : LoggerCatalog.FormatNumber(LoggerCatalog.DefaultMin);
            fields.Add(min);

            var max = GetOrCreateLoggerField(
                node,
                LoggerCatalog.MaxKey,
                "MAX",
                LogicFieldType.Number);
            max.Value = LoggerCatalog.TryParseValue(max.Value, out double parsedMax)
                ? LoggerCatalog.FormatNumber(parsedMax)
                : LoggerCatalog.FormatNumber(LoggerCatalog.DefaultMax);
            fields.Add(max);

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        private static LogicField GetOrCreateLoggerField(
            LogicNode node,
            string key,
            string label,
            LogicFieldType fieldType)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == key) ?? new LogicField
            {
                Key = key
            };

            field.Label = label;
            field.FieldType = fieldType;
            return field;
        }

        internal static void UpdateLoggerItemTitle(LogicNode node)
        {
            string name = node.Fields
                .FirstOrDefault(field => field.Key == LoggerCatalog.NameKey)
                ?.Value ?? "";

            node.Title = string.IsNullOrWhiteSpace(name)
                ? LoggerCatalog.ItemTitle
                : name.Trim();
        }
    }
}
