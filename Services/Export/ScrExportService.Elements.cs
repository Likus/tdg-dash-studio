// ============================================================================
// ScrExportService.Part2.cs
// ============================================================================
// Часть partial-класса ScrExportService.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SkiaSharp;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services.Baking;
using tdg_dash_studio.Services.Fonts;

namespace tdg_dash_studio.Services.Export
{
    public sealed partial class ScrExportService
    {
        private static StringBuilder StartCommand(
            string commandName,
            Element element,
            int x,
            int y)
        {
            var builder = new StringBuilder();
            builder.Append(commandName).Append("=PAGE:").Append(element.Page);
            builder.Append("|ENABLE:")
                .Append(string.IsNullOrWhiteSpace(element.EnableExpression)
                    ? "HI"
                    : element.EnableExpression.Trim());

            if (!string.IsNullOrWhiteSpace(element.Group))
                builder.Append("|GROUP:").Append(Quote(element.Group));

            builder.Append("|X:").Append(x);
            builder.Append("|Y:").Append(y);
            return builder;
        }

        private static string Quote(string value)
        {
            var escaped = value
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\"", "\\\"", StringComparison.Ordinal);

            return $"\"{escaped}\"";
        }

        private static bool IsZeroRotation(double rotation)
        {
            double normalized = rotation % 360.0;
            if (normalized < 0) normalized += 360.0;
            return normalized < 0.01 || normalized > 359.99;
        }

        private static bool AreFinite(params double[] values)
        {
            foreach (double value in values)
            {
                if (double.IsNaN(value) || double.IsInfinity(value))
                    return false;
            }

            return true;
        }

        private static string FormatNumber(double value) =>
            value.ToString("0.000000", CultureInfo.InvariantCulture);

        private static int RoundToInt(double value) =>
            (int)Math.Round(value, MidpointRounding.AwayFromZero);

        private static string AlignmentCode(TextAlignment alignment) => alignment switch
        {
            // В нативном формате подписи L/R означают сторону, С КОТОРОЙ
            // находится текст относительно X:
            // L — текст слева от X, R — текст справа от X.
            // В редакторе Left — текст справа от X, Right — слева.
            TextAlignment.Center => "C",
            TextAlignment.Right => "L",
            _ => "R"
        };

        private static string? DigitFormatCode(DigitFormat format) => format switch
        {
            DigitFormat.Numeric => null,
            DigitFormat.TimeMinutes => "(XX:XX)",
            DigitFormat.TimeSeconds => "(XX:XX:XX)",
            DigitFormat.TimeDetailed => "(X:XX.XXX)",
            DigitFormat.Data => "(XX/XX/XX)",
            DigitFormat.MinSecMs => "(MIN/SEC/MS)",
            _ => null
        };

        /// <summary>
        /// Завершает команду и добавляет имя элемента комментарием.
        /// Родное приложение читает этот комментарий как имя элемента.
        /// </summary>
        private static string FinishCommand(StringBuilder builder, Element element)
        {
            builder.Append(';');

            string name = (element.Name ?? "").Trim()
                .Replace("\r", " ", StringComparison.Ordinal)
                .Replace("\n", " ", StringComparison.Ordinal);

            if (name.Length > 0)
                builder.Append("//").Append(name);

            return builder.ToString();
        }

        private static string Describe(Element element) =>
            $"{element.Type} «{element.Name}»";

        /// <summary>
        /// Состояние сборки одного экспорта.
        /// </summary>
        private sealed class ExportContext
        {
            private readonly AssetLibrary _assets;
            private readonly HashSet<string> _fileNames = new(StringComparer.OrdinalIgnoreCase);

            public ExportContext(AssetLibrary assets)
            {
                _assets = assets;
            }

            public List<string> Errors { get; } = new();
            public List<string> Warnings { get; } = new();
            public int ElementsExported { get; set; }

            public Dictionary<string, int> ImageIndexByKey { get; } =
                new(StringComparer.Ordinal);

            public List<(int Index, string FileName)> ImageLoads { get; } = new();

            public Dictionary<string, int> ColorIndexById { get; } =
                new(StringComparer.Ordinal);

            public List<(int Index, string Hex)> ColorLoads { get; } = new();

            public Dictionary<string, int> FontIndexByKey { get; } =
                new(StringComparer.Ordinal);

            public List<(int Index, string FileName)> FontLoads { get; } = new();

            private Dictionary<string, FonFont> GeneratedFonts { get; } =
                new(StringComparer.Ordinal);

            public List<(string Name, byte[] Data)> Files { get; } = new();

            public ImageAsset? RequireImage(string assetId, Element element)
            {
                if (string.IsNullOrWhiteSpace(assetId))
                {
                    Fail(element, "не выбрано изображение.");
                    return null;
                }

                var asset = _assets.FindImageById(assetId);
                if (asset is null)
                    Fail(element, $"изображение с ID {assetId} не найдено в библиотеке.");

                return asset;
            }

            public ColorAsset? RequireColor(string assetId, Element element)
            {
                if (string.IsNullOrWhiteSpace(assetId))
                {
                    Fail(element, "не выбран цвет.");
                    return null;
                }

                var asset = _assets.FindColorById(assetId);
                if (asset is null)
                    Fail(element, $"цвет с ID {assetId} не найден в библиотеке.");

                return asset;
            }

