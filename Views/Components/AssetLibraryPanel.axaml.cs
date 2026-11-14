// ============================================================================
// AssetLibraryPanel.axaml.cs
// ============================================================================
// Панель библиотеки ассетов (изображения, цвета, шрифты).
// 
// Автор: Likus
// 14.11.2026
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
            if (DataContext is MainViewModel vm) await vm.AssetsVM.AddImageAsync();
        }

        private async void OnAddColorClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm) await vm.AssetsVM.AddColorAsync();
        }

        private async void OnAddFontClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm) await vm.AssetsVM.AddFontAsync();
        }

        private async void OnRemoveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm) await vm.AssetsVM.RemoveSelectedAssetAsync();
        }

        private async void OnRemoveUnusedClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm) await vm.AssetsVM.RemoveUnusedAssetsAsync();
        }

        private void OnTabSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (e.Source is not TabControl) return;

            if (DataContext is MainViewModel vm)
            {
                vm.SelectedImage = null;
                vm.SelectedColor = null;
                vm.SelectedFont = null;
            }
        }
    }
}