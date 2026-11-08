// ============================================================================
// ScrImportService.cs
// ============================================================================
// Маппинг разобранного scr.txt в новый проект:
// ассеты, страницы и элементы. Логика/CAN и ресурсы System/ — следующие шаги.
// 
// Автор: Likus
// 08.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using SkiaSharp;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services.Fonts;

namespace tdg_dash_studio.Services.Import
{
    /// <summary>
    /// Создаёт данные нового проекта из scr.txt.
    /// </summary>
    public sealed class ScrImportService
    {
        private static readonly string[] CommonFields =
        {
            "PAGE", "ENABLE", "GROUP", "X", "Y"
        };

        private static readonly string[] TextFields =
        {
            "ALIGNMENT", "COLOUR", "FONT", "TEXT"
        };

        private static readonly string[] DigitFields =
        {
            "ALIGNMENT", "FORMAT", "COLOUR", "FONT", "INPUT", "DPS"
        };

        private static readonly string[] ArrowFields =
        {
            "IMAGE", "XC", "YC", "FIRST_ANGLE", "LAST_ANGLE",
            "FIRST_INPUT", "LAST_INPUT", "INPUT"
        };

        private static readonly string[] BarTFields =
        {
            "TYPE", "W", "IMAGE", "FIRST_INPUT", "LAST_INPUT", "INPUT", "COLOUR"
        };

        private static readonly string[] BarLFields =
        {
            "TYPE", "IMAGE1", "IMAGE2", "FIRST_INPUT", "LAST_INPUT", "INPUT"
        };

        private static readonly string[] BarSFields =
        {
            "TYPE", "FIRST_ANGLE", "LAST_ANGLE", "W", "H",
            "COLOUR1", "COLOUR2", "FIRST_INPUT", "LAST_INPUT", "INPUT"
        };

        private static readonly string[] TicksFields =
        {
            "YC", "FIRST_VALUE", "LAST_VALUE", "DIVIDER", "IMAGE",
            "COLOUR", "RECOLOUR", "TYPE"
        };

        private static readonly string[] RectangleFields =
        {
            "W", "H", "COLOUR1", "COLOUR2", "STYLE"
        };

        private static readonly string[] ImageFields =
        {
            "IMAGE"
        };

        private static readonly string[] PictogramFields =
        {
            "IMAGE", "COLOUR"
        };

        /// <summary>
        /// Разбирает файл и создаёт данные нового проекта.
        /// </summary>
        public ScrImportResult ImportFile(string path, string? systemDirectory = null)
        {
            var parser = new ScrParser();
            ScrDocument document = parser.ParseFile(path);
            return Import(document, systemDirectory);
        }

        /// <summary>
        /// Создаёт данные нового проекта из разобранного scr.txt.
        /// Исходные файлы только читаются.
        /// </summary>
        public ScrImportResult Import(
            ScrDocument document,
            string? systemDirectory = null)
        {
            if (document is null)
                throw new ArgumentNullException(nameof(document));

            var result = new ScrImportResult
            {
                SourcePath = document.SourcePath,
                Version = document.Version,
                TotalPages = 10,
                ProjectName = ResolveProjectName(document.SourcePath)
            };

            result.Diagnostics.AddRange(document.Diagnostics);

            var context = new ImportContext(
                result,
                ResolveSystemDirectory(document, systemDirectory));

            LoadAssets(document, context);
            MapElements(document, context);
            ReportUnsupportedSections(document, context);

            return result;
        }

        private static string ResolveProjectName(string? sourcePath)
        {
            if (string.IsNullOrWhiteSpace(sourcePath))
                return "Imported";

            string? systemDir = Path.GetDirectoryName(sourcePath);
            string? projectDir = systemDir is null
                ? null
                : Path.GetDirectoryName(systemDir);
            string name = projectDir is null ? "" : Path.GetFileName(projectDir);

            return string.IsNullOrWhiteSpace(name) ? "Imported" : name;
        }

