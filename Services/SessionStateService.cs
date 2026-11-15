// ============================================================================
// SessionStateService.cs
// ============================================================================
// Хранит состояние последнего сеанса вне рабочей папки _work/,
// чтобы путь к файлу проекта не попадал в сам архив .tdgds.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using System.IO;
using System.Text.Json;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Сохраняет и восстанавливает путь к последнему открытому файлу проекта.
    /// </summary>
    public class SessionStateService
    {
        private const string FileName = "session.json";

        private readonly string _filePath;

        /// <summary>
        /// Создаёт сервис, привязанный к папке приложения.
        /// </summary>
        public SessionStateService()
        {
            _filePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                FileName);
        }

        /// <summary>
        /// Возвращает путь к последнему проекту или null, если он не сохранён.
        /// </summary>
        public string? LoadLastProjectPath()
        {
            try
            {
                if (!File.Exists(_filePath))
                    return null;

                var json = File.ReadAllText(_filePath);
                var state = JsonSerializer.Deserialize<SessionState>(json);
                string? path = state?.LastProjectPath;

                return string.IsNullOrWhiteSpace(path) ? null : path;
            }
            catch
            {
                // Повреждённый файл сеанса не должен мешать запуску.
                return null;
            }
        }

        /// <summary>
        /// Запоминает путь к последнему проекту. Пустой путь очищает состояние.
        /// </summary>
        public void SaveLastProjectPath(string? projectPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(projectPath))
                {
                    if (File.Exists(_filePath))
                        File.Delete(_filePath);

                    return;
                }

                var state = new SessionState
                {
                    LastProjectPath = projectPath
                };

                var json = JsonSerializer.Serialize(
                    state,
                    new JsonSerializerOptions { WriteIndented = true });

                File.WriteAllText(_filePath, json);
            }
            catch
            {
                // Не критично: при следующем запуске путь просто не восстановится.
            }
        }

        /// <summary>
        /// Данные файла сеанса.
        /// </summary>
        private class SessionState
        {
            public string? LastProjectPath { get; set; }
        }
    }
}
