// ============================================================================
// CanChannelCatalog.cs
// ============================================================================
// Справочник полей нод приёма CAN1_CHANNEL / CAN2_CHANNEL,
// значения по умолчанию и разбор значений.
// 
// Автор: Likus
// 08.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Описание поля CAN-канала.
    /// </summary>
    public sealed class CanFieldDefinition
    {
        /// <summary>
        /// Ключ поля внутри ноды.
        /// </summary>
        public string Key { get; init; } = "";

        /// <summary>
        /// Подпись поля в инспекторе.
        /// </summary>
        public string Label { get; init; } = "";

        /// <summary>
        /// Тип редактора поля.
        /// </summary>
        public LogicFieldType FieldType { get; init; }

        /// <summary>
        /// Значение по умолчанию.
        /// </summary>
        public string DefaultValue { get; init; } = "";

        /// <summary>
        /// Варианты для поля типа Enum.
        /// </summary>
        public IReadOnlyList<string> Options { get; init; } = Array.Empty<string>();
    }

    /// <summary>
    /// Справочник CAN-каналов: поля, значения по умолчанию и проверки.
    /// </summary>
    public static class CanChannelCatalog
    {
        /// <summary>Ключ поля номера канала.</summary>
        public const string ChannelKey = "channel";

        /// <summary>Ключ флага расширенных полей.</summary>
        public const string AdvancedKey = "advanced";

        /// <summary>Ключ поля STD_ID.</summary>
        public const string StdIdKey = "STD_ID";

        /// <summary>Ключ поля BYTE_ORDER.</summary>
        public const string ByteOrderKey = "BYTE_ORDER";

        /// <summary>Ключ поля START_POS.</summary>
        public const string StartPosKey = "START_POS";

        /// <summary>Ключ поля DATA_TYPE.</summary>
        public const string DataTypeKey = "DATA_TYPE";

        /// <summary>Ключ поля MULTIPLIER.</summary>
        public const string MultiplierKey = "MULTIPLIER";

        /// <summary>Ключ поля DIVIDER.</summary>
        public const string DividerKey = "DIVIDER";

        /// <summary>Ключ поля OFFSET.</summary>
        public const string OffsetKey = "OFFSET";

        /// <summary>Ключ поля DATA_MASK.</summary>
        public const string DataMaskKey = "DATA_MASK";

        /// <summary>Ключ поля FRAME_ID_POS.</summary>
        public const string FrameIdPosKey = "FRAME_ID_POS";

        /// <summary>Ключ поля FRAME_ID_MASK.</summary>
        public const string FrameIdMaskKey = "FRAME_ID_MASK";

        /// <summary>Ключ поля FRAME_ID.</summary>
        public const string FrameIdKey = "FRAME_ID";

        /// <summary>Ключ поля TIMEOUT.</summary>
        public const string TimeoutKey = "TIMEOUT";

        /// <summary>Ключ поля TIMEOUT_DATA_VALUE.</summary>
        public const string TimeoutDataValueKey = "TIMEOUT_DATA_VALUE";

        /// <summary>Максимальный номер канала.</summary>
        public const int MaxChannel = 999;

        /// <summary>Максимальный стандартный 11-битный ID.</summary>
        public const uint MaxStdId = 0x7FF;

        /// <summary>Максимальный расширенный 29-битный ID.</summary>
        public const uint MaxFrameId = 0x1FFFFFFF;

        /// <summary>Максимальная позиция бита.</summary>
        public const int MaxBitPosition = 63;

        /// <summary>Максимальный таймаут в миллисекундах.</summary>
        public const int MaxTimeout = 86_400_000;

        /// <summary>Поле номера канала.</summary>
        public static readonly CanFieldDefinition ChannelField = new()
        {
            Key = ChannelKey,
            Label = "Канал",
            FieldType = LogicFieldType.Number,
            DefaultValue = "1"
        };

        /// <summary>Флаг показа расширенных полей.</summary>
        public static readonly CanFieldDefinition AdvancedField = new()
        {
            Key = AdvancedKey,
            Label = "Расширенные поля",
            FieldType = LogicFieldType.Boolean,
            DefaultValue = "0"
        };

        /// <summary>Порядок байтов.</summary>
        public static IReadOnlyList<string> ByteOrders { get; } = new[] { "MS", "LS" };

        /// <summary>Типы данных CAN.</summary>
        public static IReadOnlyList<string> DataTypes { get; } = new[]
        {
            "BIT", "U8", "S8", "U16", "S16", "U32", "S32"
        };

        /// <summary>Основные поля канала.</summary>
        public static IReadOnlyList<CanFieldDefinition> BaseFields { get; } = new[]
        {
            new CanFieldDefinition
            {
                Key = StdIdKey,
                Label = "STD_ID",
                FieldType = LogicFieldType.Text,
                DefaultValue = "0x000"
            },
            new CanFieldDefinition
            {
                Key = ByteOrderKey,
                Label = "BYTE_ORDER",
                FieldType = LogicFieldType.Enum,
                DefaultValue = "MS",
                Options = ByteOrders
            },
            new CanFieldDefinition
            {
                Key = StartPosKey,
                Label = "START_POS",
                FieldType = LogicFieldType.Number,
                DefaultValue = "0"
            },
            new CanFieldDefinition
            {
                Key = DataTypeKey,
                Label = "DATA_TYPE",
                FieldType = LogicFieldType.Enum,
                DefaultValue = "U16",
                Options = DataTypes
            },
            new CanFieldDefinition
            {
                Key = MultiplierKey,
                Label = "MULTIPLIER",
                FieldType = LogicFieldType.Number,
                DefaultValue = "1"
            },
            new CanFieldDefinition
            {
                Key = DividerKey,
                Label = "DIVIDER",
                FieldType = LogicFieldType.Number,
                DefaultValue = "1"
            },
            new CanFieldDefinition
            {
                Key = OffsetKey,
                Label = "OFFSET",
                FieldType = LogicFieldType.Number,
                DefaultValue = "0"
            },
            new CanFieldDefinition
            {
                Key = DataMaskKey,
                Label = "DATA_MASK",
                FieldType = LogicFieldType.Text,
                DefaultValue = "0xFFFFFFFF"
            }
        };

        /// <summary>Расширенные поля: фильтр кадра и таймаут.</summary>
        public static IReadOnlyList<CanFieldDefinition> AdvancedFields { get; } = new[]
        {
            new CanFieldDefinition
            {
                Key = FrameIdPosKey,
                Label = "FRAME_ID_POS",
                FieldType = LogicFieldType.Number,
                DefaultValue = "0"
            },
            new CanFieldDefinition
            {
                Key = FrameIdMaskKey,
                Label = "FRAME_ID_MASK",
                FieldType = LogicFieldType.Text,
                DefaultValue = "0xFF"
            },
            new CanFieldDefinition
            {
                Key = FrameIdKey,
                Label = "FRAME_ID",
                FieldType = LogicFieldType.Text,
                DefaultValue = "0x000"
            },
            new CanFieldDefinition
            {
                Key = TimeoutKey,
                Label = "TIMEOUT",
                FieldType = LogicFieldType.Number,
                DefaultValue = "0"
            },
            new CanFieldDefinition
            {
                Key = TimeoutDataValueKey,
                Label = "TIMEOUT_DATA_VALUE",
                FieldType = LogicFieldType.Number,
                DefaultValue = "0"
            }
        };

        /// <summary>Все поля CAN-канала в порядке инспектора.</summary>
        public static IReadOnlyList<CanFieldDefinition> AllFields { get; } =
            new[] { ChannelField }
                .Concat(BaseFields)
                .Concat(new[] { AdvancedField })
                .Concat(AdvancedFields)
                .ToList();

        /// <summary>
        /// Является ли тип ноды каналом приёма CAN.
        /// </summary>
        public static bool IsCanKind(LogicNodeKind kind) =>
            kind is LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel;

        /// <summary>
        /// Номер шины CAN для типа ноды.
        /// </summary>
        public static int GetBusNumber(LogicNodeKind kind) =>
            kind == LogicNodeKind.Can2Channel ? 2 : 1;

        /// <summary>
        /// Имя ноды в нативном формате.
        /// </summary>
        public static string FormatNodeName(LogicNodeKind kind, int channel) =>
            $"CAN{GetBusNumber(kind)}_CHANNEL.{channel}";

        /// <summary>
        /// Разбирает имя вида CAN1_CHANNEL.N.
        /// </summary>
        public static bool TryParseNodeName(
            string? title,
            LogicNodeKind kind,
            out int channel)
        {
            channel = 0;

            string prefix = $"CAN{GetBusNumber(kind)}_CHANNEL.";
            string text = (title ?? "").Trim();

            if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            return TryParseChannel(text[prefix.Length..], out channel);
        }

        /// <summary>
        /// Проверяет номер канала.
        /// </summary>
        public static bool TryParseChannel(string? value, out int channel) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out channel) &&
            channel >= 1 &&
            channel <= MaxChannel;

        /// <summary>
        /// Находит поле по ключу.
        /// </summary>
        public static CanFieldDefinition? FindField(string? key) =>
            AllFields.FirstOrDefault(item => item.Key == key);

        /// <summary>
        /// Относится ли поле к расширенным.
        /// </summary>
        public static bool IsAdvancedField(string? key) =>
            AdvancedFields.Any(item => item.Key == key);

        /// <summary>
        /// Значение поля ноды или значение по умолчанию.
        /// </summary>
        public static string GetValue(LogicNode node, CanFieldDefinition definition) =>
            node.Fields.FirstOrDefault(item => item.Key == definition.Key)?.Value
            ?? definition.DefaultValue;

        /// <summary>
        /// Приводит значение поля к каноническому виду.
        /// </summary>
        public static bool TryNormalizeValue(
            CanFieldDefinition definition,
            string? value,
            out string normalized,
            out string error)
        {
            normalized = definition.DefaultValue;
            error = "";

            string text = (value ?? "").Trim();

            switch (definition.Key)
            {
                case AdvancedKey:
                {
                    if (text == "1" || text == "0")
                    {
                        normalized = text;
                        return true;
                    }

                    if (bool.TryParse(text, out bool flag))
                    {
                        normalized = flag ? "1" : "0";
                        return true;
                    }

                    error = "Ожидается флаг: включено или выключено.";
                    return false;
                }

                case ChannelKey:
                {
                    if (!TryParseChannel(text, out int channel))
                    {
                        error = $"Канал должен быть целым числом от 1 до {MaxChannel}.";
                        return false;
                    }

                    normalized = channel.ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                case StdIdKey:
                {
                    if (!TryParseHex(text, out uint id))
                    {
                        error = "STD_ID должен быть hex-числом, например 0x186.";
                        return false;
                    }

                    if (id > MaxStdId)
                    {
                        error = $"STD_ID должен быть в диапазоне 0x000…0x{MaxStdId:X}.";
                        return false;
                    }

                    normalized = FormatHex(id);
                    return true;
                }

                case DataMaskKey:
                case FrameIdMaskKey:
                {
                    if (!TryParseHex(text, out uint mask))
                    {
                        error = $"{definition.Key} должен быть hex-числом, например 0xFF.";
                        return false;
                    }

                    normalized = FormatHex(mask);
                    return true;
                }

                case FrameIdKey:
                {
                    if (!TryParseHex(text, out uint id))
                    {
                        error = "FRAME_ID должен быть hex-числом, например 0x000.";
                        return false;
                    }

                    if (id > MaxFrameId)
                    {
                        error = $"FRAME_ID должен быть в диапазоне 0x000…0x{MaxFrameId:X}.";
                        return false;
                    }

                    normalized = FormatHex(id);
                    return true;
                }

                case ByteOrderKey:
                case DataTypeKey:
                {
                    string? match = definition.Options.FirstOrDefault(option =>
                        string.Equals(option, text, StringComparison.OrdinalIgnoreCase));

                    if (match is null)
                    {
                        error = $"Допустимые значения {definition.Label}: " +
                                string.Join(", ", definition.Options) + ".";
                        return false;
                    }

                    normalized = match;
                    return true;
                }

                case StartPosKey:
                case FrameIdPosKey:
                {
                    if (!TryParseInteger(text, 0, MaxBitPosition, out int position))
                    {
                        error = $"{definition.Key} должен быть целым числом " +
                                $"от 0 до {MaxBitPosition}.";
                        return false;
                    }

                    normalized = position.ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                case TimeoutKey:
                {
                    if (!TryParseInteger(text, 0, MaxTimeout, out int timeout))
                    {
                        error = $"TIMEOUT должен быть целым числом от 0 до {MaxTimeout} мс.";
                        return false;
                    }

                    normalized = timeout.ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                case DividerKey:
                {
                    if (!TryParseNumber(text, out double divider) || divider == 0)
                    {
                        error = "DIVIDER должен быть числом, не равным нулю.";
                        return false;
                    }

                    normalized = FormatNumber(divider);
                    return true;
                }

                case MultiplierKey:
                case OffsetKey:
                case TimeoutDataValueKey:
                {
                    if (!TryParseNumber(text, out double number))
                    {
                        error = $"{definition.Key} должен быть числом.";
                        return false;
                    }

                    normalized = FormatNumber(number);
                    return true;
                }

                default:
                    normalized = text;
                    return true;
            }
        }

        /// <summary>
        /// Разбирает hex-число с необязательным префиксом 0x.
        /// </summary>
        public static bool TryParseHex(string? value, out uint result)
        {
            string text = (value ?? "").Trim();

            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                text = text[2..];

            return uint.TryParse(
                text,
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out result);
        }

        /// <summary>
        /// Форматирует hex-число в виде 0x186.
        /// </summary>
        public static string FormatHex(uint value) =>
            "0x" + value.ToString("X", CultureInfo.InvariantCulture);

        /// <summary>
        /// Разбирает число с точкой.
        /// </summary>
        public static bool TryParseNumber(string? value, out double result)
        {
            bool parsed = double.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out result);

            return parsed && double.IsFinite(result);
        }

        /// <summary>
        /// Форматирует число без лишних нулей.
        /// </summary>
        public static string FormatNumber(double value) =>
            (value == 0 ? 0d : value)
                .ToString("0.################", CultureInfo.InvariantCulture);

        private static bool TryParseInteger(
            string? value,
            int min,
            int max,
            out int result) =>
            int.TryParse(
                (value ?? "").Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out result) &&
            result >= min &&
            result <= max;
    }
}