        private static string? ResolveSystemDirectory(
            ScrDocument document,
            string? provided)
        {
            if (!string.IsNullOrWhiteSpace(provided))
                return provided;

            return string.IsNullOrWhiteSpace(document.SourcePath)
                ? null
                : Path.GetDirectoryName(document.SourcePath);
        }

        private void LoadAssets(ScrDocument document, ImportContext context)
        {
            foreach (var statement in document.Assets)
            {
                if (TryParseAssetIndex(
                        statement.Command,
                        "IMAGE_LOAD.",
                        out int imageIndex))
                {
                    LoadImage(statement, imageIndex, context);
                }
                else if (TryParseAssetIndex(
                             statement.Command,
                             "COLOR_PALETTE.",
                             out int colorIndex))
                {
                    LoadColor(statement, colorIndex, context);
                }
                else if (TryParseAssetIndex(
                             statement.Command,
                             "FONT_LOAD.",
                             out int fontIndex))
                {
                    LoadFont(statement, fontIndex, context);
                }
                else
                {
                    AddDiagnostic(
                        context,
                        statement,
                        $"Неизвестная команда ассета {statement.Command}.");
                }
            }
        }

        private static void LoadImage(
            ScrStatement statement,
            int index,
            ImportContext context)
        {
            string fileName = Path.GetFileName(statement.Value.Trim());

            if (string.IsNullOrWhiteSpace(fileName))
            {
                AddDiagnostic(context, statement, "Пустое имя изображения.");
                return;
            }

            if (context.Images.ContainsKey(index))
            {
                AddDiagnostic(
                    context,
                    statement,
                    $"Изображение #{index} объявлено повторно.");
                return;
            }

            var asset = new ImageAsset
            {
                Id = $"img_{index}",
                FileName = fileName,
                RelativePath = Path.Combine("assets", "images", fileName)
            };

            context.Images[index] = asset;
            context.Result.Assets.AddImage(asset);
        }

        private static void LoadColor(
            ScrStatement statement,
            int index,
            ImportContext context)
        {
            if (context.Colors.ContainsKey(index))
            {
                AddDiagnostic(
                    context,
                    statement,
                    $"Цвет #{index} объявлен повторно.");
                return;
            }

            string hex = NormalizeColor(statement.Value, statement, context);
            var asset = new ColorAsset
            {
                Id = $"clr_{index}",
                Name = $"Color {index}",
                Hex = hex
            };

            context.Colors[index] = asset;
            context.Result.Assets.AddColor(asset);
        }

        private static void LoadFont(
            ScrStatement statement,
            int index,
            ImportContext context)
        {
            string fileName = Path.GetFileName(statement.Value.Trim());

            if (string.IsNullOrWhiteSpace(fileName))
            {
                AddDiagnostic(context, statement, "Пустое имя шрифта.");
                return;
            }

            if (context.Fonts.ContainsKey(index))
            {
                AddDiagnostic(
                    context,
                    statement,
                    $"Шрифт #{index} объявлен повторно.");
                return;
            }

            var asset = new FontAsset
            {
                Id = $"fnt_{index}",
                FileName = fileName,
                RelativePath = Path.Combine("assets", "fonts", fileName)
            };

            context.Fonts[index] = asset;
            context.Result.Assets.AddFont(asset);
        }

        private static string NormalizeColor(
            string? raw,
            ScrStatement statement,
            ImportContext context)
        {
            string value = (raw ?? "").Trim();

            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                value = value[2..];
            else if (value.StartsWith("#", StringComparison.Ordinal))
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
                AddDiagnostic(
                    context,
                    statement,
                    $"Неверный цвет «{raw}»; используется белый.");
                return "#FFFFFFFF";
            }

            return "#" + value.ToUpperInvariant();
        }

        private void MapElements(ScrDocument document, ImportContext context)
        {
            var items = document.Elements
                .Select(statement => new
                {
                    Statement = statement,
                    Page = GetPage(statement, context)
                })
                .GroupBy(item => item.Page)
                .OrderBy(group => group.Key);

            foreach (var group in items)
            {
                // Экспорт пишет элементы страницы в обратном порядке,
                // поэтому импорт восстанавливает исходный z-order.
                foreach (var item in group.Reverse())
                {
                    Element? element = MapElement(
                        item.Statement,
                        item.Page,
                        context);

                    if (element is not null)
                        context.Result.Elements.Add(element);
                }
            }
        }

