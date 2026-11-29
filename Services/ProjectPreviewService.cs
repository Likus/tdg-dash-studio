// ============================================================================
// ProjectPreviewService.cs
// ============================================================================
// Кэш миниатюр проектов для списка недавних.
// Файлы лежат в %APPDATA%\TDG Dash Studio\previews и не попадают в .tdgds.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Хранит PNG-миниатюры проектов по хешу пути.
    /// </summary>
    public static class ProjectPreviewService
    {
        private static string PreviewDirectory =>
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData),
                "TDG Dash Studio",
                "previews");

        /// <summary>
        /// Путь к миниатюре проекта.
        /// </summary>
        public static string GetPreviewPath(string projectPath)
        {
            string normalized = (projectPath ?? "").Trim().ToLowerInvariant();
            byte[] hash = SHA256.HashData(
                Encoding.UTF8.GetBytes(normalized));
            string key = Convert.ToHexString(hash)[..16];

            return Path.Combine(PreviewDirectory, $"{key}.png");
        }

        /// <summary>
        /// Сохраняет готовый PNG-снимок.
        /// </summary>
        public static bool TrySave(string projectPath, byte[] png)
        {
            try
            {
                string path = GetPreviewPath(projectPath);
                Directory.CreateDirectory(PreviewDirectory);
                File.WriteAllBytes(path, png);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Удаляет старую миниатюру проекта.
        /// </summary>
        public static void Remove(string projectPath)
        {
            try
            {
                string path = GetPreviewPath(projectPath);

                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Кэш миниатюр не критичен.
            }
        }
    }
}
