// ============================================================================
// FonFontReader.cs
// ============================================================================
// Чтение нативного растрового шрифта Dash7 (.fon).
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Fonts
{
    /// <summary>
    /// Читает .fon в модель FonFont.
    /// </summary>
    public static class FonFontReader
    {
        /// <summary>
        /// Пытается прочитать файл, возвращая null при любой ошибке.
        /// </summary>
        public static FonFont? TryLoad(string path)
        {
            try
            {
                return Load(path);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Читает файл .fon.
        /// </summary>
        public static FonFont Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Не указан путь к .fon.", nameof(path));

            if (!File.Exists(path))
                throw new FileNotFoundException($"Файл шрифта не найден: {path}", path);

            return Parse(File.ReadAllBytes(path));
        }

        /// <summary>
        /// Разбирает содержимое .fon.
        /// </summary>
        public static FonFont Parse(byte[] data)
        {
            if (data is null || data.Length < 8)
                throw new InvalidDataException("Файл .fon слишком короткий.");

            using var stream = new MemoryStream(data, writable: false);
            using var reader = new BinaryReader(stream);

            int version = reader.ReadUInt16();
            int size = reader.ReadUInt16();
            uint blockCountValue = reader.ReadUInt32();

            if (version != 4)
                throw new InvalidDataException($"Неизвестная версия .fon: {version}.");

            if (size <= 0 || size > 512)
                throw new InvalidDataException($"Некорректный размер шрифта: {size}.");

            if (blockCountValue == 0 || blockCountValue > 64)
                throw new InvalidDataException($"Некорректное число блоков .fon: {blockCountValue}.");

            int blockCount = (int)blockCountValue;
            var blockInfos = new List<(int First, int Last, uint Offset)>();

            for (int i = 0; i < blockCount; i++)
            {
                int first = reader.ReadUInt16();
                int last = reader.ReadUInt16();
                uint recordsOffset = reader.ReadUInt32();

                if (last < first)
                    throw new InvalidDataException("Некорректный диапазон символов в .fon.");

                blockInfos.Add((first, last, recordsOffset));
            }

            var rawGlyphs = new List<RawGlyph>();

            foreach (var block in blockInfos)
            {
                if (block.Offset > data.Length)
                    throw new InvalidDataException("Смещение таблицы глифов вне файла.");

                stream.Position = block.Offset;

                for (int codePoint = block.First; codePoint <= block.Last; codePoint++)
                {
                    if (stream.Position + 16 > data.Length)
                        throw new InvalidDataException("Таблица глифов .fon обрезана.");

                    int width = reader.ReadUInt16();
                    int height = reader.ReadUInt16();
                    short xOffset = reader.ReadInt16();
                    int yOffset = reader.ReadUInt16();
                    int advance = reader.ReadUInt16();
                    short encodedCharCode = reader.ReadInt16();
                    uint bitmapOffset = reader.ReadUInt32();

                    if (bitmapOffset > data.Length)
                        throw new InvalidDataException("Смещение битмапа вне файла .fon.");

                    rawGlyphs.Add(new RawGlyph(
                        codePoint,
                        Math.Max(1, width),
                        Math.Max(1, height),
                        xOffset,
                        yOffset,
                        advance,
                        encodedCharCode,
                        bitmapOffset));
                }
            }

            var ordered = rawGlyphs
                .OrderBy(g => g.BitmapOffset)
                .ThenBy(g => g.CodePoint)
                .ToList();

            var glyphs = new List<FonGlyph>(ordered.Count);

            for (int i = 0; i < ordered.Count; i++)
            {
                var raw = ordered[i];
                uint nextOffset = i + 1 < ordered.Count
                    ? ordered[i + 1].BitmapOffset
                    : (uint)data.Length;

                int length = nextOffset > raw.BitmapOffset
                    ? (int)(nextOffset - raw.BitmapOffset)
                    : 0;

                var glyphData = new byte[length];
                if (length > 0)
                    Array.Copy(data, raw.BitmapOffset, glyphData, 0, length);

                glyphs.Add(new FonGlyph(
                    raw.CodePoint,
                    raw.Width,
                    raw.Height,
                    raw.XOffset,
                    raw.YOffset,
                    raw.Advance,
                    raw.EncodedCharCode,
                    glyphData));
            }

            var blocks = blockInfos
                .Select(b => new FonBlock(b.First, b.Last))
                .ToList();

            return new FonFont(version, size, blocks, glyphs);
        }

        private readonly record struct RawGlyph(
            int CodePoint,
            int Width,
            int Height,
            short XOffset,
            int YOffset,
            int Advance,
            short EncodedCharCode,
            uint BitmapOffset);
    }
}
