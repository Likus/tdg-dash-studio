// ============================================================================
// ProjectViewModel.Splash.cs
// ============================================================================
// Заставка проекта: отдельный PNG в файле проекта, не в библиотеке.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;

namespace tdg_dash_studio.ViewModels
{
    public partial class ProjectViewModel
    {
        private string _splashRelativePath = "";
        private string _splashFileName = "";

        /// <summary>
        /// Возникает при выборе или удалении заставки проекта.
        /// </summary>
        public event EventHandler? SplashChanged;

        /// <summary>
        /// Есть ли у проекта своя заставка.
        /// </summary>
        public bool HasSplash => !string.IsNullOrWhiteSpace(_splashRelativePath);

        /// <summary>
        /// Исходное имя файла заставки для интерфейса.
        /// </summary>
        public string SplashFileName =>
            string.IsNullOrWhiteSpace(_splashFileName)
                ? "logo.png"
                : _splashFileName;

        /// <summary>
        /// Полный путь к заставке проекта или пустая строка.
        /// </summary>
        public string GetSplashFullPath() =>
            HasSplash ? _storage.GetWorkPath(_splashRelativePath) : "";

        /// <summary>
        /// Копирует выбранный PNG в проект и делает его заставкой.
        /// </summary>
        public bool SetSplashImage(string sourcePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sourcePath) ||
                    !File.Exists(sourcePath))
                {
                    _notificationService.ShowError("Файл заставки не найден.");
                    return false;
                }

                _splashRelativePath = _storage.CopySplashToWork(sourcePath);
                _splashFileName = Path.GetFileName(sourcePath);
                NotifySplashChanged();
                MarkAsDirty();
                return true;
            }
            catch (Exception ex)
            {
                _notificationService.ShowError(
                    $"Не удалось добавить заставку: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Удаляет заставку проекта.
        /// </summary>
        public void ClearSplashImage()
        {
            DeleteSplashFile();
            _splashRelativePath = "";
            _splashFileName = "";
            NotifySplashChanged();
            MarkAsDirty();
        }

        private void SetSplashState(string? relativePath, string? fileName)
        {
            _splashRelativePath = relativePath ?? "";
            _splashFileName = fileName ?? "";

            if (HasSplash && !File.Exists(GetSplashFullPath()))
                _splashRelativePath = "";

            NotifySplashChanged();
        }

        private void DeleteSplashFile()
        {
            string path = GetSplashFullPath();

            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Заставка не критична: состояние проекта всё равно очищается.
            }
        }

        private void NotifySplashChanged()
        {
            OnPropertyChanged(nameof(HasSplash));
            OnPropertyChanged(nameof(SplashFileName));
            SplashChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
