// ============================================================================
// BaseDialog.axaml.cs
// ============================================================================
// Базовый класс для кастомных модальных диалогов приложения.
// Применяет общую тему и предоставляет базовую структуру.
//
// Автор: Likus
// 28.11.2026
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
            Classes.Add("dialog");
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowDecorations = WindowDecorations.Full;
        }
    }
}
