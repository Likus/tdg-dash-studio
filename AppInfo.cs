// ============================================================================
// AppInfo.cs
// ============================================================================
// Статический класс с метаинформацией о приложении..
// 
// Автор: Likus
// 10.2026
// ============================================================================

namespace tdg_dash_studio
{
    /// <summary>
    /// Метаинформация о приложении. Все свойства статические, 
    /// так как представляют собой конфигурацию, а не состояние.
    /// </summary>
    public static class AppInfo
    {
        /// <summary>
        /// Название приложения.
        /// </summary>
        public const string Name = "TDG Dash Studio";

        /// <summary>
        /// Версия приложения в формате Major.Minor.Patch.Build.
        /// </summary>
        public const string Version = "0.0.2";

        /// <summary>
        /// Полное название для отображения (например, в заголовке "О программе").
        /// </summary>
        public static string FullName => $"{Name} v{Version}";

        /// <summary>
        /// Версия формата сохранения проекта .tdgds
        /// </summary>
        public const string FormatVersion = "1.0";

        // ========================================================================
        // Константы для работы с проектами (ProjectViewModel / ProjectStorage)
        // ========================================================================

        /// <summary>
        /// Идентификатор формата файла проекта (для валидации при загрузке).
        /// </summary>
        public const string FormatId = "TDG_DASH_STUDIO_PROJECT";

        /// <summary>
        /// Расширение файла проекта (например, ".tdgds").
        /// </summary>
        public const string ProjectFileExtension = ".tdgds";

        /// <summary>
        /// Шаблон фильтра для диалогов выбора файлов (например, "*.tdgds").
        /// </summary>
        public const string ProjectFilePattern = "*.tdgds";

        /// <summary>
        /// Общее количество страниц в проекте по умолчанию.
        /// </summary>
        public const int TotalPages = 10;
    }
}