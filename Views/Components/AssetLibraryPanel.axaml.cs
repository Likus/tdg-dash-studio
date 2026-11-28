// ============================================================================
// AssetLibraryPanel.axaml.cs
// ============================================================================
// Панель библиотеки ассетов (изображения, цвета, шрифты).
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using Avalonia.Controls;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views.Components
{
    public partial class AssetLibraryPanel : UserControl
    {
        public AssetLibraryPanel() => InitializeComponent();

        private async void OnAddImageClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm) await vm.AddImageAsync();
        }

        private async void OnAddColorClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm) await vm.AddColorAsync();
        }

        private async void OnEditColorClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm)
                await vm.EditSelectedColorAsync();
        }

        private async void OnColorDoubleTapped(object? sender, Avalonia.Input.TappedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm)
                await vm.EditSelectedColorAsync();
        }

        private void OnDuplicateColorClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm) vm.DuplicateColor();
        }

        private async void OnAddFontClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm) await vm.AddFontAsync();
        }

        private async void OnRemoveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm) await vm.RemoveSelectedAssetAsync();
        }

        private async void OnRemoveUnusedClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is AssetLibraryViewModel vm) await vm.RemoveUnusedAssetsAsync();
        }

        private void OnTabSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (e.Source is not TabControl) return;

            if (DataContext is AssetLibraryViewModel vm)
            {
                vm.SelectedImage = null;
                vm.SelectedColor = null;
                vm.SelectedFont = null;
            }
        }
    }
}
