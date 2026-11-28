// ============================================================================
// LogicEditorWindow.Theme.cs
// ============================================================================
// Реакция редактора логики на смену светлой/тёмной темы.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using Avalonia.Media;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow
    {
        /// <summary>
        /// Вторичный текст на светлых панелях инспектора и палитры.
        /// </summary>
        private static IBrush PanelMutedText =>
            UiTheme.Brush("UiTextSecondary", "#AAAAAA");

        private void SubscribeToThemeChanges()
        {
            ActualThemeVariantChanged += (_, _) =>
            {
                if (_vm is not null)
                {
                    BuildInputPalette();
                    Rebuild();
                }
            };
        }
    }
}
