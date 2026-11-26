// ============================================================================
// ProjectLoadResult.cs
// ============================================================================
// Результат открытия .tdgds: документ, состояние контрольной суммы
// и некритичные замечания загрузки.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Данные успешно проверенного и распакованного проекта.
    /// </summary>
    public sealed class ProjectLoadResult
    {
        /// <summary>
        /// Создаёт результат загрузки.
        /// </summary>
        public ProjectLoadResult(
            ProjectDocument document,
            bool isChecksumValid,
            IReadOnlyList<string> warnings)
        {
            Document = document ?? throw new ArgumentNullException(nameof(document));
            IsChecksumValid = isChecksumValid;
            Warnings = warnings ?? Array.Empty<string>();
        }

        /// <summary>
        /// Прочитанный документ проекта.
        /// </summary>
        public ProjectDocument Document { get; }

        /// <summary>
        /// True, если контрольная сумма архива совпала.
        /// </summary>
        public bool IsChecksumValid { get; }

        /// <summary>
        /// Некритичные замечания: версия формата, пропущенные элементы.
        /// </summary>
        public IReadOnlyList<string> Warnings { get; }
    }
}
