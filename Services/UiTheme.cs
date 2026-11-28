// ============================================================================
// UiTheme.cs
// ============================================================================
// Доступ к цветам темы из кода, где нельзя использовать DynamicResource.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using Avalonia;
using Avalonia.Media;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Получение кистей текущей темы.
    /// </summary>
    public static class UiTheme
    {
        /// <summary>
        /// Возвращает кисть по ключу ресурса или запасной цвет.
        /// </summary>
        public static IBrush Brush(string resourceKey, string fallback)
        {
            if (Application.Current is { } application &&
                application.Resources.TryGetResource(
                    resourceKey,
                    application.ActualThemeVariant,
                    out object? value) &&
                value is IBrush brush)
            {
                return brush;
            }

            return new SolidColorBrush(Color.Parse(fallback));
        }
    }
}