        private Element? MapElement(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            string command = statement.Command.ToUpperInvariant();

            switch (command)
            {
                case "TEXT":
                    return MapText(statement, page, context);

                case "DIGT":
                    return MapDigit(statement, page, context);

                case "ARROW":
                    return MapArrow(statement, page, context);

                case "BAR_T":
                    return MapBarT(statement, page, context);

                case "BAR_L":
                    return MapBarL(statement, page, context);

                case "BAR_S":
                    return MapBarS(statement, page, context);

                case "TICKS":
                    return MapTicks(statement, page, context);

                case "RECTANGLE":
                    return MapRectangle(statement, page, context);

                case "IMAGE":
                    return MapImage(statement, page, context);

                case "PICTOGRAM":
                    return MapPictogram(statement, page, context);

                default:
                    AddDiagnostic(
                        context,
                        statement,
                        $"Команда {statement.Command} пока не поддерживается.");
                    return null;
            }
        }

        private static TextElement MapText(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            TextElement element = Create<TextElement>(statement, page, context);
            element.Text = statement.GetFieldValue("TEXT") ?? "";

            if (!statement.HasField("TEXT"))
                AddDiagnostic(context, statement, "У TEXT нет поля TEXT.");

            element.Alignment = MapAlignment(statement, context);
            element.ColorAssetId = GetColorId(statement, "COLOUR", context, true);

            FontAsset? font = GetFontAsset(statement, "FONT", context, true);
            element.FontAssetId = font?.Id ?? "";
            element.FontSize = font is not null &&
                               TryGetFontSize(font, context, out int fontSize)
                ? fontSize
                : 30;

            ValidateFields(statement, TextFields, context);
            return element;
        }

        private static DigitElement MapDigit(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            DigitElement element = Create<DigitElement>(statement, page, context);
            element.Alignment = MapAlignment(statement, context);
            element.Format = MapDigitFormat(statement, context);
            element.Dps = GetInt(statement, "DPS", 0, context);
            element.Input = GetString(statement, "INPUT", "");
            element.ColorAssetId = GetColorId(statement, "COLOUR", context, true);

            FontAsset? font = GetFontAsset(statement, "FONT", context, true);
            element.FontAssetId = font?.Id ?? "";
            element.FontSize = font is not null &&
                               TryGetFontSize(font, context, out int fontSize)
                ? fontSize
                : 30;

            ValidateFields(statement, DigitFields, context);
            return element;
        }

        private static ArrowElement MapArrow(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            ArrowElement element = Create<ArrowElement>(statement, page, context);
            ImageAsset? image = GetImageAsset(statement, "IMAGE", context, true);

            if (image is not null)
            {
                element.ImageAssetId = image.Id;
                ApplyImageSize(element, image, context);
            }

            element.Xc = GetDouble(statement, "XC", 0, context);
            element.Yc = GetDouble(statement, "YC", 0, context);
            element.FirstAngle = GetDouble(statement, "FIRST_ANGLE", -120, context);
            element.LastAngle = GetDouble(statement, "LAST_ANGLE", 120, context);
            element.FirstInput = GetDouble(statement, "FIRST_INPUT", 0, context);
            element.LastInput = GetDouble(statement, "LAST_INPUT", 100, context);
            element.Input = GetString(statement, "INPUT", "");
            ValidateFields(statement, ArrowFields, context);
            return element;
        }

