// ============================================================================
// ExportViewModel.cs
// ============================================================================
// Сборка проекта в нативный пакет Dash7: выбор папки, запуск и отчёт.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Export;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Управляет сборкой нативного пакета для панели: scr.txt и System/.
    /// </summary>
    public class ExportViewModel
    {
        private readonly EditorState _editor;
        private readonly AssetLibrary _assets;
        private readonly LogicState _logic;
        private readonly ProjectViewModel _project;
        private readonly DialogService _dialogService;
        private readonly NotificationService _notificationService;
        private readonly ScrExportService _exportService = new();

        public ExportViewModel(
            EditorState editor,
            AssetLibrary assets,
            LogicState logic,
            ProjectViewModel project,
            DialogService dialogService,
            NotificationService notificationService)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _logic = logic ?? throw new ArgumentNullException(nameof(logic));
            _project = project ?? throw new ArgumentNullException(nameof(project));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        }

        /// <summary>
        /// Спрашивает папку и собирает пакет для панели.
        /// </summary>
        public async Task ExportAsync()
        {
            var folder = await _dialogService.ShowOpenFolderDialogAsync(
                "Куда собрать пакет для панели");
            if (string.IsNullOrWhiteSpace(folder))
                return;

            _notificationService.ShowInfo("Сборка пакета для панели...");

            ExportResult result;
            try
            {
                var elements = _editor.Elements.ToList();
                var assetsSnapshot = new AssetLibrary();

                foreach (var image in _assets.Images)
                    assetsSnapshot.AddImage(image);

                foreach (var color in _assets.Colors)
                    assetsSnapshot.AddColor(color);

                foreach (var font in _assets.Fonts)
                    assetsSnapshot.AddFont(font);

                var logicLines = LogicTextGenerator.Generate(_logic);
                string splashImagePath = _project.GetSplashFullPath();

                if (string.IsNullOrWhiteSpace(splashImagePath))
                {
                    // Заставка по умолчанию из настроек интерфейса.
                    splashImagePath = UiLayoutSettingsService
                        .Load()
                        .SplashImagePath;
                }

                result = await Task.Run(
                    () => _exportService.Export(
                        folder,
                        elements,
                        assetsSnapshot,
                        logicLines,
                        splashImagePath));
            }
            catch (Exception ex)
            {
                _notificationService.ShowError($"Ошибка сборки пакета: {ex.Message}");
                return;
            }

            if (!result.Succeeded)
            {
                _notificationService.ShowError("Сборка не выполнена. Проверьте отчёт.");
                await _dialogService.ShowReportAsync(
                    "Сборка не выполнена",
                    "Файлы не записаны",
                    FormatReport(result));
                return;
            }

            _notificationService.ShowSuccess(
                $"Собрано элементов: {result.ElementsExported}");

            await _dialogService.ShowReportAsync(
                "Сборка завершена",
                "Пакет для панели собран",
                FormatReport(result));
        }

        private static string FormatReport(ExportResult result)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Папка: {result.OutputDirectory}");

            if (!string.IsNullOrWhiteSpace(result.ScrPath))
                builder.AppendLine($"scr.txt: {result.ScrPath}");

            builder.AppendLine($"Элементов: {result.ElementsExported}");
            builder.AppendLine($"Изображений в System/: {result.ImagesExported}");
            builder.AppendLine($"Цветов в палитре: {result.ColorsExported}");
            builder.AppendLine($"Шрифтов .fon в System/: {result.FontsExported}");

            if (result.Errors.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Ошибки:");

                foreach (var error in result.Errors)
                    builder.AppendLine($"- {error}");
            }

            if (result.Warnings.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Замечания:");

                foreach (var warning in result.Warnings)
                    builder.AppendLine($"- {warning}");
            }

            return builder.ToString().TrimEnd();
        }
    }
}
