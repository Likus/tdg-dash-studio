// ============================================================================
// ElementsListPanel.axaml.cs
// ============================================================================
// Панель списка элементов на текущей странице.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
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

        private async void OnMoveUpClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                vm.EditorVM.MoveElementUp();
        }

        private async void OnMoveDownClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                vm.EditorVM.MoveElementDown();
        }

        private async void OnRemoveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                await vm.EditorVM.RemoveElementAsync();
        }
    }
}