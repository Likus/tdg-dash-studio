// ============================================================================
// DialogService.cs
// ============================================================================
// Сервис для показа модальных диалогов.
// Обёртка над кастомными диалогами (ConfirmDialog) и системными диалогами
// выбора файлов (StorageProvider).
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Сервис для показа модальных диалогов.
    /// </summary>
    public class DialogService
    {
        private readonly Window _owner;

        /// <summary>
        /// Создаёт экземпляр DialogService.
        /// </summary>
        /// <param name="owner">Родительское окно для модальных диалогов.</param>
        public DialogService(Window owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        }

        /// <summary>
        /// Показывает диалог подтверждения "Да/Нет".
        /// </summary>
        /// <param name="title">Заголовок диалога.</param>
        /// <param name="message">Сообщение для пользователя.</param>
        /// <returns>True, если пользователь нажал "Да"; иначе False.</returns>
        public async Task<bool> ShowConfirmAsync(string title, string message)
        {
            return await ConfirmDialog.ShowAsync(_owner, title, message);
        }

        /// <summary>
        /// Показывает диалог с тремя кнопками: Да, Нет, Отмена.
        /// </summary>
        public async Task<DialogResult> ShowYesNoCancelAsync(string title, string message)
        {
            return await YesNoCancelDialog.ShowAsync(_owner, title, message);
        }

        /// <summary>
        /// Показывает диалог открытия файла.
        /// </summary>
        /// <param name="title">Заголовок диалога (опционально).</param>
        /// <param name="filters">Фильтры типов файлов (опционально).</param>
        /// <returns>Путь к выбранному файлу или null, если пользователь отменил выбор.</returns>
        public async Task<string?> ShowOpenFileDialogAsync(
            string? title = null,
            IReadOnlyList<FilePickerFileType>? filters = null)
        {
            var storageProvider = _owner.StorageProvider;

            var options = new FilePickerOpenOptions
            {
                Title = title ?? "Открыть файл",
                AllowMultiple = false,
                FileTypeFilter = filters
            };

            var result = await storageProvider.OpenFilePickerAsync(options);

            if (result.Count > 0)
            {
                return result[0].TryGetLocalPath();
            }

            return null;
        }

        /// <summary>
        /// Показывает диалог сохранения файла.
        /// </summary>
        /// <param name="title">Заголовок диалога (опционально).</param>
        /// <param name="defaultFileName">Имя файла по умолчанию (опционально).</param>
        /// <param name="filters">Фильтры типов файлов (опционально).</param>
        /// <returns>Путь к файлу для сохранения или null, если пользователь отменил выбор.</returns>
        public async Task<string?> ShowSaveFileDialogAsync(
            string? title = null,
            string? defaultFileName = null,
            IReadOnlyList<FilePickerFileType>? filters = null)
        {
            var storageProvider = _owner.StorageProvider;

            var options = new FilePickerSaveOptions
            {
                Title = title ?? "Сохранить файл",
                SuggestedFileName = defaultFileName,
                FileTypeChoices = filters
            };

            var result = await storageProvider.SaveFilePickerAsync(options);

            if (result != null)
            {
                return result.TryGetLocalPath();
            }

            return null;
        }

        /// <summary>
        /// Диалог добавления цвета.
        /// </summary>
        public async Task<ColorEditResult?> ShowAddColorAsync(
            string name,
            string hex)
        {
            return await ColorEditDialog.ShowAddAsync(
                _owner,
                name,
                hex);
        }

        /// <summary>
        /// Диалог редактирования цвета.
        /// </summary>
        public async Task<ColorEditResult?> ShowEditColorAsync(
            string name,
            string hex,
            string usage)
        {
            return await ColorEditDialog.ShowEditAsync(
                _owner,
                name,
                hex,
                usage);
        }

        /// <summary>
        /// Показывает диалог выбора папки.
        /// </summary>
        /// <param name="title">Заголовок диалога (опционально).</param>
        /// <returns>Путь к выбранной папке или null, если пользователь отменил выбор.</returns>
        public async Task<string?> ShowOpenFolderDialogAsync(string? title = null)
        {
            var storageProvider = _owner.StorageProvider;

            var options = new FolderPickerOpenOptions
            {
                Title = title ?? "Выбрать папку",
                AllowMultiple = false
            };

            var result = await storageProvider.OpenFolderPickerAsync(options);

            if (result.Count > 0)
            {
                return result[0].TryGetLocalPath();
            }

            return null;
        }

        /// <summary>
        /// Показывает отчёт с многострочным текстом.
        /// </summary>
        public async Task ShowReportAsync(string title, string header, string message)
        {
            await ReportDialog.ShowAsync(_owner, title, header, message);
        }
    }
}