            public FontAsset? RequireFont(string assetId, Element element)
            {
                if (string.IsNullOrWhiteSpace(assetId))
                {
                    Fail(element, "не выбран шрифт.");
                    return null;
                }

                var asset = _assets.FindFontById(assetId);
                if (asset is null)
                {
                    Fail(element, $"шрифт с ID {assetId} не найден в библиотеке.");
                    return null;
                }

                if (string.IsNullOrWhiteSpace(asset.FullPath) || !File.Exists(asset.FullPath))
                {
                    Fail(element, $"файл шрифта не найден: \"{asset.FileName}\".");
                    return null;
                }

                if (asset.IsFon && asset.FonFont is null)
                {
                    Fail(element, $"не удалось прочитать .fon: \"{asset.FileName}\".");
                    return null;
                }

                return asset;
            }

            public int AddImage(string key, string fileName, byte[] data)
            {
                if (ImageIndexByKey.TryGetValue(key, out int existing))
                    return existing;

                int index = ImageLoads.Count + 1;
                string uniqueName = MakeUniqueFileName(fileName);

                ImageIndexByKey[key] = index;
                ImageLoads.Add((index, uniqueName));
                Files.Add((uniqueName, data));

                return index;
            }

            public int AddBakedImage(BakedImage baked, string fallbackId)
            {
                string keySource = string.IsNullOrEmpty(baked.CacheKey)
                    ? fallbackId
                    : baked.CacheKey;

                string key = $"bake:{keySource}";
                string shortKey = keySource.Length >= 16 ? keySource[..16] : keySource;
                string fileName = $"bake_{shortKey}.png";

                return AddImage(key, fileName, baked.Data);
            }

            public int AddBakedPivotImage(BakedPivotImage baked, string fallbackId)
            {
                string keySource = string.IsNullOrEmpty(baked.CacheKey)
                    ? fallbackId
                    : baked.CacheKey;

                string key = $"bake:{keySource}";
                string shortKey = keySource.Length >= 16 ? keySource[..16] : keySource;
                string fileName = $"bake_{shortKey}.png";

                return AddImage(key, fileName, baked.Data);
            }

            public int AddColor(ColorAsset color)
            {
                if (ColorIndexById.TryGetValue(color.Id, out int existing))
                    return existing;

                string hex = NormalizeColorHex(color.Hex);
                int index = ColorLoads.Count + 1;

                ColorIndexById[color.Id] = index;
                ColorLoads.Add((index, hex));

                return index;
            }

            public int AddFonAsset(FontAsset font)
            {
                if (string.IsNullOrWhiteSpace(font.FullPath) || !File.Exists(font.FullPath))
                {
                    throw new FileNotFoundException(
                        $"Файл шрифта не найден: \"{font.FileName}\".",
                        font.FullPath);
                }

                byte[] data = File.ReadAllBytes(font.FullPath);
                return AddFontFile($"asset:{font.Id}", $"{font.Id}.fon", data);
            }

            public (int Index, FonFont Font) AddGeneratedFon(FontAsset font, int size)
            {
                string key = $"gen:{font.Id}:{size}";

                if (GeneratedFonts.TryGetValue(key, out var cached) &&
                    FontIndexByKey.TryGetValue(key, out int cachedIndex))
                {
                    return (cachedIndex, cached);
                }

                var generated = FonFontGenerator.Generate(font.FullPath, size);
                byte[] data = FonFontWriter.Write(generated);
                int index = AddFontFile(key, $"{font.Id}_{size}.fon", data);

                GeneratedFonts[key] = generated;
                return (index, generated);
            }

            private int AddFontFile(string key, string fileName, byte[] data)
            {
                if (FontIndexByKey.TryGetValue(key, out int existing))
                    return existing;

                int index = FontLoads.Count + 1;
                string uniqueName = MakeUniqueFileName(fileName);

                FontIndexByKey[key] = index;
                FontLoads.Add((index, uniqueName));
                Files.Add((uniqueName, data));

                return index;
            }

            public void Fail(Element element, string message) =>
                Errors.Add($"{Describe(element)}: {message}");

            private string MakeUniqueFileName(string fileName)
            {
                if (_fileNames.Add(fileName))
                    return fileName;

                string baseName = Path.GetFileNameWithoutExtension(fileName);
                string extension = Path.GetExtension(fileName);
                int number = 2;

                string candidate;
                do
                {
                    candidate = $"{baseName}_{number}{extension}";
                    number++;
                }
                while (!_fileNames.Add(candidate));

                return candidate;
            }

            private static string NormalizeColorHex(string? hex)
            {
                string value = (hex ?? "").Trim();
                if (value.StartsWith("#", StringComparison.Ordinal))
                    value = value[1..];

                if (value.Length == 6)
                    value = "FF" + value;

                if (value.Length != 8 ||
                    !uint.TryParse(
                        value,
                        NumberStyles.HexNumber,
                        CultureInfo.InvariantCulture,
                        out _))
                {
                    throw new InvalidOperationException(
                        $"Неверный HEX-код цвета: \"{hex}\".");
                }

                return "0x" + value.ToUpperInvariant();
            }
        }
    }
}
