// ============================================================================
// ScrParser.cs
// ============================================================================
// Низкоуровневый разбор нативного scr.txt:
// комментарии, кавычки, поля | и KEY:VALUE, секции GREND; / END;.
// Парсер не меняет исходный файл и не строит модель проекта.
// 
// Автор: Likus
// 08.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace tdg_dash_studio.Services.Import
{
    /// <summary>
    /// Секция нативного файла.
    /// </summary>
    public enum ScrSection
    {
        /// <summary>Ассеты: изображения, цвета, шрифты.</summary>
        Assets,

        /// <summary>Команды элементов страниц.</summary>
        Elements,

        /// <summary>Логика и CAN после GREND;.</summary>
        Logic,

        /// <summary>Служебные блоки, включая WIFI_SETUP.</summary>
        Other
    }

    /// <summary>
    /// Сообщение парсера.
    /// </summary>
    public sealed class ScrDiagnostic
    {
        /// <summary>Номер строки, 1-based. 0 — для сообщений о файле.</summary>
        public int LineNumber { get; init; }

        /// <summary>Текст сообщения.</summary>
        public string Message { get; init; } = "";

        /// <summary>Исходная строка.</summary>
        public string? SourceLine { get; init; }

        /// <summary>Ошибка или предупреждение.</summary>
        public bool IsError { get; init; }
    }

    /// <summary>
    /// Поле команды: KEY:VALUE или простое значение для логики.
    /// </summary>
    public sealed class ScrField
    {
        /// <summary>Ключ поля. Пусто у простого значения.</summary>
        public string Key { get; init; } = "";

        /// <summary>Значение без кавычек.</summary>
        public string Value { get; init; } = "";

        /// <summary>Исходный текст поля.</summary>
        public string Raw { get; init; } = "";

        /// <summary>Значение было в кавычках.</summary>
        public bool IsQuoted { get; init; }

        /// <summary>Поле без ключа, например вход AND или значение AXIS.</summary>
        public bool IsBare => Key.Length == 0;
    }

    /// <summary>
    /// Одна команда нативного файла.
    /// </summary>
    public sealed class ScrStatement
    {
        /// <summary>Номер строки, 1-based.</summary>
        public int LineNumber { get; init; }

        /// <summary>Секция файла.</summary>
        public ScrSection Section { get; set; }

        /// <summary>Команда или имя узла логики.</summary>
        public string Command { get; init; } = "";

        /// <summary>Исходная строка.</summary>
        public string RawLine { get; init; } = "";

        /// <summary>Значение команды без кавычек.</summary>
        public string Value { get; init; } = "";

        /// <summary>Исходное значение команды.</summary>
        public string RawValue { get; init; } = "";

        /// <summary>Комментарий после ;, например имя элемента.</summary>
        public string? TrailingComment { get; init; }

        /// <summary>Поля команды.</summary>
        public List<ScrField> Fields { get; } = new();

        /// <summary>
        /// Поле по ключу без учёта регистра.
        /// </summary>
        public ScrField? FindField(string key) =>
            Fields.FirstOrDefault(field =>
                string.Equals(field.Key, key, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Значение поля по ключу или null.
        /// </summary>
        public string? GetFieldValue(string key) => FindField(key)?.Value;

        /// <summary>
        /// Есть ли поле с указанным ключом.
        /// </summary>
        public bool HasField(string key) => FindField(key) is not null;
    }

    /// <summary>
    /// Маркер страницы из комментария //=======Page:N.
    /// </summary>
    public sealed class ScrPageMarker
    {
        /// <summary>Номер страницы.</summary>
        public int Page { get; init; }

        /// <summary>Номер строки.</summary>
        public int LineNumber { get; init; }
    }

    /// <summary>
    /// Разобранный нативный файл.
    /// </summary>
    public sealed class ScrDocument
    {
        /// <summary>Путь к исходному файлу, если читали с диска.</summary>
        public string? SourcePath { get; set; }

        /// <summary>Версия из //Ver.</summary>
        public string? Version { get; set; }

        /// <summary>Встретился ли GREND;.</summary>
        public bool SawGrend { get; set; }

        /// <summary>Встретился ли END;.</summary>
        public bool SawEnd { get; set; }

        /// <summary>Все команды в порядке файла.</summary>
        public List<ScrStatement> Statements { get; } = new();

        /// <summary>Ассеты.</summary>
        public List<ScrStatement> Assets { get; } = new();

        /// <summary>Команды элементов.</summary>
        public List<ScrStatement> Elements { get; } = new();

        /// <summary>Логика и CAN после GREND;.</summary>
        public List<ScrStatement> Logic { get; } = new();

        /// <summary>Служебные команды, включая WIFI_SETUP.</summary>
        public List<ScrStatement> Other { get; } = new();

        /// <summary>Маркеры страниц.</summary>
        public List<ScrPageMarker> PageMarkers { get; } = new();

        /// <summary>Сообщения парсера.</summary>
        public List<ScrDiagnostic> Diagnostics { get; } = new();

        /// <summary>Есть ли ошибки разбора.</summary>
        public bool HasErrors => Diagnostics.Any(item => item.IsError);

        /// <summary>Команда WIFI_SETUP, если есть.</summary>
        public ScrStatement? WifiSetup =>
            Other.FirstOrDefault(item =>
                string.Equals(item.Command, "WIFI_SETUP", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Разбирает scr.txt без изменения файла.
    /// </summary>
    public sealed class ScrParser
    {
        /// <summary>
        /// Читает и разбирает файл.
        /// </summary>
        public ScrDocument ParseFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Не указан путь к scr.txt.", nameof(path));

            string text = File.ReadAllText(path);
            ScrDocument document = Parse(text);
            document.SourcePath = path;
            return document;
        }

        /// <summary>
        /// Разбирает текст scr.txt.
        /// </summary>
        public ScrDocument Parse(string? text)
        {
            var document = new ScrDocument();

            if (text is null)
            {
                AddDiagnostic(document, 0, "Пустой текст scr.txt.", null, true);
                return document;
            }

            string normalized = text
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace('\r', '\n');
            string[] lines = normalized.Split('\n');

            bool afterGrend = false;
            bool afterEnd = false;

            for (int index = 0; index < lines.Length; index++)
            {
                string rawLine = lines[index];
                string trimmed = rawLine.Trim();
                int lineNumber = index + 1;

                if (trimmed.Length == 0)
                    continue;

                if (trimmed.StartsWith("//", StringComparison.Ordinal))
                {
                    ParseCommentLine(document, trimmed, lineNumber);
                    continue;
                }

                var (code, trailingComment) = SplitTrailingComment(
                    document,
                    rawLine,
                    lineNumber);

                string statementText = code.Trim();
                if (statementText.Length == 0)
                    continue;

                bool hasSemicolon = statementText.EndsWith(";", StringComparison.Ordinal);
                if (hasSemicolon)
                    statementText = statementText[..^1].TrimEnd();
                else
                    AddDiagnostic(document, lineNumber, "Команда без ';'.", rawLine, false);

                if (statementText.Length == 0)
                    continue;

                if (string.Equals(statementText, "GREND", StringComparison.OrdinalIgnoreCase))
                {
                    document.SawGrend = true;
                    afterGrend = true;
                    continue;
                }

                if (string.Equals(statementText, "END", StringComparison.OrdinalIgnoreCase))
                {
                    document.SawEnd = true;
                    afterEnd = true;
                    continue;
                }

                if (afterEnd)
                {
                    AddDiagnostic(document, lineNumber, "Строка после END;", rawLine, false);
                    continue;
                }

                int equalsIndex = FindOutsideQuotes(statementText, '=');
                if (equalsIndex < 0)
                {
                    AddDiagnostic(document, lineNumber, "В команде нет '='.", rawLine, true);
                    continue;
                }

                string command = statementText[..equalsIndex].Trim();
                string rawValue = statementText[(equalsIndex + 1)..].Trim();

                if (command.Length == 0)
                {
                    AddDiagnostic(document, lineNumber, "Пустое имя команды.", rawLine, true);
                    continue;
                }

                if (HasUnclosedQuote(rawValue))
                {
                    AddDiagnostic(
                        document,
                        lineNumber,
                        "Незакрытая кавычка в значении.",
                        rawLine,
                        false);
                }

                var statement = new ScrStatement
                {
                    LineNumber = lineNumber,
                    Command = command,
                    RawLine = rawLine,
                    RawValue = rawValue,
                    Value = Unquote(rawValue),
                    TrailingComment = trailingComment
                };

                ParseFields(statement, rawValue);
                statement.Section = DetermineSection(
                    command,
                    statement,
                    afterGrend);

                document.Statements.Add(statement);

                switch (statement.Section)
                {
                    case ScrSection.Assets:
                        document.Assets.Add(statement);
                        break;
                    case ScrSection.Elements:
                        document.Elements.Add(statement);
                        break;
                    case ScrSection.Logic:
                        document.Logic.Add(statement);
                        break;
                    default:
                        document.Other.Add(statement);
                        break;
                }
            }

            if (!document.SawGrend)
            {
                AddDiagnostic(
                    document,
                    0,
                    "В файле не найден GREND;.",
                    null,
                    false);
            }

            if (!document.SawEnd)
            {
                AddDiagnostic(
                    document,
                    0,
                    "В файле не найден END;.",
                    null,
                    false);
            }

            return document;
        }

        private static void ParseCommentLine(
            ScrDocument document,
            string trimmed,
            int lineNumber)
        {
            string comment = trimmed[2..].Trim();

            if (comment.StartsWith("Ver.", StringComparison.OrdinalIgnoreCase))
            {
                document.Version = comment[4..].TrimEnd(';').Trim();
                return;
            }

            string pageText = comment.TrimStart('=', ' ', '\t');

            if (pageText.StartsWith("Page:", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(
                    pageText["Page:".Length..].Trim(),
                    out int page) &&
                page > 0)
            {
                document.PageMarkers.Add(new ScrPageMarker
                {
                    Page = page,
                    LineNumber = lineNumber
                });
            }
        }

        private static ScrSection DetermineSection(
            string command,
            ScrStatement statement,
            bool afterGrend)
        {
            if (afterGrend)
            {
                return string.Equals(
                    command,
                    "WIFI_SETUP",
                    StringComparison.OrdinalIgnoreCase)
                    ? ScrSection.Other
                    : ScrSection.Logic;
            }

            if (IsAssetCommand(command))
                return ScrSection.Assets;

            if (statement.Fields.Any(field =>
                    string.Equals(field.Key, "PAGE", StringComparison.OrdinalIgnoreCase)))
            {
                return ScrSection.Elements;
            }

            return ScrSection.Other;
        }

        private static bool IsAssetCommand(string command) =>
            command.StartsWith("IMAGE_LOAD.", StringComparison.OrdinalIgnoreCase) ||
            command.StartsWith("COLOR_PALETTE.", StringComparison.OrdinalIgnoreCase) ||
            command.StartsWith("FONT_LOAD.", StringComparison.OrdinalIgnoreCase);

        private static void ParseFields(
            ScrStatement statement,
            string rawValue)
        {
            bool hasPipe = FindOutsideQuotes(rawValue, '|') >= 0;
            bool hasColon = FindOutsideQuotes(rawValue, ':') >= 0;

            if (!hasPipe && !hasColon)
                return;

            foreach (string token in SplitOutsideQuotes(rawValue, '|'))
            {
                string fieldText = token.Trim();
                if (fieldText.Length == 0)
                    continue;

                int colonIndex = FindOutsideQuotes(fieldText, ':');
                string key = colonIndex >= 0
                    ? fieldText[..colonIndex].Trim()
                    : "";
                string rawFieldValue = colonIndex >= 0
                    ? fieldText[(colonIndex + 1)..].Trim()
                    : fieldText;

                statement.Fields.Add(new ScrField
                {
                    Key = key,
                    Raw = fieldText,
                    Value = Unquote(rawFieldValue),
                    IsQuoted = IsQuotedValue(rawFieldValue)
                });
            }
        }

        private static (string Code, string? Comment) SplitTrailingComment(
            ScrDocument document,
            string rawLine,
            int lineNumber)
        {
            bool inQuotes = false;

            for (int index = 0; index < rawLine.Length - 1; index++)
            {
                char current = rawLine[index];

                if (current == '"' && !IsEscaped(rawLine, index))
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (!inQuotes &&
                    current == '/' &&
                    rawLine[index + 1] == '/')
                {
                    string code = rawLine[..index].TrimEnd();
                    string comment = rawLine[(index + 2)..].Trim();

                    if (HasUnclosedQuote(code))
                    {
                        AddDiagnostic(
                            document,
                            lineNumber,
                            "Незакрытая кавычка до комментария.",
                            rawLine,
                            false);
                    }

                    return (code, comment.Length == 0 ? null : comment);
                }
            }

            return (rawLine, null);
        }

        private static int FindOutsideQuotes(string text, char target)
        {
            bool inQuotes = false;

            for (int index = 0; index < text.Length; index++)
            {
                char current = text[index];

                if (current == '"' && !IsEscaped(text, index))
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (!inQuotes && current == target)
                    return index;
            }

            return -1;
        }

        private static IEnumerable<string> SplitOutsideQuotes(
            string text,
            char separator)
        {
            var parts = new List<string>();
            int start = 0;
            bool inQuotes = false;

            for (int index = 0; index < text.Length; index++)
            {
                char current = text[index];

                if (current == '"' && !IsEscaped(text, index))
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (!inQuotes && current == separator)
                {
                    parts.Add(text[start..index]);
                    start = index + 1;
                }
            }

            parts.Add(text[start..]);
            return parts;
        }

        private static bool HasUnclosedQuote(string text)
        {
            bool inQuotes = false;

            for (int index = 0; index < text.Length; index++)
            {
                if (text[index] == '"' && !IsEscaped(text, index))
                    inQuotes = !inQuotes;
            }

            return inQuotes;
        }

        private static bool IsQuotedValue(string value)
        {
            string trimmed = value.Trim();
            return trimmed.Length >= 2 &&
                   trimmed[0] == '"' &&
                   trimmed[^1] == '"';
        }

        private static string Unquote(string value)
        {
            string trimmed = value.Trim();

            if (!IsQuotedValue(trimmed))
                return trimmed;

            return trimmed[1..^1]
                .Replace("\\\"", "\"", StringComparison.Ordinal)
                .Replace("\\\\", "\\", StringComparison.Ordinal);
        }

        private static bool IsEscaped(string text, int index)
        {
            int backslashes = 0;

            for (int i = index - 1; i >= 0 && text[i] == '\\'; i--)
                backslashes++;

            return backslashes % 2 == 1;
        }

        private static void AddDiagnostic(
            ScrDocument document,
            int lineNumber,
            string message,
            string? sourceLine,
            bool isError)
        {
            document.Diagnostics.Add(new ScrDiagnostic
            {
                LineNumber = lineNumber,
                Message = message,
                SourceLine = sourceLine,
                IsError = isError
            });
        }
    }
}
