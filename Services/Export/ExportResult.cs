// ============================================================================
// ExportResult.cs
// ============================================================================
// Результат экспорта проекта в формат Dash7 (scr.txt + System/).
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

using System;
using System.Collections.Generic;

namespace tdg_dash_studio.Services.Export
{
    /// <summary>
    /// Итог экспорта: успех, созданные файлы и замечания.
    /// </summary>
    public sealed class ExportResult
    {
        /// <summary>
        /// Экспорт завершён успешно.
        /// </summary>
        public bool Succeeded { get; init; }

        /// <summary>
        /// Папка, в которую выполнялся экспорт.
        /// </summary>
        public string OutputDirectory { get; init; } = "";

        /// <summary>
        /// Путь к созданному scr.txt.
        /// </summary>
        public string? ScrPath { get; init; }

        /// <summary>
        /// Сколько элементов попало в scr.txt.
        /// </summary>
        public int ElementsExported { get; init; }

        /// <summary>
        /// Сколько изображений записано в System/.
        /// </summary>
        public int ImagesExported { get; init; }

        /// <summary>
        /// Сколько цветов добавлено в палитру.
        /// </summary>
        public int ColorsExported { get; init; }

        /// <summary>
        /// Сколько нативных .fon записано в System/.
        /// </summary>
        public int FontsExported { get; init; }

        /// <summary>
        /// Критические ошибки. Если список не пуст, файлы не записывались.
        /// </summary>
        public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

        /// <summary>
        /// Некритичные замечания: пропущенные элементы и особенности формата.
        /// </summary>
        public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    }
}
