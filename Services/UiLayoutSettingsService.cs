// ============================================================================
// UiLayoutSettingsService.cs
// ============================================================================
// Чтение и запись ui.layout.json рядом с приложением.
// Если папка приложения недоступна для записи, используется %APPDATA%.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;
using System.Text.Json;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Хранит размеры панелей между запусками приложения.
    /// </summary>
    public static class UiLayoutSettingsService
    {
        private const string FileName = "ui.layout.json";

        private static string PrimaryPath =>
            Path.Combine(AppContext.BaseDirectory, FileName);

        private static string FallbackPath =>
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData),
                "TDG Dash Studio",
                FileName);

        /// <summary>
        /// Загружает настройки или возвращает значения по умолчанию.
        /// </summary>
        public static UiLayoutSettings Load()
        {
            try
            {
                string path = File.Exists(PrimaryPath)
                    ? PrimaryPath
                    : FallbackPath;

                if (!File.Exists(path))
                    return new UiLayoutSettings();

                string json = File.ReadAllText(path);

                return JsonSerializer.Deserialize<UiLayoutSettings>(json)
                       ?? new UiLayoutSettings();
            }
            catch
            {
                return new UiLayoutSettings();
            }
        }

        /// <summary>
        /// Сохраняет настройки. Ошибки записи не должны мешать работе.
        /// </summary>
        public static void Save(UiLayoutSettings settings)
        {
            if (settings is null)
                return;

            string json = JsonSerializer.Serialize(
                settings,
                new JsonSerializerOptions { WriteIndented = true });

            if (TryWrite(PrimaryPath, json))
                return;

            TryWrite(FallbackPath, json);
        }

        private static bool TryWrite(string path, string json)
        {
            try
            {
                string? directory = Path.GetDirectoryName(path);

                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(path, json);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
