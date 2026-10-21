// ============================================================================
// AppInfo.cs
// ============================================================================
// Статический класс с метаинформацией о приложении..
// 
// Автор: Likus
// 21.10.2026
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
    }
}