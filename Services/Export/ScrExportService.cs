// ============================================================================
// ScrExportService.cs
// ============================================================================
// Экспорт проекта в нативный формат Dash7: scr.txt + папка System/.
// Статические элементы экспортируются нативно, если это возможно;
// размер и поворот статических типов запекаются в PNG,
// ARROW нормализуется поворотом вокруг точки вращения.
// 
// Автор: Likus
// 07.11.2026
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
    /// <summary>
    /// Собирает scr.txt и файлы System/ для панели Dash7.
    /// </summary>
    public sealed class ScrExportService
    {
        private const int TotalPages = 10;
        private const string SystemFolderName = "System";

        private readonly ImageBakingService _baking = new();

        /// <summary>
        /// Экспортирует элементы в указанную папку.
        /// При критических ошибках файлы не записываются.
        /// </summary>
        public ExportResult Export(
            string outputDirectory,
            IReadOnlyList<Element> elements,
            AssetLibrary assets,
            IReadOnlyList<string>? logicLines = null)
        {
            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new ArgumentException("Не указана папка экспорта.", nameof(outputDirectory));
            if (elements is null)
                throw new ArgumentNullException(nameof(elements));
            if (assets is null)
                throw new ArgumentNullException(nameof(assets));

            var context = new ExportContext(assets);
            var pages = new List<Element>[TotalPages + 1];
            var commands = new List<string>[TotalPages + 1];

            for (int page = 1; page <= TotalPages; page++)
            {
                pages[page] = new List<Element>();
                commands[page] = new List<string>();
            }

            foreach (var element in elements)
            {
                if (element.Page < 1 || element.Page > TotalPages)
                {
                    context.Errors.Add(
                        $"{Describe(element)}: страница {element.Page} вне диапазона 1–{TotalPages}.");
                    continue;
                }

                pages[element.Page].Add(element);
            }

            for (int page = 1; page <= TotalPages; page++)
            {
                foreach (var element in pages[page].AsEnumerable().Reverse())
                {
                    var command = TryBuildCommand(context, element);
                    if (command is not null)
                    {
                        commands[page].Add(command);
                        context.ElementsExported++;
                    }
                }
            }

            if (context.Errors.Count > 0)
            {
                return new ExportResult
                {
                    Succeeded = false,
                    OutputDirectory = outputDirectory,
                    ElementsExported = context.ElementsExported,
                    ImagesExported = context.ImageLoads.Count,
                    ColorsExported = context.ColorLoads.Count,
                    FontsExported = context.FontLoads.Count,
                    Errors = context.Errors.ToArray(),
                    Warnings = context.Warnings.ToArray()
                };
            }

            var text = BuildScrText(commands, context, logicLines);

            try
            {
                Directory.CreateDirectory(outputDirectory);

                var systemDirectory = Path.Combine(outputDirectory, SystemFolderName);
                Directory.CreateDirectory(systemDirectory);

                foreach (var file in context.Files)
                    File.WriteAllBytes(Path.Combine(systemDirectory, file.Name), file.Data);

                var scrPath = Path.Combine(systemDirectory, "scr.txt");
                File.WriteAllText(
                    scrPath,
                    text,
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

                return new ExportResult
                {
                    Succeeded = true,
                    OutputDirectory = outputDirectory,
                    ScrPath = scrPath,
                    ElementsExported = context.ElementsExported,
                    ImagesExported = context.ImageLoads.Count,
                    ColorsExported = context.ColorLoads.Count,
                    FontsExported = context.FontLoads.Count,
                    Errors = Array.Empty<string>(),
                    Warnings = context.Warnings.ToArray()
                };
            }
            catch (Exception ex)
            {
                return new ExportResult
                {
                    Succeeded = false,
                    OutputDirectory = outputDirectory,
                    ElementsExported = context.ElementsExported,
                    ImagesExported = context.ImageLoads.Count,
                    ColorsExported = context.ColorLoads.Count,
                    FontsExported = context.FontLoads.Count,
                    Errors = new[] { $"Ошибка записи файлов: {ex.Message}" },
                    Warnings = context.Warnings.ToArray()
                };
            }
        }

        private static string BuildScrText(
            IReadOnlyList<string>[] commands,
            ExportContext context,
            IReadOnlyList<string>? logicLines)
        {
            var builder = new StringBuilder();
            builder.AppendLine("//Created by TDG Dash Studio;");

            foreach (var image in context.ImageLoads)
                builder.AppendLine($"IMAGE_LOAD.{image.Index}=\"{image.FileName}\";");

            foreach (var color in context.ColorLoads)
                builder.AppendLine($"COLOR_PALETTE.{color.Index}={color.Hex};");

            foreach (var font in context.FontLoads)
                builder.AppendLine($"FONT_LOAD.{font.Index}=\"{font.FileName}\";");

            for (int page = 1; page <= TotalPages; page++)
            {
                if (commands[page].Count == 0)
                    continue;

                builder.Append("//=======Page:").Append(page).AppendLine();

                foreach (var command in commands[page])
                    builder.AppendLine(command);
            }

            builder.AppendLine("GREND;");

            if (logicLines is not null)
            {
                foreach (var line in logicLines)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                        builder.AppendLine(line);
                }
            }

            builder.AppendLine("END;");

            return builder.ToString();
        }

        private string? TryBuildCommand(ExportContext context, Element element)
        {
            try
            {
                return element switch
                {
                    TextElement text => BuildText(context, text),
                    DigitElement digit => BuildDigit(context, digit),
                    ArrowElement arrow => BuildArrow(context, arrow),
                    BarTElement barT => BuildBarT(context, barT),
                    BarLElement barL => BuildBarL(context, barL),
                    BarSElement barS => BuildBarS(context, barS),
                    TicksElement ticks => BuildTicks(context, ticks),
                    RectangleElement rectangle => BuildRectangle(context, rectangle),
                    ImageElement image => BuildImage(context, image),
                    PictogramElement pictogram => BuildPictogram(context, pictogram),
                    _ => SkipUnsupported(context, element)
                };
            }
            catch (Exception ex) when (ex is InvalidOperationException
                                       or FileNotFoundException
                                       or IOException)
            {
                context.Errors.Add($"{Describe(element)}: {ex.Message}");
                return null;
            }
        }

        private static string? SkipUnsupported(ExportContext context, Element element)
        {
            context.Warnings.Add(
                $"{Describe(element)}: тип {element.Type} пока не поддерживается экспортом.");
            return null;
        }

        private string? BuildText(ExportContext context, TextElement element)
        {
            if (string.IsNullOrWhiteSpace(element.Text))
            {
                context.Warnings.Add($"{Describe(element)}: пустой текст, элемент пропущен.");
                return null;
            }

            var font = context.RequireFont(element.FontAssetId, element);
            var color = context.RequireColor(element.ColorAssetId, element);
            if (font is null || color is null)
                return null;

            int fontSize = Math.Clamp(RoundToInt(element.FontSize), 1, 300);
            FonFont exportFont;
            int fontIndex;

            if (font.IsFon)
            {
                if (font.FonFont is null)
                {
                    context.Fail(element, $"не удалось прочитать .fon: \"{font.FileName}\".");
                    return null;
                }

                exportFont = font.FonFont;
                fontIndex = context.AddFonAsset(font);
            }
            else
            {
                var generated = context.AddGeneratedFon(font, fontSize);
                exportFont = generated.Font;
                fontIndex = generated.Index;
            }

            var missing = exportFont.GetMissingCharacters(element.Text);
            if (missing.Count > 0)
            {
                context.Warnings.Add(
                    $"{Describe(element)}: в .fon нет символов: " +
                    string.Join(", ", missing.Select(c => $"'{c}'")) + ".");
            }

            int colorIndex = context.AddColor(color);

            var builder = StartCommand(
                "TEXT",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            builder.Append("|ALIGNMENT:").Append(AlignmentCode(element.Alignment));
            builder.Append("|COLOUR:").Append(colorIndex);
            builder.Append("|FONT:").Append(fontIndex);
            builder.Append("|TEXT:").Append(Quote(element.Text));
            return FinishCommand(builder, element);
        }

        private string? BuildDigit(ExportContext context, DigitElement element)
        {
            var font = context.RequireFont(element.FontAssetId, element);
            var color = context.RequireColor(element.ColorAssetId, element);
            if (font is null || color is null)
                return null;

            int fontSize = Math.Clamp(RoundToInt(element.FontSize), 1, 300);
            int fontIndex;

            if (font.IsFon)
            {
                if (font.FonFont is null)
                {
                    context.Fail(element, $"не удалось прочитать .fon: \"{font.FileName}\".");
                    return null;
                }

                fontIndex = context.AddFonAsset(font);
            }
            else
            {
                var generated = context.AddGeneratedFon(font, fontSize);
                fontIndex = generated.Index;
            }

            if (string.IsNullOrWhiteSpace(element.Input))
                context.Warnings.Add($"{Describe(element)}: не задан INPUT.");

            int colorIndex = context.AddColor(color);

            var builder = StartCommand(
                "DIGT",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            builder.Append("|ALIGNMENT:").Append(AlignmentCode(element.Alignment));

            string? format = DigitFormatCode(element.Format);
            if (format is not null)
                builder.Append("|FORMAT:").Append(format);

            builder.Append("|COLOUR:").Append(colorIndex);
            builder.Append("|FONT:").Append(fontIndex);
            builder.Append("|INPUT:").Append(element.Input ?? "");
            builder.Append("|DPS:").Append(Math.Clamp(element.Dps, 0, 10));

            return FinishCommand(builder, element);
        }

        private string? BuildArrow(ExportContext context, ArrowElement element)
        {
            var asset = context.RequireImage(element.ImageAssetId, element);
            if (asset is null)
                return null;

            if (element.Width <= 0 || element.Height <= 0)
            {
                context.Fail(element, "ширина и высота должны быть больше нуля.");
                return null;
            }

            if (!AreFinite(
                    element.Xc,
                    element.Yc,
                    element.FirstAngle,
                    element.LastAngle,
                    element.FirstInput,
                    element.LastInput,
                    element.Rotation))
            {
                context.Fail(element, "углы и диапазон входа должны быть конечными числами.");
                return null;
            }

            var reference = BuildArrowImageReference(context, element, asset);
            if (reference is null)
                return null;

            if (string.IsNullOrWhiteSpace(element.Input))
                context.Warnings.Add($"{Describe(element)}: не задан INPUT.");

            var builder = StartCommand(
                "ARROW",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            builder.Append("|IMAGE:").Append(reference.Value.Index);
            builder.Append("|XC:").Append(reference.Value.Xc);
            builder.Append("|YC:").Append(reference.Value.Yc);
            builder.Append("|FIRST_ANGLE:").Append(FormatNumber(element.FirstAngle));
            builder.Append("|LAST_ANGLE:").Append(FormatNumber(element.LastAngle));
            builder.Append("|FIRST_INPUT:").Append(FormatNumber(element.FirstInput));
            builder.Append("|LAST_INPUT:").Append(FormatNumber(element.LastInput));
            builder.Append("|INPUT:").Append(element.Input ?? "");

            return FinishCommand(builder, element);
        }

        /// <summary>
        /// Готовит PNG стрелки. Если базового поворота нет и картинка уже
        /// нужного размера, используется оригинал; иначе изображение
        /// поворачивается вокруг точки вращения и сохраняется как PNG.
        /// </summary>
        private (int Index, int Xc, int Yc)? BuildArrowImageReference(
            ExportContext context,
            ArrowElement element,
            ImageAsset asset)
        {
            if (string.IsNullOrWhiteSpace(asset.FullPath) || !File.Exists(asset.FullPath))
            {
                context.Fail(element, $"файл изображения не найден: \"{asset.FileName}\".");
                return null;
            }

            int roundedWidth = Math.Max(1, RoundToInt(element.Width));
            int roundedHeight = Math.Max(1, RoundToInt(element.Height));
            bool isPng = string.Equals(
                Path.GetExtension(asset.FullPath),
                ".png",
                StringComparison.OrdinalIgnoreCase);

            bool sameSize = false;
            if (isPng)
            {
                using var codec = SKCodec.Create(asset.FullPath);
                if (codec is not null)
                {
                    sameSize = codec.Info.Width == roundedWidth &&
                               codec.Info.Height == roundedHeight;
                }
            }

            if (isPng && sameSize && IsZeroRotation(element.Rotation))
            {
                byte[] data = File.ReadAllBytes(asset.FullPath);
                int nativeIndex = context.AddImage(
                    $"asset:{asset.Id}",
                    $"{asset.Id}.png",
                    data);

                return (
                    nativeIndex,
                    RoundToInt(element.Xc),
                    RoundToInt(element.Yc));
            }

            var baked = _baking.BakeAroundPivot(
                asset.FullPath,
                element.Width,
                element.Height,
                element.Xc,
                element.Yc,
                element.Rotation,
                $"arrow:{asset.Id}");

            int bakedIndex = context.AddBakedPivotImage(baked, element.Id);
            return (bakedIndex, baked.PivotX, baked.PivotY);
        }

        /// <summary>
        /// Собирает команду TICKS: радиус, диапазон, количество делений,
        /// изображение деления, цвет и тип шкалы.
        /// </summary>
        private string? BuildTicks(ExportContext context, TicksElement element)
        {
            if (!AreFinite(
                    element.Yc,
                    element.FirstValue,
                    element.LastValue) ||
                element.Yc < 0 ||
                element.Divider < 1)
            {
                context.Fail(element, "радиус, диапазон и количество делений заданы некорректно.");
                return null;
            }

            var asset = context.RequireImage(element.ImageAssetId, element);
            var color = context.RequireColor(element.ColorAssetId, element);
            if (asset is null || color is null)
                return null;

            string typeCode = element.ScaleType switch
            {
                BarType.Horizontal => "H",
                BarType.Vertical => "V",
                _ => "C"
            };

            var builder = StartCommand(
                "TICKS",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            int imageIndex = AddSizedImage(context, asset, 0, 0);
            builder.Append("|YC:").Append(RoundToInt(element.Yc));
            builder.Append("|FIRST_VALUE:").Append(FormatNumber(element.FirstValue));
            builder.Append("|LAST_VALUE:").Append(FormatNumber(element.LastValue));
            builder.Append("|DIVIDER:").Append(element.Divider);
            builder.Append("|IMAGE:").Append(imageIndex);
            builder.Append("|COLOUR:").Append(context.AddColor(color));

            if (element.ReColor)
                builder.Append("|RECOLOUR:1");

            builder.Append("|TYPE:").Append(typeCode);

            return FinishCommand(builder, element);
        }

        /// <summary>
        /// Собирает команду BAR_S: тип, углы, толщину, радиус/длину,
        /// два цвета и диапазон входа.
        /// </summary>
        private string? BuildBarS(ExportContext context, BarSElement element)
        {
            if (!AreFinite(
                    element.FirstAngle,
                    element.LastAngle,
                    element.FirstInput,
                    element.LastInput,
                    element.Width,
                    element.Height) ||
                element.Width <= 0 ||
                element.Height <= 0)
            {
                context.Fail(element, "углы, диапазон и размеры должны быть корректными числами.");
                return null;
            }

            var color1 = context.RequireColor(element.Color1AssetId, element);
            var color2 = context.RequireColor(element.Color2AssetId, element);
            if (color1 is null || color2 is null)
                return null;

            if (string.IsNullOrWhiteSpace(element.Input))
                context.Warnings.Add($"{Describe(element)}: не задан INPUT.");

            string typeCode = element.BarType switch
            {
                BarType.Horizontal => "H",
                BarType.Vertical => "V",
                _ => "C"
            };

            var builder = StartCommand(
                "BAR_S",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            builder.Append("|TYPE:").Append(typeCode);
            builder.Append("|FIRST_ANGLE:").Append(FormatNumber(element.FirstAngle));
            builder.Append("|LAST_ANGLE:").Append(FormatNumber(element.LastAngle));
            builder.Append("|W:").Append(RoundToInt(element.Width));
            builder.Append("|H:").Append(RoundToInt(element.Height));
            builder.Append("|COLOUR1:").Append(context.AddColor(color1));
            builder.Append("|COLOUR2:").Append(context.AddColor(color2));
            builder.Append("|FIRST_INPUT:").Append(FormatNumber(element.FirstInput));
            builder.Append("|LAST_INPUT:").Append(FormatNumber(element.LastInput));
            builder.Append("|INPUT:").Append(element.Input ?? "");

            return FinishCommand(builder, element);
        }

        private string? BuildBarT(ExportContext context, BarTElement element)
        {            var asset = context.RequireImage(element.ImageAssetId, element);
            if (asset is null)
                return null;

            if (!AreFinite(
                    element.Range,
                    element.FirstInput,
                    element.LastInput,
                    element.ImageWidth,
                    element.ImageHeight,
                    element.ImageRotation) ||
                element.Range < 0 ||
                element.ImageWidth < 0 ||
                element.ImageHeight < 0)
            {
                context.Fail(element, "диапазон, размеры и углы должны быть корректными числами.");
                return null;
            }

            int imageIndex = AddBarTImage(context, element, asset);

            ColorAsset? color = null;
            if (element.ReColor)
            {
                color = context.RequireColor(element.ColorAssetId, element);
                if (color is null)
                    return null;
            }

            if (string.IsNullOrWhiteSpace(element.Input))
                context.Warnings.Add($"{Describe(element)}: не задан INPUT.");

            var builder = StartCommand(
                "BAR_T",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            builder.Append("|TYPE:")
                .Append(element.Orientation == BarOrientation.Vertical ? "V" : "H");
            builder.Append("|W:").Append(RoundToInt(element.Range));
            builder.Append("|IMAGE:").Append(imageIndex);
            builder.Append("|FIRST_INPUT:").Append(FormatNumber(element.FirstInput));
            builder.Append("|LAST_INPUT:").Append(FormatNumber(element.LastInput));
            builder.Append("|INPUT:").Append(element.Input ?? "");

            if (color is not null)
                builder.Append("|COLOUR:").Append(context.AddColor(color));

            return FinishCommand(builder, element);
        }

        /// <summary>
        /// Добавляет картинку BAR_T в System/. Если размер и поворот
        /// совпадают с исходником, PNG копируется как есть; иначе
        /// картинка масштабируется и поворачивается в новый PNG.
        /// </summary>
        private int AddBarTImage(ExportContext context, BarTElement element, ImageAsset asset)
        {
            if (string.IsNullOrWhiteSpace(asset.FullPath) || !File.Exists(asset.FullPath))
                throw new FileNotFoundException(
                    $"файл изображения не найден: \"{asset.FileName}\".",
                    asset.FullPath);

            using var codec = SKCodec.Create(asset.FullPath)
                ?? throw new InvalidOperationException(
                    $"не удалось прочитать изображение \"{asset.FileName}\".");

            int targetWidth = Math.Max(1, RoundToInt(
                element.ImageWidth > 0 ? element.ImageWidth : codec.Info.Width));
            int targetHeight = Math.Max(1, RoundToInt(
                element.ImageHeight > 0 ? element.ImageHeight : codec.Info.Height));

            bool isPng = string.Equals(
                Path.GetExtension(asset.FullPath),
                ".png",
                StringComparison.OrdinalIgnoreCase);

            bool sameSize = codec.Info.Width == targetWidth &&
                            codec.Info.Height == targetHeight;

            if (isPng && sameSize && IsZeroRotation(element.ImageRotation))
            {
                byte[] data = File.ReadAllBytes(asset.FullPath);
                return context.AddImage(
                    $"barT:{asset.Id}",
                    $"{asset.Id}.png",
                    data);
            }

            var baked = _baking.Bake(
                asset.FullPath,
                0,
                0,
                targetWidth,
                targetHeight,
                element.ImageRotation,
                $"barT:{asset.Id}:{targetWidth}x{targetHeight}:{element.ImageRotation:0.###}",
                cropToCanvas: false);

            return context.AddBakedImage(
                baked,
                element.Id);
        }

        private string? BuildBarL(ExportContext context, BarLElement element)
        {
            var image1 = context.RequireImage(element.Image1AssetId, element);
            var image2 = context.RequireImage(element.Image2AssetId, element);
            if (image1 is null || image2 is null)
                return null;

            if (!AreFinite(
                    element.FirstInput,
                    element.LastInput,
                    element.Width,
                    element.Height,
                    element.FillWidth,
                    element.FillHeight) ||
                element.Width <= 0 ||
                element.Height <= 0 ||
                element.FillWidth < 0 ||
                element.FillHeight < 0)
            {
                context.Fail(element, "размеры и границы входа должны быть корректными числами.");
                return null;
            }

            if (string.IsNullOrWhiteSpace(element.Input))
                context.Warnings.Add($"{Describe(element)}: не задан INPUT.");

            int image1Index = AddSizedImage(
                context,
                image1,
                element.Width,
                element.Height);
            int image2Index = AddSizedImage(
                context,
                image2,
                element.FillWidth,
                element.FillHeight);

            var builder = StartCommand(
                "BAR_L",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            builder.Append("|TYPE:")
                .Append(element.Orientation == BarOrientation.Vertical ? "V" : "H");
            builder.Append("|IMAGE1:").Append(image1Index);
            builder.Append("|IMAGE2:").Append(image2Index);
            builder.Append("|FIRST_INPUT:").Append(FormatNumber(element.FirstInput));
            builder.Append("|LAST_INPUT:").Append(FormatNumber(element.LastInput));
            builder.Append("|INPUT:").Append(element.Input ?? "");

            return FinishCommand(builder, element);
        }

        /// <summary>
        /// Добавляет изображение в System/ в заданном размере.
        /// Если размер совпадает с исходным PNG, файл копируется как есть;
        /// иначе картинка масштабируется и запекается в новый PNG.
        /// </summary>
        private int AddSizedImage(
            ExportContext context,
            ImageAsset asset,
            double targetWidth,
            double targetHeight)
        {
            if (string.IsNullOrWhiteSpace(asset.FullPath) || !File.Exists(asset.FullPath))
                throw new FileNotFoundException(
                    $"файл изображения не найден: \"{asset.FileName}\".",
                    asset.FullPath);

            using var codec = SKCodec.Create(asset.FullPath)
                ?? throw new InvalidOperationException(
                    $"не удалось прочитать изображение \"{asset.FileName}\".");

            int width = Math.Max(1, RoundToInt(
                targetWidth > 0 ? targetWidth : codec.Info.Width));
            int height = Math.Max(1, RoundToInt(
                targetHeight > 0 ? targetHeight : codec.Info.Height));

            string key = $"image:{asset.Id}:{width}x{height}";

            bool isPng = string.Equals(
                Path.GetExtension(asset.FullPath),
                ".png",
                StringComparison.OrdinalIgnoreCase);

            if (isPng && codec.Info.Width == width && codec.Info.Height == height)
            {
                byte[] data = File.ReadAllBytes(asset.FullPath);
                return context.AddImage(key, $"{asset.Id}.png", data);
            }

            var baked = _baking.Bake(
                asset.FullPath,
                0,
                0,
                width,
                height,
                0,
                key,
                cropToCanvas: false);

            return context.AddBakedImage(
                baked,
                asset.Id);
        }

        private string? BuildRectangle(ExportContext context, RectangleElement element)        {
            if (element.Width <= 0 || element.Height <= 0)
            {
                context.Fail(element, "ширина и высота должны быть больше нуля.");
                return null;
            }

            var primary = context.RequireColor(element.ColorAssetId, element);
            var secondary = element.FillMode == RectangleFillMode.Solid
                ? null
                : context.RequireColor(element.SecondaryColorAssetId, element);

            if (primary is null || (element.FillMode != RectangleFillMode.Solid && secondary is null))
                return null;

            if (!IsZeroRotation(element.Rotation))
            {
                var bounds = ElementGeometry.GetBounds(element);
                using var bitmap = ElementRasterizer.RenderRectangle(element, primary, secondary);
                var baked = _baking.BakeBitmap(
                    bitmap,
                    bounds.X,
                    bounds.Y,
                    bitmap.Width,
                    bitmap.Height,
                    element.Rotation,
                    $"rect:{element.Id}",
                    cropToCanvas: true);

                int imageIndex = context.AddBakedImage(baked, element.Id);
                var bakedBuilder = StartCommand("IMAGE", element, baked.X, baked.Y);
                bakedBuilder.Append("|IMAGE:").Append(imageIndex);
                return FinishCommand(bakedBuilder, element);
            }

            int color1 = context.AddColor(primary);
            var builder = StartCommand(
                "RECTANGLE",
                element,
                RoundToInt(element.X),
                RoundToInt(element.Y));

            builder.Append("|W:").Append(RoundToInt(element.Width));
            builder.Append("|H:").Append(RoundToInt(element.Height));
            builder.Append("|COLOUR1:").Append(color1);

            if (element.FillMode != RectangleFillMode.Solid && secondary is not null)
                builder.Append("|COLOUR2:").Append(context.AddColor(secondary));

            builder.Append("|STYLE:").Append(element.FillMode switch
            {
                RectangleFillMode.VerticalGradient => "V_SHADE",
                RectangleFillMode.HorizontalGradient => "H_SHADE",
                _ => "SOLID"
            });

            return FinishCommand(builder, element);
        }

        private string? BuildImage(ExportContext context, ImageElement element)
        {
            var asset = context.RequireImage(element.ImageAssetId, element);
            if (asset is null)
                return null;

            var reference = BuildImageReference(
                context,
                element,
                asset,
                element.Width,
                element.Height,
                element.Rotation);

            if (reference is null)
                return null;

            var builder = StartCommand("IMAGE", element, reference.Value.X, reference.Value.Y);
            builder.Append("|IMAGE:").Append(reference.Value.Index);
            return FinishCommand(builder, element);
        }

        private string? BuildPictogram(ExportContext context, PictogramElement element)
        {
            var asset = context.RequireImage(element.ImageAssetId, element);
            var color = context.RequireColor(element.ColorAssetId, element);
            if (asset is null || color is null)
                return null;

            var reference = BuildImageReference(
                context,
                element,
                asset,
                element.Width,
                element.Height,
                element.Rotation);

            if (reference is null)
                return null;

            var builder = StartCommand("PICTOGRAM", element, reference.Value.X, reference.Value.Y);
            builder.Append("|IMAGE:").Append(reference.Value.Index);
            builder.Append("|COLOUR:").Append(context.AddColor(color));
            return FinishCommand(builder, element);
        }

        private (int Index, int X, int Y)? BuildImageReference(
            ExportContext context,
            Element element,
            ImageAsset asset,
            double width,
            double height,
            double rotation)
        {
            if (string.IsNullOrWhiteSpace(asset.FullPath) || !File.Exists(asset.FullPath))
            {
                context.Fail(element, $"файл изображения не найден: \"{asset.FileName}\".");
                return null;
            }

            var bounds = ElementGeometry.GetBounds(element);
            int roundedWidth = Math.Max(1, RoundToInt(width));
            int roundedHeight = Math.Max(1, RoundToInt(height));
            bool isPng = string.Equals(
                Path.GetExtension(asset.FullPath),
                ".png",
                StringComparison.OrdinalIgnoreCase);

            bool sameSize = false;
            if (isPng)
            {
                using var codec = SKCodec.Create(asset.FullPath);
                if (codec is not null)
                {
                    sameSize = codec.Info.Width == roundedWidth &&
                               codec.Info.Height == roundedHeight;
                }
            }

            if (isPng && sameSize && IsZeroRotation(rotation))
            {
                byte[] data = File.ReadAllBytes(asset.FullPath);
                int nativeIndex = context.AddImage(
                    $"asset:{asset.Id}",
                    $"{asset.Id}.png",
                    data);

                return (
                    nativeIndex,
                    RoundToInt(bounds.X),
                    RoundToInt(bounds.Y));
            }

            var baked = _baking.Bake(
                asset.FullPath,
                bounds.X,
                bounds.Y,
                width,
                height,
                rotation,
                asset.Id,
                cropToCanvas: true);

            int bakedIndex = context.AddBakedImage(baked, element.Id);
            return (bakedIndex, baked.X, baked.Y);
        }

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