        private static BarTElement MapBarT(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            BarTElement element = Create<BarTElement>(statement, page, context);
            element.Orientation = MapBarOrientation(statement, context);
            element.Range = GetDouble(statement, "W", 0, context);
            ImageAsset? image = GetImageAsset(statement, "IMAGE", context, true);

            if (image is not null)
            {
                element.ImageAssetId = image.Id;

                if (TryGetImageSize(image, context, out int width, out int height))
                {
                    element.ImageWidth = width;
                    element.ImageHeight = height;
                }
            }

            element.FirstInput = GetDouble(statement, "FIRST_INPUT", 0, context);
            element.LastInput = GetDouble(statement, "LAST_INPUT", 100, context);
            element.Input = GetString(statement, "INPUT", "");

            if (TryGetIndex(statement, "COLOUR", context, false, out int colorIndex) &&
                context.Colors.TryGetValue(colorIndex, out ColorAsset? color))
            {
                element.ColorAssetId = color.Id;
                element.ReColor = true;
            }
            else
            {
                element.ReColor = false;
            }

            element.UpdateBounds();
            ValidateFields(statement, BarTFields, context);
            return element;
        }

        private static BarLElement MapBarL(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            BarLElement element = Create<BarLElement>(statement, page, context);
            element.Orientation = MapBarOrientation(statement, context);

            ImageAsset? image1 = GetImageAsset(statement, "IMAGE1", context, true);
            ImageAsset? image2 = GetImageAsset(statement, "IMAGE2", context, true);

            if (image1 is not null)
            {
                element.Image1AssetId = image1.Id;

                if (TryGetImageSize(image1, context, out int width1, out int height1))
                {
                    element.Width = width1;
                    element.Height = height1;
                }
            }

            if (image2 is not null)
            {
                element.Image2AssetId = image2.Id;

                if (TryGetImageSize(image2, context, out int width2, out int height2))
                {
                    element.FillWidth = width2;
                    element.FillHeight = height2;
                }
            }

            element.FirstInput = GetDouble(statement, "FIRST_INPUT", 0, context);
            element.LastInput = GetDouble(statement, "LAST_INPUT", 100, context);
            element.Input = GetString(statement, "INPUT", "");
            ValidateFields(statement, BarLFields, context);
            return element;
        }

        private static BarSElement MapBarS(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            BarSElement element = Create<BarSElement>(statement, page, context);
            element.BarType = MapBarType(statement, context);
            element.FirstAngle = GetDouble(statement, "FIRST_ANGLE", -120, context);
            element.LastAngle = GetDouble(statement, "LAST_ANGLE", 120, context);
            element.Width = GetDouble(statement, "W", 100, context);
            element.Height = GetDouble(statement, "H", 100, context);
            element.Color1AssetId = GetColorId(statement, "COLOUR1", context, true);
            element.Color2AssetId = GetColorId(statement, "COLOUR2", context, true);
            element.FirstInput = GetDouble(statement, "FIRST_INPUT", 0, context);
            element.LastInput = GetDouble(statement, "LAST_INPUT", 100, context);
            element.Input = GetString(statement, "INPUT", "");
            ValidateFields(statement, BarSFields, context);
            return element;
        }

        private static TicksElement MapTicks(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            TicksElement element = Create<TicksElement>(statement, page, context);
            element.Yc = GetDouble(statement, "YC", 0, context);
            element.FirstValue = GetDouble(statement, "FIRST_VALUE", 0, context);
            element.LastValue = GetDouble(statement, "LAST_VALUE", 100, context);
            element.Divider = GetInt(statement, "DIVIDER", 1, context);

            ImageAsset? image = GetImageAsset(statement, "IMAGE", context, true);
            if (image is not null)
            {
                element.ImageAssetId = image.Id;

                if (TryGetImageSize(image, context, out int width, out int height))
                {
                    element.ImageWidth = width;
                    element.ImageHeight = height;
                }
            }

            element.ColorAssetId = GetColorId(statement, "COLOUR", context, true);
            element.ReColor = string.Equals(
                statement.GetFieldValue("RECOLOUR"),
                "1",
                StringComparison.Ordinal);
            element.ScaleType = MapBarType(statement, context);
            ValidateFields(statement, TicksFields, context);
            return element;
        }

        private static RectangleElement MapRectangle(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            RectangleElement element = Create<RectangleElement>(statement, page, context);
            element.Width = GetDouble(statement, "W", 100, context);
            element.Height = GetDouble(statement, "H", 100, context);
            element.ColorAssetId = GetColorId(statement, "COLOUR1", context, true);
            element.SecondaryColorAssetId = statement.HasField("COLOUR2")
                ? GetColorId(statement, "COLOUR2", context, false)
                : "";
            element.FillMode = MapFillMode(statement, context);
            ValidateFields(statement, RectangleFields, context);
            return element;
        }

