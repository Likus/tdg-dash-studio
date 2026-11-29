// ============================================================================
// FonFontWriter.cs
// ============================================================================
// Запись нативного растрового шрифта Dash7 (.fon).
// 
// Автор: Likus
// 17.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Fonts
{
    /// <summary>
    /// Пишет .fon из модели FonFont.
    /// </summary>
    public static class FonFontWriter
    {
        /// <summary>
        /// Собирает файл .fon в байты.
        /// </summary>
        public static byte[] Write(FonFont font)
        {
            if (font is null)
                throw new ArgumentNullException(nameof(font));

            if (font.Blocks.Count == 0)
                throw new InvalidOperationException("У шрифта нет диапазонов символов.");

            int totalGlyphs = font.Blocks.Sum(b => b.Count);
            int headerSize = 8 + font.Blocks.Count * 8;
            int recordsSize = totalGlyphs * 16;
            int dataStart = headerSize + recordsSize;

            var records = new List<PreparedGlyph>(totalGlyphs);
            int currentOffset = dataStart;

            foreach (var block in font.Blocks)
            {
                for (int codePoint = block.FirstChar; codePoint <= block.LastChar; codePoint++)
                {
                    if (!font.TryGetGlyph(codePoint, out var glyph))
                        glyph = FonGlyph.CreateBlank(codePoint, 0);

                    byte[] data = NormalizeGlyphData(glyph);
                    records.Add(new PreparedGlyph(glyph, data, currentOffset));
                    currentOffset += data.Length;
                }
            }

            using var stream = new MemoryStream(currentOffset);
            using var writer = new BinaryWriter(stream);

            writer.Write((ushort)font.Version);
            writer.Write((ushort)font.Size);
            writer.Write((uint)font.Blocks.Count);

            int recordsOffset = headerSize;

            foreach (var block in font.Blocks)
            {
                writer.Write((ushort)block.FirstChar);
                writer.Write((ushort)block.LastChar);
                writer.Write((uint)recordsOffset);
                recordsOffset += block.Count * 16;
            }

            foreach (var record in records)
            {
                var glyph = record.Glyph;
                writer.Write((ushort)glyph.Width);
                writer.Write((ushort)glyph.Height);
                writer.Write((short)glyph.XOffset);
                writer.Write((ushort)glyph.YOffset);
                writer.Write((ushort)glyph.Advance);
                writer.Write(EncodeCharCode(glyph.CodePoint));
                writer.Write((uint)record.Offset);
            }

            foreach (var record in records)
                writer.Write(record.Data);

            writer.Flush();
            return stream.ToArray();
        }

        /// <summary>
        /// Сохраняет .fon в файл.
        /// </summary>
        public static void Save(FonFont font, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Не указан путь для .fon.", nameof(path));

            File.WriteAllBytes(path, Write(font));
        }

        /// <summary>
        /// Код символа в CP1251 как знаковый байт.
        /// </summary>
        public static short EncodeCharCode(int codePoint)
        {
            if (codePoint >= 0x20 && codePoint <= 0x7E)
                return (short)codePoint;

            if (codePoint >= 0x410 && codePoint <= 0x44F)
                return unchecked((sbyte)(0xC0 + (codePoint - 0x410)));

            if (codePoint == 0x0401)
                return unchecked((sbyte)0xA8);

            if (codePoint == 0x0451)
                return unchecked((sbyte)0xB8);

            return 0;
        }

        private static byte[] NormalizeGlyphData(FonGlyph glyph)
        {
            int expected = glyph.ExpectedDataLength;
            var data = new byte[expected];

            int copyLength = Math.Min(expected, glyph.Data.Length);
            if (copyLength > 0)
                Array.Copy(glyph.Data, data, copyLength);

            // Хвостовые нули не обрезаются. Панель читает stride × height
            // байт на глиф; если данных меньше, в нижние строки попадают
            // пиксели следующего глифа — на экране это выглядит как
            // отдельные точки под буквами. Оригинальный FontGen тоже
            // обрезает максимум один пустой байт, а мы писали полный размер.
            return data;
        }

        private readonly record struct PreparedGlyph(
            FonGlyph Glyph,
            byte[] Data,
            int Offset);
    }
}
