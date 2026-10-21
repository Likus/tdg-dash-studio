// ============================================================================
// BaseDialog.axaml.cs
// ============================================================================
// Базовый класс для кастомных модальных диалогов приложения.
// Применяет общую тему и предоставляет базовую структуру.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using Avalonia.Controls;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Базовый класс для модальных диалогов.
    /// Наследники переопределяют контент через ContentPresenter.
    /// </summary>
    public class BaseDialog : Window
    {
        protected BaseDialog()
        {
            // Применяем общую тему
            Background = Avalonia.Media.Brush.Parse("#2D2D30");
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowDecorations = WindowDecorations.Full;
        }
    }
}