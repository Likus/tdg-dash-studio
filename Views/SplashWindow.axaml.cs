// ============================================================================
// SplashWindow.axaml.cs
// ============================================================================
// Окно заставки панели: предпросмотр, выбор PNG для проекта
// и настройка заставки по умолчанию.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using tdg_dash_studio.Services;
using tdg_dash_studio.ViewModels;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.Views
{
    public partial class SplashWindow : BaseDialog
    {
        private Bitmap? _previewBitmap;
        private bool _isClosed;

        public SplashWindow()
        {
            InitializeComponent();
        }

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            if (DataContext is MainViewModel vm)
                vm.Project.SplashChanged += OnSplashChanged;

            RefreshPreview();
        }

        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;

            if (DataContext is MainViewModel vm)
                vm.Project.SplashChanged -= OnSplashChanged;

            _previewBitmap?.Dispose();
            _previewBitmap = null;
            base.OnClosed(e);
        }

        private void OnSplashChanged(object? sender, EventArgs e) =>
            RefreshPreview();

        private void RefreshPreview()
        {
            if (_isClosed || DataContext is not MainViewModel vm)
                return;

            UiLayoutSettings settings = UiLayoutSettingsService.Load();
            string defaultPath = settings.SplashImagePath ?? "";
            DefaultText.Text = string.IsNullOrWhiteSpace(defaultPath)
                ? "Не выбрана"
                : defaultPath;

            string projectPath = vm.Project.GetSplashFullPath();
            bool hasProjectSplash = !string.IsNullOrWhiteSpace(projectPath);

            if (hasProjectSplash)
            {
                if (!File.Exists(projectPath))
                {
                    ShowPlaceholder(
                        "Файл заставки проекта не найден",
                        "Заставка проекта: файл не найден");
                    return;
                }

                ShowBitmap(projectPath, "Заставка проекта");
                return;
            }

            if (string.IsNullOrWhiteSpace(defaultPath) ||
                !File.Exists(defaultPath))
            {
                ShowPlaceholder(
                    "Заставка не выбрана",
                    "У проекта нет своей заставки; заставка по умолчанию не выбрана");
                return;
            }

            ShowBitmap(
                defaultPath,
                "Заставка по умолчанию");
        }

        private void ShowBitmap(string path, string origin)
        {
            try
            {
                var bitmap = new Bitmap(path);
                var previous = _previewBitmap;
                _previewBitmap = bitmap;

                PreviewImage.Source = bitmap;
                PreviewImage.IsVisible = true;
                PlaceholderText.IsVisible = false;

                StatusText.Text = $"{origin}: {Path.GetFileName(path)}";
                DetailsText.Text =
                    $"{bitmap.PixelSize.Width} × {bitmap.PixelSize.Height} px";
                previous?.Dispose();
            }
            catch (Exception ex)
            {
                ShowPlaceholder(
                    $"Не удалось открыть PNG: {ex.Message}",
                    "Ошибка заставки");
            }
        }

        private void ShowPlaceholder(string placeholder, string status)
        {
            ReleasePreview();
            PlaceholderText.Text = placeholder;
            PlaceholderText.IsVisible = true;
            StatusText.Text = status;
            DetailsText.Text = "";
        }

        private void ReleasePreview()
        {
            PreviewImage.Source = null;
            PreviewImage.IsVisible = false;
            _previewBitmap?.Dispose();
            _previewBitmap = null;
        }

        private async void OnChooseProjectClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm)
                return;

            var dialog = new DialogService(this);
            string? path = await dialog.ShowOpenFileDialogAsync(
                "Выбрать заставку проекта",
                GetPngFilters());

            if (string.IsNullOrWhiteSpace(path))
                return;

            if (!IsValidPng(path, out string error))
            {
                vm.ShowError(error);
                return;
            }

            // Освобождаем файл заставки, чтобы его можно было заменить.
            ReleasePreview();

            if (vm.Project.SetSplashImage(path))
            {
                vm.ShowSuccess("Заставка проекта выбрана.");
            }
            else
            {
                RefreshPreview();
            }
        }

        private void OnClearProjectClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm)
                return;

            if (!vm.Project.HasSplash)
            {
                vm.ShowInfo("У проекта нет своей заставки.");
                return;
            }

            // Освобождаем файл перед удалением.
            ReleasePreview();
            vm.Project.ClearSplashImage();
            vm.ShowInfo("Заставка проекта убрана.");
        }

        private async void OnChooseDefaultClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm)
                return;

            var dialog = new DialogService(this);
            string? path = await dialog.ShowOpenFileDialogAsync(
                "Выбрать заставку по умолчанию",
                GetPngFilters());

            if (string.IsNullOrWhiteSpace(path))
                return;

            if (!IsValidPng(path, out string error))
            {
                vm.ShowError(error);
                return;
            }

            UiLayoutSettings settings = UiLayoutSettingsService.Load();
            settings.SplashImagePath = path;
            UiLayoutSettingsService.Save(settings);

            vm.ShowSuccess("Заставка по умолчанию выбрана.");
            RefreshPreview();
        }

        private void OnClearDefaultClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm)
                return;

            UiLayoutSettings settings = UiLayoutSettingsService.Load();
            settings.SplashImagePath = "";
            UiLayoutSettingsService.Save(settings);

            vm.ShowInfo("Заставка по умолчанию убрана.");
            RefreshPreview();
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e) =>
            Close();

        private static bool IsValidPng(string path, out string error)
        {
            try
            {
                using var bitmap = new Bitmap(path);
                error = "";
                return bitmap.PixelSize.Width > 0 &&
                       bitmap.PixelSize.Height > 0;
            }
            catch (Exception ex)
            {
                error = $"Не удалось прочитать PNG: {ex.Message}";
                return false;
            }
        }

        private static FilePickerFileType[] GetPngFilters() =>
            new FilePickerFileType[]
            {
                new("PNG") { Patterns = new[] { "*.png" } }
            };
    }
}