        private static ImageElement MapImage(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            ImageElement element = Create<ImageElement>(statement, page, context);
            ImageAsset? image = GetImageAsset(statement, "IMAGE", context, true);

            if (image is not null)
            {
                element.ImageAssetId = image.Id;
                ApplyImageSize(element, image, context);
            }

            ValidateFields(statement, ImageFields, context);
            return element;
        }

        private static PictogramElement MapPictogram(
            ScrStatement statement,
            int page,
            ImportContext context)
        {
            PictogramElement element = Create<PictogramElement>(statement, page, context);
            ImageAsset? image = GetImageAsset(statement, "IMAGE", context, true);

            if (image is not null)
            {
                element.ImageAssetId = image.Id;
                ApplyImageSize(element, image, context);
            }

            element.ColorAssetId = GetColorId(statement, "COLOUR", context, true);
            ValidateFields(statement, PictogramFields, context);
            return element;
        }

        private static T Create<T>(
            ScrStatement statement,
            int page,
            ImportContext context)
            where T : Element, new()
        {
            string name = string.IsNullOrWhiteSpace(statement.TrailingComment)
                ? $"{statement.Command} {statement.LineNumber}"
                : statement.TrailingComment.Trim();

            return new T
            {
                Id = $"el_{statement.LineNumber}",
                Name = name,
                Page = page,
                X = GetDouble(statement, "X", 0, context),
                Y = GetDouble(statement, "Y", 0, context),
                EnableExpression = GetString(statement, "ENABLE", "HI"),
                Group = GetString(statement, "GROUP", "")
            };
        }

        private static void ApplyImageSize(
            Element element,
            ImageAsset image,
            ImportContext context)
        {
            if (TryGetImageSize(image, context, out int width, out int height))
            {
                element.Width = width;
                element.Height = height;
            }
        }

        private static int GetPage(ScrStatement statement, ImportContext context)
        {
            string? raw = statement.GetFieldValue("PAGE");

            if (int.TryParse(
                    raw,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int page) &&
                page >= 1 &&
                page <= 10)
            {
                return page;
            }

            AddDiagnostic(
                context,
                statement,
                "PAGE должен быть числом 1…10; использована страница 1.");
            return 1;
        }

