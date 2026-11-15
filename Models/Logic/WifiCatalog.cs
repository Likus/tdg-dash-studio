// ============================================================================
// WifiCatalog.cs
// ============================================================================
// Справочник ноды WIFI_SETUP: поля точки доступа и клиентской сети.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Описание поля WIFI_SETUP.
    /// </summary>
    public sealed class WifiFieldDefinition
    {
        /// <summary>Ключ поля в нативном тексте.</summary>
        public string Key { get; init; } = "";

        /// <summary>Подпись в инспекторе.</summary>
        public string Label { get; init; } = "";

        /// <summary>Тип редактора.</summary>
        public LogicFieldType FieldType { get; init; } = LogicFieldType.Text;

        /// <summary>Значение по умолчанию.</summary>
        public string DefaultValue { get; init; } = "";

        /// <summary>Заключать значение в кавычки при экспорте.</summary>
        public bool IsQuoted { get; init; }
    }

    /// <summary>
    /// Поля ноды настройки Wi-Fi.
    /// </summary>
    public static class WifiCatalog
    {
        /// <summary>Техническое имя ноды.</summary>
        public const string Title = "WIFI_SETUP";

        /// <summary>Поля в порядке нативного текста.</summary>
        public static IReadOnlyList<WifiFieldDefinition> Fields { get; } =
            new[]
            {
                new WifiFieldDefinition
                {
                    Key = "AP_SSID",
                    Label = "AP SSID",
                    DefaultValue = "TDG_DashV2"
                },
                new WifiFieldDefinition
                {
                    Key = "AP_PASSWORD",
                    Label = "AP пароль",
                    DefaultValue = "123456789"
                },
                new WifiFieldDefinition
                {
                    Key = "AP_CHANNEL",
                    Label = "AP канал",
                    FieldType = LogicFieldType.Number,
                    DefaultValue = "6"
                },
                new WifiFieldDefinition
                {
                    Key = "STA_SSID",
                    Label = "STA SSID",
                    DefaultValue = "TDG"
                },
                new WifiFieldDefinition
                {
                    Key = "STA_PASSWORD",
                    Label = "STA пароль",
                    DefaultValue = "123456789"
                },
                new WifiFieldDefinition
                {
                    Key = "STA_MAC_RANDOM",
                    Label = "Случайный MAC",
                    FieldType = LogicFieldType.Boolean,
                    DefaultValue = "0"
                },
                new WifiFieldDefinition
                {
                    Key = "HOST_NAME",
                    Label = "Имя хоста",
                    DefaultValue = "TDG_DashV2",
                    IsQuoted = true
                }
            };

        /// <summary>
        /// Приводит поля ноды к справочнику, не теряя введённые значения.
        /// </summary>
        public static void EnsureFields(LogicNode node)
        {
            var ordered = new List<LogicField>();

            foreach (var definition in Fields)
            {
                var field = node.Fields.FirstOrDefault(item =>
                    string.Equals(
                        item.Key,
                        definition.Key,
                        StringComparison.OrdinalIgnoreCase));

                if (field is null)
                {
                    field = new LogicField { Key = definition.Key };
                }

                field.Label = definition.Label;
                field.FieldType = definition.FieldType;

                if (string.IsNullOrWhiteSpace(field.Value))
                    field.Value = definition.DefaultValue;

                ordered.Add(field);
            }

            node.Fields.Clear();
            node.Fields.AddRange(ordered);
            node.Title = Title;
            node.Inputs.Clear();
            node.Outputs.Clear();
        }

        /// <summary>
        /// Значение поля или значение по умолчанию.
        /// </summary>
        public static string GetValue(LogicNode node, string key) =>
            node.Fields.FirstOrDefault(item => item.Key == key)?.Value
            ?? Fields.FirstOrDefault(item => item.Key == key)?.DefaultValue
            ?? "";

        /// <summary>
        /// Строка WIFI_SETUP для нативного текста.
        /// </summary>
        public static string FormatLine(LogicNode node)
        {
            var parts = new List<string>();

            foreach (var definition in Fields)
            {
                string value = Sanitize(GetValue(node, definition.Key));

                if (definition.IsQuoted)
                    value = $"\"{value.Replace("\"", "'")}\"";

                parts.Add($"{definition.Key}:{value}");
            }

            return $"{Title}={string.Join("|", parts)};";
        }

        private static string Sanitize(string? value) =>
            (value ?? "")
                .Replace("|", " ")
                .Replace(";", " ")
                .Trim();
    }
}
