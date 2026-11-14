// ============================================================================
// ElementCloner.cs
// ============================================================================
// Глубокая копия элемента с новым идентификатором.
// Используется для копирования, вставки и дублирования на холсте.
// 
// Автор: Likus
// 14.11.2026
// ============================================================================

using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Serialization;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Создаёт независимые копии элементов.
    /// </summary>
    public static class ElementCloner
    {
        /// <summary>
        /// Копирует элемент со всеми свойствами и выдаёт новый ID.
        /// </summary>
        public static Element Clone(Element source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            // Сериализация уже знает все наследники, поэтому копия
            // не зависит от типа элемента. Меняем только ID,
            // чтобы копия не конфликтовала с оригиналом.
            var json = JsonSerializer.Serialize(source, source.GetType());
            var node = JsonNode.Parse(json)?.AsObject()
                ?? throw new InvalidOperationException("Не удалось скопировать элемент.");

            node[nameof(Element.Id)] = Guid.NewGuid().ToString("N");

            var options = new JsonSerializerOptions();
            return ElementJsonConverter.ReadElement(
                JsonSerializer.SerializeToElement(node),
                options);
        }
    }
}
