// ============================================================================
// MessagesWindow.axaml.cs
// ============================================================================
// Журнал сообщений: история уведомлений приложения.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using Avalonia.Controls;
using Avalonia.Interactivity;
using tdg_dash_studio.ViewModels;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.Views
{
    public partial class MessagesWindow : BaseDialog
    {
        public MessagesWindow() => InitializeComponent();

        private void OnClearClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                vm.ClearNotificationHistory();
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
    }
}
