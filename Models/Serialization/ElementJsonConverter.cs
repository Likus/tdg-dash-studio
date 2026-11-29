// ============================================================================
// ElementJsonConverter.cs
// ============================================================================
// Полиморфная сериализация элементов: тип берётся из поля Type.
// 
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models.Serialization
{
    /// <summary>
    /// Читает и пишет конкретный наследник <see cref="Element"/> по полю Type.
    /// </summary>
    public sealed class ElementJsonConverter : JsonConverter<Element>
    {
        /// <inheritdoc />
        public override Element? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return ReadElement(document.RootElement, options);
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, Element value, JsonSerializerOptions options)
        {
            JsonSerializer.Serialize(writer, value, value.GetType(), options);
        }

        /// <summary>
        /// Создаёт конкретный элемент по JSON-объекту.
        /// </summary>
        public static Element ReadElement(JsonElement root, JsonSerializerOptions options)
        {
            if (!root.TryGetProperty(nameof(Element.Type), out var typeProperty))
            {
                throw new JsonException("В элементе отсутствует поле Type.");
            }

            ElementType type = typeProperty.ValueKind switch
            {
                JsonValueKind.Number => (ElementType)typeProperty.GetInt32(),
                JsonValueKind.String => Enum.Parse<ElementType>(
                    typeProperty.GetString() ?? string.Empty, ignoreCase: true),
                _ => throw new JsonException("Поле Type имеет недопустимый формат.")
            };

            Element element = type switch
            {
                ElementType.Rectangle => new RectangleElement(),
                ElementType.Image => new ImageElement(),
                ElementType.Pictogram => new PictogramElement(),
                ElementType.Text => new TextElement(),
                ElementType.Arrow => new ArrowElement(),
                ElementType.BarT => new BarTElement(),
                ElementType.BarL => new BarLElement(),
                ElementType.BarS => new BarSElement(),
                ElementType.Digit => new DigitElement(),
                ElementType.Ticks => new TicksElement(),
                _ => throw new JsonException($"Тип элемента {type} ещё не реализован.")
            };

            var result = JsonSerializer.Deserialize(root.GetRawText(), element.GetType(), options)
                as Element;

            return result ?? throw new JsonException($"Не удалось прочитать элемент типа {type}.");
        }
    }

    /// <summary>
    /// Сериализует список элементов с учётом конкретных наследников.
    /// </summary>
    public sealed class ElementListJsonConverter : JsonConverter<List<Element>>
    {
        private readonly Action<int, string>? _onElementSkipped;

        /// <summary>
        /// Создаёт конвертер без обработчика пропусков: первый битый
        /// элемент прерывает загрузку.
        /// </summary>
        public ElementListJsonConverter()
        {
        }

        /// <summary>
        /// Создаёт конвертер, который пропускает битые элементы и
        /// сообщает о каждом через <paramref name="onElementSkipped"/>
        /// (индекс элемента и причина).
        /// </summary>
        public ElementListJsonConverter(Action<int, string> onElementSkipped)
        {
            _onElementSkipped = onElementSkipped
                ?? throw new ArgumentNullException(nameof(onElementSkipped));
        }

        /// <inheritdoc />
        public override List<Element>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;

            using var document = JsonDocument.ParseValue(ref reader);
            var result = new List<Element>();
            int index = 0;

            foreach (var item in document.RootElement.EnumerateArray())
            {
                try
                {
                    result.Add(ElementJsonConverter.ReadElement(item, options));
                }
                catch (Exception ex) when (IsElementError(ex))
                {
                    // Без обработчика сохраняем прежнее поведение:
                    // битый элемент делает проект нечитаемым.
                    if (_onElementSkipped is null)
                        throw;

                    _onElementSkipped(index, DescribeElement(item, ex));
                }

                index++;
            }

            return result;
        }

        private static bool IsElementError(Exception exception) =>
            exception is JsonException
                or NotSupportedException
                or InvalidOperationException
                or FormatException
                or ArgumentException
                or OverflowException;

        private static string DescribeElement(JsonElement item, Exception exception)
        {
            string name = "";

            if (item.ValueKind == JsonValueKind.Object &&
                item.TryGetProperty(nameof(Element.Name), out var nameProperty) &&
                nameProperty.ValueKind == JsonValueKind.String)
            {
                string? value = nameProperty.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    name = $" «{value}»";
            }

            return name.Length > 0
                ? $"Элемент{name} пропущен: {exception.Message}"
                : $"Элемент пропущен: {exception.Message}";
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, List<Element> value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();

            foreach (var element in value)
            {
                JsonSerializer.Serialize(writer, element, element.GetType(), options);
            }

            writer.WriteEndArray();
        }
    }
}
