// ============================================================================
// TextBitmapCache.cs
// ============================================================================
// Кэш готовых изображений текста для TTF/OTF и .fon.
// Сама растеризация — в TextRasterizer, общем с экспортом.
// 
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media;
using SkiaSharp;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Fonts
{
    /// <summary>
    /// Кэш готовых изображений текста для TTF/OTF и .fon.
    /// </summary>
    public static class TextBitmapCache
    {
        private const int MaxEntries = 256;

        private static readonly Dictionary<string, Avalonia.Media.Imaging.Bitmap> Cache =
            new(StringComparer.Ordinal);

        private static readonly object CacheLock = new();

        /// <summary>
        /// Возвращает изображение текста или null, если шрифт недоступен.
        /// Размер изображения рассчитывается по самому тексту, а не по
        /// текущим Width/Height элемента: так картинка не зависит от того,
        /// успел ли элемент обновить авторазмер.
        /// </summary>
        public static Avalonia.Media.Imaging.Bitmap? Get(
            FontAsset font,
            string text,
            double fontSize,
            ColorAsset? color)
        {
            string key = font.IsFon
                ? $"{font.Id}|fon|{color?.Hex ?? ""}|{text}"
                : $"{font.Id}|{fontSize:0.##}|{color?.Hex ?? ""}|{text}";

            lock (CacheLock)
            {
                if (Cache.TryGetValue(key, out var cached))
                    return cached;

                if (Cache.Count >= MaxEntries)
                    Cache.Clear();
            }

            using var bitmap = TextRasterizer.Render(font, text, fontSize, color);

            if (bitmap is null)
                return null;

            var result = Encode(bitmap);

            lock (CacheLock)
            {
                Cache[key] = result;
            }

            return result;
        }

        /// <summary>
        /// Сбрасывает кэш.
        /// </summary>
        public static void Clear()
        {
            lock (CacheLock)
            {
                Cache.Clear();
            }
        }

        private static Avalonia.Media.Imaging.Bitmap Encode(SKBitmap bitmap)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100)
                ?? throw new InvalidOperationException("Не удалось закодировать текст в PNG.");
            using var stream = new MemoryStream(data.ToArray());

            return new Avalonia.Media.Imaging.Bitmap(stream);
        }
    }
}
