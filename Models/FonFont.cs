// ============================================================================
// FonFont.cs
// ============================================================================
// Модель нативного растрового шрифта Dash7 (.fon).
// Глифы хранятся как 4bpp-битмапы, размер шрифта запечён в файл.
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Диапазон символов в .fon.
    /// </summary>
    public sealed class FonBlock
    {
        public int FirstChar { get; }
        public int LastChar { get; }

        public FonBlock(int firstChar, int lastChar)
        {
            if (lastChar < firstChar)
                throw new ArgumentOutOfRangeException(nameof(lastChar));

            FirstChar = firstChar;
            LastChar = lastChar;
        }

        public int Count => LastChar - FirstChar + 1;
    }

    /// <summary>
    /// Глиф .fon: метрики и 4bpp-битмап.
    /// </summary>
    public sealed class FonGlyph
    {
        public int CodePoint { get; }
        public int Width { get; }
        public int Height { get; }
        public int XOffset { get; }
        public int YOffset { get; }
        public int Advance { get; }
        public short EncodedCharCode { get; }

        /// <summary>
        /// Упакованные пиксели: 4 бита на пиксель, старший полубайт первый.
        /// </summary>
        public byte[] Data { get; }

        public int Stride => (Width + 1) / 2;
        public int ExpectedDataLength => Stride * Height;

        public FonGlyph(
            int codePoint,
            int width,
            int height,
            int xOffset,
            int yOffset,
            int advance,
            short encodedCharCode,
            byte[] data)
        {
            CodePoint = codePoint;
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            XOffset = xOffset;
            YOffset = Math.Max(0, yOffset);
            Advance = Math.Max(0, advance);
            EncodedCharCode = encodedCharCode;
            Data = data ?? Array.Empty<byte>();
        }

        /// <summary>
        /// Возвращает яркость пикселя 0–15.
        /// </summary>
        public byte GetAlpha(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return 0;

            int index = y * Stride + x / 2;
            if (index < 0 || index >= Data.Length)
                return 0;

            byte value = Data[index];
            return (x & 1) == 0
                ? (byte)(value >> 4)
                : (byte)(value & 0x0F);
        }

        /// <summary>
        /// Пустой глиф (например, для отсутствующего символа).
        /// </summary>
        public static FonGlyph CreateBlank(int codePoint, short encodedCharCode, int advance = 0)
        {
            return new FonGlyph(
                codePoint,
                1,
                1,
                0,
                0,
                advance,
                encodedCharCode,
                new byte[] { 0 });
        }
    }

    /// <summary>
    /// Готовая маска текста: 8-битная альфа для каждого пикселя.
    /// </summary>
    public sealed class FonTextMask
    {
        public int Width { get; }
        public int Height { get; }
        public byte[] Alpha { get; }

        public FonTextMask(int width, int height, byte[] alpha)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            Alpha = alpha;
        }
    }

    /// <summary>
    /// Разобранный .fon.
    /// </summary>
    public sealed class FonFont
    {
        private readonly Dictionary<int, FonGlyph> _glyphs;
        private readonly HashSet<int> _missingCodePoints;

        public int Version { get; }
        public int Size { get; }
        public IReadOnlyList<FonBlock> Blocks { get; }

        public FonFont(
            int version,
            int size,
            IEnumerable<FonBlock> blocks,
            IEnumerable<FonGlyph> glyphs,
            IEnumerable<int>? missingCodePoints = null)
        {
            Version = version;
            Size = Math.Max(1, size);
            Blocks = blocks.ToList();
            _glyphs = glyphs.ToDictionary(g => g.CodePoint);
            _missingCodePoints = missingCodePoints?.ToHashSet() ?? new HashSet<int>();
        }

        public bool TryGetGlyph(int codePoint, out FonGlyph glyph) =>
            _glyphs.TryGetValue(codePoint, out glyph!);

        /// <summary>
        /// Считает размер строки по advance и нижним границам глифов.
        /// </summary>
        public (int Width, int Height) MeasureText(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return (1, 1);

            int width = 0;
            int height = 1;

            foreach (char c in text)
            {
                if (TryGetGlyph(c, out var glyph))
                {
                    width += glyph.Advance;
                    height = Math.Max(height, glyph.YOffset + glyph.Height);
                }
                else
                {
                    width += Math.Max(1, Size / 2);
                    height = Math.Max(height, Size);
                }
            }

            return (Math.Max(1, width), Math.Max(1, height));
        }

        /// <summary>
        /// Символы строки, которых нет в шрифте.
        /// </summary>
        public IReadOnlyList<char> GetMissingCharacters(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<char>();

            return text
                .Where(c => !_glyphs.ContainsKey(c) || _missingCodePoints.Contains(c))
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// Раскладывает строку в маску по альфа-каналу.
        /// </summary>
        public FonTextMask RenderMask(string? text)
        {
            var (width, height) = MeasureText(text);
            var alpha = new byte[width * height];

            if (string.IsNullOrEmpty(text))
                return new FonTextMask(width, height, alpha);

            int penX = 0;

            foreach (char c in text)
            {
                if (!TryGetGlyph(c, out var glyph))
                {
                    penX += Math.Max(1, Size / 2);
                    continue;
                }

                for (int y = 0; y < glyph.Height; y++)
                {
                    int targetY = glyph.YOffset + y;
                    if (targetY < 0 || targetY >= height)
                        continue;

                    for (int x = 0; x < glyph.Width; x++)
                    {
                        byte value = glyph.GetAlpha(x, y);
                        if (value == 0)
                            continue;

                        int targetX = penX + glyph.XOffset + x;
                        if (targetX < 0 || targetX >= width)
                            continue;

                        int index = targetY * width + targetX;
                        byte alphaValue = (byte)Math.Min(255, value * 17);
                        if (alphaValue > alpha[index])
                            alpha[index] = alphaValue;
                    }
                }

                penX += glyph.Advance;
            }

            return new FonTextMask(width, height, alpha);
        }
    }
}
