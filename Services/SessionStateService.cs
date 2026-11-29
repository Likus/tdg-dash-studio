// ============================================================================
// SessionStateService.cs
// ============================================================================
// Хранит состояние последнего сеанса вне рабочей папки _work/:
// путь к последнему проекту и список недавних проектов.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Сохраняет и восстанавливает последний проект и список недавних.
    /// </summary>
    public class SessionStateService
    {
        private const string FileName = "session.json";
        private const int MaxRecentProjects = 10;

        private readonly string _filePath;

        /// <summary>
        /// Создаёт сервис, привязанный к папке приложения,
        /// или к указанному файлу (для тестов).
        /// </summary>
        public SessionStateService(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                FileName);
        }

        /// <summary>
        /// Возвращает путь к последнему проекту или null.
        /// </summary>
        public string? LoadLastProjectPath() =>
            ReadState().LastProjectPath;

        /// <summary>
        /// Возвращает список недавних проектов, начиная с последнего.
        /// </summary>
        public IReadOnlyList<string> LoadRecentProjects() =>
            ReadState().RecentProjects is { } paths
                ? paths.ToArray()
                : Array.Empty<string>();

        /// <summary>
        /// Запоминает последний проект и добавляет его в недавние.
        /// Пустой путь сбрасывает «последний», но не очищает недавние.
        /// </summary>
        public void SaveLastProjectPath(string? projectPath)
        {
            var state = ReadState();

            state.LastProjectPath = string.IsNullOrWhiteSpace(projectPath)
                ? null
                : projectPath;

            if (!string.IsNullOrWhiteSpace(projectPath))
            {
                state.RecentProjects ??= new List<string>();
                state.RecentProjects.RemoveAll(path =>
                    string.Equals(
                        path,
                        projectPath,
                        StringComparison.OrdinalIgnoreCase));

                state.RecentProjects.Insert(0, projectPath);

                if (state.RecentProjects.Count > MaxRecentProjects)
                {
                    state.RecentProjects.RemoveRange(
                        MaxRecentProjects,
                        state.RecentProjects.Count - MaxRecentProjects);
                }
            }

            WriteState(state);
        }

        /// <summary>
        /// Убирает проект из недавних.
        /// </summary>
        public void RemoveRecentProject(string projectPath)
        {
            var state = ReadState();

            if (state.RecentProjects is null)
                return;

            state.RecentProjects.RemoveAll(path =>
                string.Equals(
                    path,
                    projectPath,
                    StringComparison.OrdinalIgnoreCase));

            WriteState(state);
        }

        /// <summary>
        /// Очищает список недавних проектов.
        /// </summary>
        public void ClearRecentProjects()
        {
            var state = ReadState();
            state.RecentProjects = new List<string>();
            WriteState(state);
        }

        private SessionState ReadState()
        {
            try
            {
                if (!File.Exists(_filePath))
                    return new SessionState();

                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<SessionState>(json)
                       ?? new SessionState();
            }
            catch
            {
                // Повреждённый файл сеанса не должен мешать запуску.
                return new SessionState();
            }
        }

        private void WriteState(SessionState state)
        {
            try
            {
                bool empty = string.IsNullOrWhiteSpace(state.LastProjectPath) &&
                             (state.RecentProjects is null ||
                              state.RecentProjects.Count == 0);

                if (empty)
                {
                    if (File.Exists(_filePath))
                        File.Delete(_filePath);

                    return;
                }

                string json = JsonSerializer.Serialize(
                    state,
                    new JsonSerializerOptions { WriteIndented = true });

                File.WriteAllText(_filePath, json);
            }
            catch
            {
                // Не критично: состояние просто не сохранится.
            }
        }

        /// <summary>
        /// Данные файла сеанса.
        /// </summary>
        private class SessionState
        {
            public string? LastProjectPath { get; set; }

            public List<string>? RecentProjects { get; set; }
        }
    }
}
