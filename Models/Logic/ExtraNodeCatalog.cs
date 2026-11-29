// ============================================================================
// ExtraNodeCatalog.cs
// ============================================================================
// Поля, порты и значения дополнительных нод логики:
// CAN_STREAM, CAN1_OUT/CAN2_OUT, PEAK, MATH, MEMORY, LED, TV_SETUP.
//
// Форматы строк сверяются с docs/spec/logic.md. Поля хранятся строками,
// как и у остальных нод, чтобы формат проекта оставался простым.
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
    /// Описание поля дополнительной ноды.
    /// </summary>
    public sealed record ExtraFieldDefinition(
        string Key,
        string Label,
        LogicFieldType FieldType,
        string DefaultValue,
        IReadOnlyList<string>? Options = null);

    /// <summary>
    /// Справочник дополнительных нод логики.
    /// </summary>
    public static class ExtraNodeCatalog
    {
        public const string NumberKey = "number";
        public const string StdIdKey = "std_id";
        public const string DlcKey = "dlc";
        public const string PeriodKey = "period";
        public const string ByteOrderKey = "byte_order";
        public const string StartPosKey = "start_pos";
        public const string DataTypeKey = "data_type";
        public const string MultiplierKey = "multiplier";
        public const string DividerKey = "divider";
        public const string OffsetKey = "offset";
        public const string PeakTypeKey = "type";
        public const string ResetValueKey = "reset_value";
        public const string RememberKey = "remember";
        public const string ExpressionKey = "expression";
        public const string DelayKey = "delay";
        public const string ColorKey = "color";
        public const string TvTypeKey = "type";
        public const string FlipKey = "flip";

        public const string WritePortId = "write";
        public const string BitPortPrefix = "bit_";
        public const int StreamBitCount = 8;

        public const int MinNumber = 1;
        public const int MaxNumber = 999;

        public static IReadOnlyList<string> ByteOrders { get; } =
            new[] { "LS", "MS" };

        public static IReadOnlyList<string> DataTypes { get; } =
            new[] { "BIT", "U8", "S8", "U16", "S16", "U32", "S32" };

        public static IReadOnlyList<string> PeakTypes { get; } =
            new[] { "MAX", "MIN" };

        public static IReadOnlyList<string> TvTypes { get; } =
            new[] { "NTSC", "PAL" };

        public static IReadOnlyList<string> TvFlips { get; } =
            new[] { "NONE", "H", "V", "VH" };

        private static readonly ExtraFieldDefinition[] CanOutFields =
        {
            new(StdIdKey, "STD_ID", LogicFieldType.Text, "0x000"),
            new(DlcKey, "DLC", LogicFieldType.Number, "8"),
            new(PeriodKey, "Период, мс", LogicFieldType.Number, "100"),
            new(ByteOrderKey, "Порядок байтов", LogicFieldType.Enum, "LS", ByteOrders),
            new(StartPosKey, "START_POS", LogicFieldType.Number, "0"),
            new(DataTypeKey, "Тип данных", LogicFieldType.Enum, "U16", DataTypes),
            new(MultiplierKey, "Множитель", LogicFieldType.Number, "1"),
            new(DividerKey, "Делитель", LogicFieldType.Number, "1"),
            new(OffsetKey, "Смещение", LogicFieldType.Number, "0")
        };

        private static readonly ExtraFieldDefinition[] PeakFields =
        {
            new(PeakTypeKey, "Тип пика", LogicFieldType.Enum, "MAX", PeakTypes),
            new(ResetValueKey, "Значение сброса", LogicFieldType.Number, "0"),
            new(RememberKey, "Запоминать между запусками",
                LogicFieldType.Boolean, "0")
        };

        private static readonly ExtraFieldDefinition[] MathFields =
        {
            new(ExpressionKey, "Выражение", LogicFieldType.Text, "ADC.1")
        };

        private static readonly ExtraFieldDefinition[] MemoryFields =
        {
            new(DelayKey, "Задержка, мс", LogicFieldType.Number, "100")
        };

        private static readonly ExtraFieldDefinition[] LedFields =
        {
            new(ColorKey, "Цвет", LogicFieldType.Color, "0x00FF00")
        };

        private static readonly ExtraFieldDefinition[] TvSetupFields =
        {
            new(TvTypeKey, "Стандарт", LogicFieldType.Enum, "NTSC", TvTypes),
            new(FlipKey, "Ориентация", LogicFieldType.Enum, "VH", TvFlips)
        };

        /// <summary>
        /// Тип относится к дополнительным нодам.
        /// </summary>
        public static bool IsExtraKind(LogicNodeKind kind) => kind is
            LogicNodeKind.CanStream or
            LogicNodeKind.Can1Out or
            LogicNodeKind.Can2Out or
            LogicNodeKind.Peak or
            LogicNodeKind.Math or
            LogicNodeKind.Memory or
            LogicNodeKind.Led or
            LogicNodeKind.TvSetup;

        /// <summary>
        /// Тип является отправкой CAN.
        /// </summary>
        public static bool IsCanOutKind(LogicNodeKind kind) =>
            kind is LogicNodeKind.Can1Out or LogicNodeKind.Can2Out;

        /// <summary>
        /// Тип имеет номер в имени.
        /// </summary>
        public static bool IsNumberedKind(LogicNodeKind kind) =>
            IsExtraKind(kind) && kind != LogicNodeKind.TvSetup;

        /// <summary>
        /// Поля ноды по типу.
        /// </summary>
        public static IReadOnlyList<ExtraFieldDefinition> GetFields(
            LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.Can1Out or LogicNodeKind.Can2Out => CanOutFields,
            LogicNodeKind.Peak => PeakFields,
            LogicNodeKind.Math => MathFields,
            LogicNodeKind.Memory => MemoryFields,
            LogicNodeKind.Led => LedFields,
            LogicNodeKind.TvSetup => TvSetupFields,
            _ => Array.Empty<ExtraFieldDefinition>()
        };

        /// <summary>
        /// Имя ноды: CAN_STREAM.1, PEAK.2, TV_SETUP и т.п.
        /// </summary>
        public static string FormatNodeName(LogicNodeKind kind, int number) =>
            kind switch
            {
                LogicNodeKind.CanStream => $"CAN_STREAM.{number}",
                LogicNodeKind.Can1Out => $"CAN1_OUT.{number}",
                LogicNodeKind.Can2Out => $"CAN2_OUT.{number}",
                LogicNodeKind.Peak => $"PEAK.{number}",
                LogicNodeKind.Math => $"MATH.{number}",
                LogicNodeKind.Memory => $"MEMORY.{number}",
                LogicNodeKind.Led => $"LED.{number}",
                LogicNodeKind.TvSetup => "TV_SETUP",
                _ => kind.ToString()
            };

        /// <summary>
        /// Разбирает имя ноды вида PEAK.3.
        /// </summary>
        public static bool TryParseNodeName(
            LogicNodeKind kind,
            string? command,
            out int number)
        {
            number = 0;
            string value = (command ?? "").Trim();
            string prefix = kind switch
            {
                LogicNodeKind.CanStream => "CAN_STREAM.",
                LogicNodeKind.Can1Out => "CAN1_OUT.",
                LogicNodeKind.Can2Out => "CAN2_OUT.",
                LogicNodeKind.Peak => "PEAK.",
                LogicNodeKind.Math => "MATH.",
                LogicNodeKind.Memory => "MEMORY.",
                LogicNodeKind.Led => "LED.",
                _ => ""
            };

            if (prefix.Length == 0 ||
                !value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return TryParseNumber(value[prefix.Length..], out number);
        }

        /// <summary>
        /// Номер ноды из поля или имени.
        /// </summary>
        public static int GetNumber(LogicNode node)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == NumberKey);

            if (field is not null &&
                TryParseNumber(field.Value, out int number))
            {
                return number;
            }

            return TryParseNodeName(node.Kind, node.Title, out int titleNumber)
                ? titleNumber
                : MinNumber;
        }

        /// <summary>
        /// Следующий свободный номер среди нод того же типа.
        /// </summary>
        public static int NextFreeNumber(
            IEnumerable<LogicNode> nodes,
            LogicNodeKind kind)
        {
            var used = new HashSet<int>(
                nodes.Where(node => node.Kind == kind)
                    .Select(GetNumber));

            for (int number = MinNumber; number <= MaxNumber; number++)
            {
                if (!used.Contains(number))
                    return number;
            }

            return MaxNumber;
        }

        /// <summary>
        /// Проверяет номер ноды.
        /// </summary>
        public static bool TryParseNumber(string? value, out int number) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out number) &&
            number >= MinNumber &&
            number <= MaxNumber;

        /// <summary>
        /// Приводит поля и порты ноды к актуальному виду.
        /// </summary>
        public static void EnsureFields(LogicNode node, int number)
        {
            var fields = new List<LogicField>();

            if (IsNumberedKind(node.Kind))
            {
                var numberField = GetOrCreateField(
                    node,
                    NumberKey,
                    "Номер",
                    LogicFieldType.Number);
                numberField.Value = number.ToString(
                    CultureInfo.InvariantCulture);
                fields.Add(numberField);
            }

            foreach (var definition in GetFields(node.Kind))
            {
                var field = GetOrCreateField(
                    node,
                    definition.Key,
                    definition.Label,
                    definition.FieldType);

                field.Label = definition.Label;
                field.FieldType = definition.FieldType;

                if (definition.Options is not null)
                    field.Options = definition.Options.ToList();

                field.Value = NormalizeValue(definition, field.Value);
                fields.Add(field);
            }

            node.Fields.Clear();
            node.Fields.AddRange(fields);
        }

        /// <summary>
        /// Создаёт входные и выходные порты ноды.
        /// </summary>
        public static void EnsurePorts(LogicNode node)
        {
            node.Inputs.Clear();
            node.Outputs.Clear();

            switch (node.Kind)
            {
                case LogicNodeKind.CanStream:
                    for (int bit = StreamBitCount - 1; bit >= 0; bit--)
                    {
                        node.Inputs.Add(new LogicPort
                        {
                            Id = $"{BitPortPrefix}{bit}",
                            Name = $"BIT_{bit}",
                            ValueType = LogicValueType.Logical
                        });
                    }

                    AddNumericOutput(node);
                    break;

                case LogicNodeKind.Can1Out:
                case LogicNodeKind.Can2Out:
                    AddLogicalInput(node, LogicState.EnablePortId, "ENABLE");
                    AddNumericInput(node, LogicState.InputPortId, "INPUT");
                    break;

                case LogicNodeKind.Peak:
                    AddLogicalInput(node, LogicState.EnablePortId, "ENABLE");
                    AddNumericInput(node, LogicState.InputPortId, "INPUT");
                    AddLogicalInput(node, LogicState.ResetPortId, "RESET");
                    AddNumericOutput(node);
                    break;

                case LogicNodeKind.Math:
                    AddNumericOutput(node);
                    break;

                case LogicNodeKind.Memory:
                    AddLogicalInput(node, WritePortId, "WRITE");
                    AddNumericInput(node, LogicState.InputPortId, "INPUT");
                    AddNumericOutput(node);
                    break;

                case LogicNodeKind.Led:
                    AddLogicalInput(node, LogicState.EnablePortId, "ENABLE");
                    break;

                case LogicNodeKind.TvSetup:
                    AddLogicalInput(node, LogicState.EnablePortId, "ENABLE");
                    break;
            }
        }

        /// <summary>
        /// Применяет значение поля с проверкой.
        /// </summary>
        public static bool TrySetField(
            LogicNode node,
            LogicField field,
            string? value,
            out string error)
        {
            error = "";
            string text = (value ?? "").Trim();

            if (field.Key == NumberKey)
            {
                if (!TryParseNumber(text, out int number))
                {
                    error = $"Номер — целое от {MinNumber} до {MaxNumber}.";
                    return false;
                }

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                node.Title = FormatNodeName(node.Kind, number);
                return true;
            }

            var definition = GetFields(node.Kind)
                .FirstOrDefault(item => item.Key == field.Key);

            if (definition is null)
            {
                field.Value = text;
                return true;
            }

            switch (definition.FieldType)
            {
                case LogicFieldType.Number:
                    if (!double.TryParse(
                            text,
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out double numberValue))
                    {
                        error = $"{definition.Label}: нужно число.";
                        return false;
                    }

                    if (!ValidateNumber(definition.Key, numberValue, out error))
                        return false;

                    field.Value = text;
                    return true;

                case LogicFieldType.Boolean:
                    field.Value = IsTrue(text) ? "1" : "0";
                    return true;

                case LogicFieldType.Enum:
                {
                    string? option = definition.Options?
                        .FirstOrDefault(item => string.Equals(
                            item,
                            text,
                            StringComparison.OrdinalIgnoreCase));

                    if (option is null)
                    {
                        error = $"{definition.Label}: недопустимое значение.";
                        return false;
                    }

                    field.Value = option;
                    return true;
                }

                case LogicFieldType.Color:
                    if (!TryNormalizeHex(text, 6, out string color))
                    {
                        error = "Цвет: HEX от 000000 до FFFFFF.";
                        return false;
                    }

                    field.Value = color;
                    return true;

                default:
                    if (definition.Key == StdIdKey)
                    {
                        if (!TryNormalizeStdId(text, out string id))
                        {
                            error = "STD_ID: HEX от 0 до 1FFFFFFF.";
                            return false;
                        }

                        field.Value = id;
                        return true;
                    }

                    field.Value = text;
                    return true;
            }
        }

        /// <summary>
        /// Значение поля или значение по умолчанию.
        /// </summary>
        public static string GetValue(
            LogicNode node,
            string key,
            string fallback)
        {
            var field = node.Fields.FirstOrDefault(item =>
                item.Key == key);

            return string.IsNullOrWhiteSpace(field?.Value)
                ? fallback
                : field.Value.Trim();
        }

        /// <summary>
        /// Логическое значение поля.
        /// </summary>
        public static bool GetBool(LogicNode node, string key) =>
            IsTrue(GetValue(node, key, "0"));

        /// <summary>
        /// Нормализует цвет к виду 0xRRGGBB.
        /// </summary>
        public static bool TryNormalizeHex(
            string? value,
            int digits,
            out string normalized)
        {
            normalized = "";
            string text = (value ?? "").Trim();

            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                text = text[2..];
            else if (text.StartsWith('#'))
                text = text[1..];

            if (text.Length != digits)
                return false;

            for (int i = 0; i < text.Length; i++)
            {
                if (!Uri.IsHexDigit(text[i]))
                    return false;
            }

            normalized = "0x" + text.ToUpperInvariant();
            return true;
        }

        /// <summary>
        /// Нормализует CAN ID к виду 0x000.
        /// </summary>
        public static bool TryNormalizeStdId(
            string? value,
            out string normalized)
        {
            normalized = "";
            string text = (value ?? "").Trim();

            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                text = text[2..];
            else if (text.StartsWith('#'))
                text = text[1..];

            if (text.Length is < 1 or > 8)
                return false;

            for (int i = 0; i < text.Length; i++)
            {
                if (!Uri.IsHexDigit(text[i]))
                    return false;
            }

            normalized = "0x" + text.ToUpperInvariant().PadLeft(3, '0');
            return true;
        }

        /// <summary>
        /// Индекс бита из ID порта bit_N.
        /// </summary>
        public static bool TryGetBitIndex(string portId, out int bit)
        {
            bit = 0;

            if (!portId.StartsWith(BitPortPrefix, StringComparison.Ordinal))
                return false;

            return int.TryParse(
                portId[BitPortPrefix.Length..],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out bit);
        }

        private static LogicField GetOrCreateField(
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

        private static string NormalizeValue(
            ExtraFieldDefinition definition,
            string? value)
        {
            string text = (value ?? "").Trim();

            return definition.FieldType switch
            {
                LogicFieldType.Number =>
                    double.TryParse(
                        text,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double numberValue) &&
                    ValidateNumber(definition.Key, numberValue, out _)
                        ? text
                        : definition.DefaultValue,

                LogicFieldType.Boolean =>
                    IsTrue(text) ? "1" : "0",

                LogicFieldType.Enum =>
                    definition.Options?.FirstOrDefault(item =>
                        string.Equals(
                            item,
                            text,
                            StringComparison.OrdinalIgnoreCase))
                    ?? definition.DefaultValue,

                LogicFieldType.Color =>
                    TryNormalizeHex(
                        text,
                        6,
                        out string color)
                        ? color
                        : definition.DefaultValue,

                _ when definition.Key == StdIdKey =>
                    TryNormalizeStdId(text, out string id)
                        ? id
                        : definition.DefaultValue,

                _ => text.Length == 0
                    ? definition.DefaultValue
                    : text
            };
        }

        private static bool IsTrue(string? value) =>
            string.Equals(value?.Trim(), "1", StringComparison.Ordinal) ||
            string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

        private static bool ValidateNumber(
            string key,
            double value,
            out string error)
        {
            error = "";

            switch (key)
            {
                case DlcKey when value < 1 || value > 8:
                    error = "DLC — целое от 1 до 8.";
                    return false;

                case PeriodKey when value <= 0:
                    error = "Период должен быть больше нуля.";
                    return false;

                case StartPosKey when value < 0 || value > 7:
                    error = "START_POS — от 0 до 7.";
                    return false;

                case DividerKey when value == 0:
                    error = "Делитель не может быть нулём.";
                    return false;
            }

            return true;
        }

        private static void AddLogicalInput(
            LogicNode node,
            string id,
            string name) =>
            node.Inputs.Add(new LogicPort
            {
                Id = id,
                Name = name,
                ValueType = LogicValueType.Logical
            });

        private static void AddNumericInput(
            LogicNode node,
            string id,
            string name) =>
            node.Inputs.Add(new LogicPort
            {
                Id = id,
                Name = name,
                ValueType = LogicValueType.Numeric
            });

        private static void AddNumericOutput(LogicNode node) =>
            node.Outputs.Add(new LogicPort
            {
                Id = LogicState.ValuePortId,
                Name = "",
                ValueType = LogicValueType.Numeric
            });
    }
}
