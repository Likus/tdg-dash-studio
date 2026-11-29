// ============================================================================
// ProjectMigrations.cs
// ============================================================================
// Пошаговые миграции project.json между major-версиями формата.
// Для текущей ветки 1.x шагов нет: минорные версии совместимы вперёд.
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
    /// Применяет миграции документа к текущей версии формата.
    /// </summary>
    public static class ProjectMigrations
    {
        /// <summary>
        /// Действия «поднять major до ключа». Новый шаг добавляется сюда
        /// и покрывается тестом на реальном документе прошлой версии.
        /// </summary>
        private static readonly IReadOnlyDictionary<int, Action<ProjectDocument>> Steps =
            new Dictionary<int, Action<ProjectDocument>>
            {
                // Пример будущего шага:
                // [2] = document => { ... }
            };

        /// <summary>
        /// Применяет шаги от версии файла к текущей major-версии.
        /// Если шага нет, проект всё равно открывается с предупреждением.
        /// </summary>
        public static void Apply(
            ProjectDocument document,
            Version fileVersion,
            ICollection<string> warnings)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            if (fileVersion == null ||
                !Version.TryParse(AppInfo.FormatVersion, out var currentVersion))
            {
                return;
            }

            if (fileVersion.Major >= currentVersion.Major)
                return;

            for (int major = fileVersion.Major; major < currentVersion.Major; major++)
            {
                int target = major + 1;

                if (!Steps.TryGetValue(target, out var migrate))
                {
                    warnings.Add(
                        $"Нет миграции с версии {major} на {target}: " +
                        "проект открыт как есть.");
                    return;
                }

                migrate(document);
                warnings.Add($"Проект обновлён с версии {major} до {target}.");
            }
        }
    }
}
