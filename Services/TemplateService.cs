// ============================================================================
// TemplateService.cs
// ============================================================================
// Проект-шаблон: файл template.tdgds рядом с приложением.
// Если папка приложения недоступна для записи, используется %APPDATA%.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Пути к проекту-шаблону.
    /// </summary>
    public static class TemplateService
    {
        private const string FileName = "template.tdgds";

        /// <summary>
        /// Основной путь рядом с приложением.
        /// </summary>
        public static string PrimaryPath =>
            Path.Combine(AppContext.BaseDirectory, FileName);

        /// <summary>
        /// Запасной путь в профиле пользователя.
        /// </summary>
        public static string FallbackPath =>
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData),
                "TDG Dash Studio",
                FileName);

        /// <summary>
        /// Возвращает существующий шаблон.
        /// </summary>
        public static bool TryGetExistingPath(out string path)
        {
            if (File.Exists(PrimaryPath))
            {
                path = PrimaryPath;
                return true;
            }

            if (File.Exists(FallbackPath))
            {
                path = FallbackPath;
                return true;
            }

            path = "";
            return false;
        }

        /// <summary>
        /// Удаляет шаблон из обоих мест.
        /// </summary>
        public static void Delete()
        {
            TryDelete(PrimaryPath);
            TryDelete(FallbackPath);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Шаблон не критичен для работы приложения.
            }
        }
    }
}
