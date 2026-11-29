// ============================================================================
// ScrImportService.Part2.cs
// ============================================================================
// Часть partial-класса ScrImportService.
//
// Автор: Likus
// 18.11.2026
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
    public sealed partial class ScrImportService
    {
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
            foreach (ScrStatement statement in document.Other)
            {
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