        private static string GetString(
            ScrStatement statement,
            string key,
            string fallback)
        {
            string? value = statement.GetFieldValue(key);
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static double GetDouble(
            ScrStatement statement,
            string key,
            double fallback,
            ImportContext context)
        {
            string? raw = statement.GetFieldValue(key);

            if (string.IsNullOrWhiteSpace(raw))
                return fallback;

            if (double.TryParse(
                    raw,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double value) &&
                double.IsFinite(value))
            {
                return value;
            }

            AddDiagnostic(
                context,
                statement,
                $"Поле {key}: ожидается число, получено «{raw}».");
            return fallback;
        }

        private static int GetInt(
            ScrStatement statement,
            string key,
            int fallback,
            ImportContext context)
        {
            string? raw = statement.GetFieldValue(key);

            if (string.IsNullOrWhiteSpace(raw))
                return fallback;

            if (int.TryParse(
                    raw,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int value))
            {
                return value;
            }

            AddDiagnostic(
                context,
                statement,
                $"Поле {key}: ожидается целое число, получено «{raw}».");
            return fallback;
        }

        private static bool TryGetIndex(
            ScrStatement statement,
            string key,
            ImportContext context,
            bool required,
            out int index)
        {
            index = 0;
            string? raw = statement.GetFieldValue(key);

            if (string.IsNullOrWhiteSpace(raw))
            {
                if (required)
                    AddDiagnostic(context, statement, $"Не задано поле {key}.");
                return false;
            }

            if (!int.TryParse(
                    raw,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out index) ||
                index <= 0)
            {
                AddDiagnostic(
                    context,
                    statement,
                    $"Поле {key}: ожидается положительный индекс, получено «{raw}».");
                return false;
            }

            return true;
        }

        private static ImageAsset? GetImageAsset(
            ScrStatement statement,
            string key,
            ImportContext context,
            bool required)
        {
            if (!TryGetIndex(statement, key, context, required, out int index))
                return null;

            if (context.Images.TryGetValue(index, out ImageAsset? asset))
                return asset;

            AddDiagnostic(
                context,
                statement,
                $"Изображение #{index} не найдено среди IMAGE_LOAD.");
            return null;
        }

        private static string GetColorId(
            ScrStatement statement,
            string key,
            ImportContext context,
            bool required)
        {
            if (!TryGetIndex(statement, key, context, required, out int index))
                return "";

            if (context.Colors.TryGetValue(index, out ColorAsset? asset))
                return asset.Id;

            AddDiagnostic(
                context,
                statement,
                $"Цвет #{index} не найден среди COLOR_PALETTE.");
            return "";
        }

        private static FontAsset? GetFontAsset(
            ScrStatement statement,
            string key,
            ImportContext context,
            bool required)
        {
            if (!TryGetIndex(statement, key, context, required, out int index))
                return null;

            if (context.Fonts.TryGetValue(index, out FontAsset? asset))
                return asset;

            AddDiagnostic(
                context,
                statement,
                $"Шрифт #{index} не найден среди FONT_LOAD.");
            return null;
        }

        private static bool TryGetFontSize(
            FontAsset font,
            ImportContext context,
            out int size)
        {
            size = 0;

            if (context.FontSizes.TryGetValue(font.FileName, out size))
                return true;

            if (!string.Equals(
                    Path.GetExtension(font.FileName),
                    ".fon",
                    StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(context.SystemDirectory))
            {
                return false;
            }

            string path = Path.Combine(context.SystemDirectory, font.FileName);

            if (!File.Exists(path))
            {
                if (context.MissingFonts.Add(font.FileName))
                {
                    AddDiagnostic(
                        context,
                        0,
                        $"Файл шрифта не найден: {path}");
                }

                return false;
            }

            try
            {
                FonFont? fon = FonFontReader.TryLoad(path);
                if (fon is null)
                {
                    if (context.MissingFonts.Add(font.FileName))
                    {
                        AddDiagnostic(
                            context,
                            0,
                            $"Не удалось прочитать шрифт: {path}");
                    }

                    return false;
                }

                size = fon.Size;
                context.FontSizes[font.FileName] = size;
                return true;
            }
            catch (Exception ex)
            {
                if (context.MissingFonts.Add(font.FileName))
                {
                    AddDiagnostic(
                        context,
                        0,
                        $"Ошибка чтения шрифта «{font.FileName}»: {ex.Message}");
                }

                return false;
            }
        }

        private static bool TryGetImageSize(
            ImageAsset image,
            ImportContext context,
            out int width,
            out int height)
        {
            width = 0;
            height = 0;

            if (context.ImageSizes.TryGetValue(image.FileName, out var size))
            {
                width = size.Width;
                height = size.Height;
                return true;
            }

            if (string.IsNullOrWhiteSpace(context.SystemDirectory))
            {
                if (!context.WarnedNoSystemDirectory)
                {
                    AddDiagnostic(
                        context,
                        0,
                        "Не указана папка System: размеры изображений неизвестны.");
                    context.WarnedNoSystemDirectory = true;
                }

                return false;
            }

            string path = Path.Combine(context.SystemDirectory, image.FileName);

            if (!File.Exists(path))
            {
                if (context.MissingImages.Add(image.FileName))
                {
                    AddDiagnostic(
                        context,
                        0,
                        $"Файл изображения не найден: {path}");
                }

                return false;
            }

            try
            {
                using var codec = SKCodec.Create(path);

                if (codec is null)
                {
                    if (context.MissingImages.Add(image.FileName))
                    {
                        AddDiagnostic(
                            context,
                            0,
                            $"Не удалось прочитать изображение: {path}");
                    }

                    return false;
                }

                width = codec.Info.Width;
                height = codec.Info.Height;
                context.ImageSizes[image.FileName] = (width, height);
                return true;
            }
            catch (Exception ex)
            {
                if (context.MissingImages.Add(image.FileName))
                {
                    AddDiagnostic(
                        context,
                        0,
                        $"Ошибка чтения изображения «{image.FileName}»: {ex.Message}");
                }

                return false;
            }
        }

        private static TextAlignment MapAlignment(
            ScrStatement statement,
            ImportContext context)
        {
            string? raw = statement.GetFieldValue("ALIGNMENT");
            string code = (raw ?? "").Trim().ToUpperInvariant();

            // В нативном формате L — текст слева от X, R — справа.
            // В редакторе наоборот: Left — справа, Right — слева.
            return code switch
            {
                "L" => TextAlignment.Right,
                "R" => TextAlignment.Left,
                "C" => TextAlignment.Center,
                _ => InvalidAlignment(statement, context)
            };
        }

        private static TextAlignment InvalidAlignment(
            ScrStatement statement,
            ImportContext context)
        {
            AddDiagnostic(
                context,
                statement,
                $"Неизвестное ALIGNMENT «{statement.GetFieldValue("ALIGNMENT")}»; используется Left.");
            return TextAlignment.Left;
        }

        private static DigitFormat MapDigitFormat(
            ScrStatement statement,
            ImportContext context)
        {
            string format = (statement.GetFieldValue("FORMAT") ?? "").Trim();

            if (format.Length == 0)
                return DigitFormat.Numeric;

            return format switch
            {
                "(XX:XX)" => DigitFormat.TimeMinutes,
                "(XX:XX:XX)" => DigitFormat.TimeSeconds,
                "(X:XX.XXX)" => DigitFormat.TimeDetailed,
                "(XX/XX/XX)" => DigitFormat.Data,
                "(MIN/SEC/MS)" => DigitFormat.MinSecMs,
                _ => InvalidDigitFormat(statement, context, format)
            };
        }

        private static DigitFormat InvalidDigitFormat(
            ScrStatement statement,
            ImportContext context,
            string format)
        {
            AddDiagnostic(
                context,
                statement,
                $"Неизвестный FORMAT «{format}»; используется Numeric.");
            return DigitFormat.Numeric;
        }

        private static BarOrientation MapBarOrientation(
            ScrStatement statement,
            ImportContext context)
        {
            string? raw = statement.GetFieldValue("TYPE");

            if (string.IsNullOrWhiteSpace(raw))
                return BarOrientation.Horizontal;

            string type = raw.Trim().ToUpperInvariant();

            return type switch
            {
                "V" => BarOrientation.Vertical,
                "H" => BarOrientation.Horizontal,
                _ => InvalidBarOrientation(statement, context, type)
            };
        }

        private static BarOrientation InvalidBarOrientation(
            ScrStatement statement,
            ImportContext context,
            string type)
        {
            AddDiagnostic(
                context,
                statement,
                $"Неизвестный TYPE «{type}»; используется H.");
            return BarOrientation.Horizontal;
        }

        private static BarType MapBarType(
            ScrStatement statement,
            ImportContext context)
        {
            string? raw = statement.GetFieldValue("TYPE");

            if (string.IsNullOrWhiteSpace(raw))
                return BarType.Circular;

            string type = raw.Trim().ToUpperInvariant();

            return type switch
            {
                "H" => BarType.Horizontal,
                "V" => BarType.Vertical,
                "C" => BarType.Circular,
                _ => InvalidBarType(statement, context, type)
            };
        }

        private static BarType InvalidBarType(
            ScrStatement statement,
            ImportContext context,
            string type)
        {
            AddDiagnostic(
                context,
                statement,
                $"Неизвестный TYPE «{type}»; используется C.");
            return BarType.Circular;
        }

        private static RectangleFillMode MapFillMode(
            ScrStatement statement,
            ImportContext context)
        {
            string? raw = statement.GetFieldValue("STYLE");

            if (string.IsNullOrWhiteSpace(raw))
                return RectangleFillMode.Solid;

            string style = raw.Trim().ToUpperInvariant();

            return style switch
            {
                "SOLID" => RectangleFillMode.Solid,
                "V_SHADE" => RectangleFillMode.VerticalGradient,
                "H_SHADE" => RectangleFillMode.HorizontalGradient,
                _ => InvalidFillMode(statement, context, style)
            };
        }

        private static RectangleFillMode InvalidFillMode(
            ScrStatement statement,
            ImportContext context,
            string style)
        {
            AddDiagnostic(
                context,
                statement,
                $"Неизвестный STYLE «{style}»; используется SOLID.");
            return RectangleFillMode.Solid;
        }

        private static void ValidateFields(
            ScrStatement statement,
            IReadOnlyList<string> specificFields,
            ImportContext context)
        {
            var known = new HashSet<string>(
                CommonFields,
                StringComparer.OrdinalIgnoreCase);

            foreach (string field in specificFields)
                known.Add(field);

            foreach (ScrField field in statement.Fields)
            {
                if (field.IsBare)
                {
                    AddDiagnostic(
                        context,
                        statement,
                        $"Поле без ключа: «{field.Raw}».");
                    continue;
                }

                if (!known.Contains(field.Key))
                {
                    AddDiagnostic(
                        context,
                        statement,
                        $"Неизвестное поле {field.Key} у {statement.Command}.");
                }
            }
        }

        private static void ReportUnsupportedSections(
            ScrDocument document,
            ImportContext context)
        {
            if (document.Logic.Count > 0)
            {
                AddDiagnostic(
                    context,
                    0,
                    $"Логика и CAN: {document.Logic.Count} строк пока не импортируются.");
            }

            foreach (ScrStatement statement in document.Other)
            {
                if (string.Equals(
                        statement.Command,
                        "WIFI_SETUP",
                        StringComparison.OrdinalIgnoreCase))
                {
                    AddDiagnostic(
                        context,
                        statement,
                        "WIFI_SETUP пока не импортируется.");
                    continue;
                }

                AddDiagnostic(
                    context,
                    statement,
                    $"Неизвестная команда {statement.Command}.");
            }
        }

        private static bool TryParseAssetIndex(
            string command,
            string prefix,
            out int index)
        {
            index = 0;

            if (!command.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            return int.TryParse(
                       command[prefix.Length..],
                       NumberStyles.Integer,
                       CultureInfo.InvariantCulture,
                       out index) &&
                   index > 0;
        }

        private static void AddDiagnostic(
            ImportContext context,
            ScrStatement statement,
            string message) =>
            AddDiagnostic(
                context,
                statement.LineNumber,
                message,
                statement.RawLine);

        private static void AddDiagnostic(
            ImportContext context,
            int lineNumber,
            string message,
            string? sourceLine = null)
        {
            context.Result.Diagnostics.Add(new ScrDiagnostic
            {
                LineNumber = lineNumber,
                Message = message,
                SourceLine = sourceLine,
                IsError = false
            });
        }

        /// <summary>
        /// Состояние одного импорта.
        /// </summary>
        private sealed class ImportContext
        {
            public ImportContext(ScrImportResult result, string? systemDirectory)
            {
                Result = result;
                SystemDirectory = systemDirectory;
            }

            public ScrImportResult Result { get; }

            public string? SystemDirectory { get; }

            public Dictionary<int, ImageAsset> Images { get; } = new();

            public Dictionary<int, ColorAsset> Colors { get; } = new();

            public Dictionary<int, FontAsset> Fonts { get; } = new();

            public Dictionary<string, (int Width, int Height)> ImageSizes { get; } =
                new(StringComparer.OrdinalIgnoreCase);

            public Dictionary<string, int> FontSizes { get; } =
                new(StringComparer.OrdinalIgnoreCase);

            public HashSet<string> MissingImages { get; } =
                new(StringComparer.OrdinalIgnoreCase);

            public HashSet<string> MissingFonts { get; } =
                new(StringComparer.OrdinalIgnoreCase);

            public bool WarnedNoSystemDirectory { get; set; }
        }
    }
}
