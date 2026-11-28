// ============================================================================
// ColorHexService.cs
// ============================================================================
// Проверка и нормализация HEX-значений цветов.
// Цвета в библиотеке общие: один ColorAsset используется многими элементами,
// поэтому формат значения должен быть строгим и предсказуемым.
//
// Поддерживаются #RRGGBB и #AARRGGBB (альфа-канал впереди).
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Проверка и нормализация HEX-цветов.
    /// </summary>
    public static class ColorHexService
    {
        /// <summary>
        /// Приводит значение к виду #RRGGBB или #AARRGGBB.
        /// </summary>
        /// <param name="input">Пользовательский ввод, знак # необязателен.</param>
        /// <param name="normalized">Нормализованное значение в верхнем регистре.</param>
        /// <returns>True, если значение корректно.</returns>
        public static bool TryNormalize(string? input, out string normalized)
        {
            normalized = "";

            if (string.IsNullOrWhiteSpace(input))
                return false;

            string value = input.Trim();

            if (!value.StartsWith('#'))
                value = "#" + value;

            if (value.Length != 7 && value.Length != 9)
                return false;

            for (int i = 1; i < value.Length; i++)
            {
                if (!Uri.IsHexDigit(value[i]))
                    return false;
            }

            normalized = value.ToUpperInvariant();
            return true;
        }
    }
}
