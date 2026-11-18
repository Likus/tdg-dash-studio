// ============================================================================
// ElementsListPanel.axaml.cs
// ============================================================================
// Панель списка элементов на текущей странице.
// 
// Автор: Likus
// 18.11.2026
// ============================================================================

using Avalonia.Controls;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views.Components
{
    public partial class ElementsListPanel : UserControl
    {
        public ElementsListPanel()
        {
            InitializeComponent();
        }

        private void OnMoveUpClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is EditorViewModel vm)
                vm.MoveElementUp();
        }

        private void OnMoveDownClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is EditorViewModel vm)
                vm.MoveElementDown();
        }

        private async void OnRemoveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is EditorViewModel vm)
                await vm.RemoveElementAsync();
        }
    }
}
