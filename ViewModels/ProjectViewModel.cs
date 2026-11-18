// ============================================================================
// ProjectViewModel.cs
// ============================================================================
// Управляет жизненным циклом проекта: создание, открытие, сохранение, 
// отслеживание изменений и загрузка последнего сеанса.
// 
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Fonts;
using tdg_dash_studio.Services.Import;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Управляет жизненным циклом проекта и его состоянием сохранения.
    /// </summary>
    public class ProjectViewModel : ObservableObject
    {
        private readonly EditorState _editor;
        private readonly AssetLibrary _assets;
        private readonly LogicState _logic;
        private readonly DialogService _dialogService;
        private readonly NotificationService _notificationService;
        private readonly AutosaveService _autosave;
        private readonly SessionStateService _sessionState;

        private string? _currentProjectPath;
        private bool _isDirty;
        private DateTimeOffset _createdAt;

        /// <summary>
        /// Дата создания проекта. Сохраняется между сохранениями.
        /// </summary>
        public DateTimeOffset CreatedAt => _createdAt;

        /// <summary>
        /// История отменяемых действий редактора.
        /// </summary>
        public CommandHistory History { get; } = new();

        /// <summary>
        /// Создаёт экземпляр ProjectViewModel.
        /// </summary>
        public ProjectViewModel(
            EditorState editor,
            AssetLibrary assets,
            LogicState logic,
            DialogService dialogService,
            NotificationService notificationService)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _logic = logic ?? throw new ArgumentNullException(nameof(logic));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));

            _createdAt = DateTimeOffset.UtcNow;

            var storage = new ProjectStorage();
            storage.InitializeWorkDirectory();
            _autosave  = new AutosaveService(storage, CreateSnapshotInternal, TimeSpan.FromSeconds(0.6));
            _sessionState = new SessionStateService();

            _editor.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(EditorState.CurrentPage))
                    MarkAsDirty();
            };
            _editor.ElementsCollectionChanged += (_, _) => MarkAsDirty();
            _assets.AssetsChanged += (_, _) => MarkAsDirty();
            _logic.Changed += (_, _) => MarkAsDirty();
        }

        /// <summary>
        /// Флаг наличия несохранённых изменений в проекте.
        /// </summary>
        public bool IsDirty
        {
            get => _isDirty;
            private set
            {
                if (SetProperty(ref _isDirty, value))
                {
                    OnPropertyChanged(nameof(WindowTitle));
                }
            }
        }

        /// <summary>
        /// Имя файла открытого проекта или «Без имени» для нового проекта.
        /// </summary>
        public string ProjectFileName =>
            string.IsNullOrEmpty(_currentProjectPath)
                ? "Без имени"
                : Path.GetFileName(_currentProjectPath);

        /// <summary>
        /// Заголовок главного окна: имя файла проекта и индикатор
        /// несохранённых изменений.
        /// </summary>
        public string WindowTitle
        {
            get
            {
                string dirtyMark = IsDirty ? " *" : "";
                return $"{AppInfo.Name} — {ProjectFileName}{dirtyMark}";
            }
        }

        /// <summary>
        /// Помечает проект как изменённый и запускает таймер автосейва.
        /// </summary>
        public void MarkAsDirty()
        {
            if (!_isDirty) IsDirty = true;
            _autosave.Trigger();
        }

        /// <summary>
        /// Помечает проект как сохранённый.
        /// </summary>
        public void MarkAsClean() => IsDirty = false;

        /// <summary>
        /// Собирает текущее состояние в ProjectDocument для сохранения.
        /// </summary>
        public ProjectDocument GetSnapshot() => CreateSnapshotInternal();

        private ProjectDocument CreateSnapshotInternal() => new()
        {
            Metadata = new ProjectMetadata
            {
                Format = AppInfo.FormatId,
                Version = AppInfo.FormatVersion,
                App = AppInfo.FullName,
                CreatedAt = CreatedAt.ToString("O"),
                ModifiedAt = DateTimeOffset.UtcNow.ToString("O"),
                TotalPages = AppInfo.TotalPages
            },
            Canvas = new CanvasSettings { Width = 1024, Height = 600 },
            Assets = new ProjectAssets
            {
                Images = new ObservableCollection<ImageAsset>(_assets.Images),
                Colors = new ObservableCollection<ColorAsset>(_assets.Colors),
                Fonts = new ObservableCollection<FontAsset>(_assets.Fonts)
            },
            Elements = _editor.Elements.ToList(),
            Logic = _logic.ToDocument()
        };

        /// <summary>
        /// Создаёт новый пустой проект.
        /// </summary>
        public async Task CreateNewProjectAsync()
        {
            if (IsDirty && !await _dialogService.ShowConfirmAsync("Создать новый проект", "Все несохранённые изменения будут потеряны. Продолжить?"))
                return;

            try
            {
                // Сначала отпускаем шрифты и кэш текста: иначе Windows
                // может не дать удалить файлы шрифтов открытого проекта.
                _assets.ReleaseResources();
                TextBitmapCache.Clear();

                var storage = new ProjectStorage();
                storage.ClearWorkDirectory();
                _editor.Clear();
                _assets.Clear();
                _logic.Clear();
                _logic.Reconcile(_editor.Elements);

                RememberProjectPath(null);
                _createdAt = DateTimeOffset.UtcNow;
                MarkAsClean();
                History.Clear();
                _notificationService.ShowSuccess("Создан новый проект");
            }
            catch (Exception ex)
            {
                _notificationService.ShowError(
                    $"Не удалось создать новый проект: {ex.Message}");
            }
        }

        /// <summary>
        /// Открывает существующий проект из файла.
        /// </summary>
        public async Task OpenProjectAsync()
        {
            if (IsDirty && !await _dialogService.ShowConfirmAsync("Открыть проект", "Все несохранённые изменения будут потеряны. Продолжить?"))
                return;

            var filters = new FilePickerFileType[] { new(AppInfo.Name) { Patterns = new[] { AppInfo.ProjectFilePattern } } };
            var filePath = await _dialogService.ShowOpenFileDialogAsync("Открыть проект", filters);
            if (string.IsNullOrEmpty(filePath)) return;

            try
            {
                _notificationService.ShowInfo("Загрузка проекта...");

                // Освобождаем файлы текущего проекта до очистки _work/.
                _assets.ReleaseResources();
                TextBitmapCache.Clear();

                var storage = new ProjectStorage();
                bool isChecksumValid = await Task.Run(() => storage.LoadFromFile(filePath));
                var document = storage.LoadProjectJson();
                
                if (document != null)
                {
                    LoadFromDocument(document, filePath);
                    RememberProjectPath(filePath);

                    if (isChecksumValid)
                    {
                        _notificationService.ShowSuccess($"Проект открыт: {Path.GetFileName(filePath)}");
                    }
                    else
                    {
                        _notificationService.ShowWarning(
                            "Проект открыт, но контрольная сумма не совпадает: файлы могли быть изменены.");
                    }

                    foreach (var warning in storage.LoadWarnings)
                        _notificationService.ShowWarning(warning);
                }
                else
                {
                    _notificationService.ShowError("Не удалось прочитать данные проекта.");
                }
            }
            catch (Exception ex)
            {
                _notificationService.ShowError($"Ошибка открытия: {ex.Message}");
            }
        }

        /// <summary>
        /// Импортирует проект Dash7 из scr.txt в новый проект.
        /// Текущий проект заменяется, исходные файлы только читаются.
        /// </summary>
        public async Task ImportProjectAsync()
        {
            if (IsDirty && !await _dialogService.ShowConfirmAsync(
                    "Импорт проекта",
                    "Текущий проект будет заменён импортированным. Продолжить?"))
            {
                return;
            }

            var filters = new FilePickerFileType[]
            {
                new("scr.txt") { Patterns = new[] { "scr.txt", "*.txt" } }
            };

            string? scrPath = await _dialogService.ShowOpenFileDialogAsync(
                "Импорт проекта Dash7",
                filters);

            if (string.IsNullOrEmpty(scrPath))
                return;

            try
            {
                _notificationService.ShowInfo("Импорт проекта...");

                string? systemDirectory = Path.GetDirectoryName(scrPath);
                var importer = new ScrImportService();
                ScrImportResult result = await Task.Run(() =>
                    importer.ImportFile(scrPath, systemDirectory));

                if (result.HasErrors &&
                    !await _dialogService.ShowConfirmAsync(
                        "Импорт с ошибками",
                        "В файле есть ошибки разбора. Импортировать доступные данные?"))
                {
                    return;
                }

                var projectImporter = new ScrProjectImporter();
                var resourceDiagnostics = projectImporter.Apply(
                    result,
                    systemDirectory,
                    _editor,
                    _assets,
                    _logic,
                    new ProjectStorage(),
                    GetSnapshot);

                foreach (var diagnostic in resourceDiagnostics)
                {
                    if (!result.Diagnostics.Any(item =>
                            item.Message == diagnostic.Message))
                    {
                        result.Diagnostics.Add(diagnostic);
                    }
                }

                RememberProjectPath(null);
                _createdAt = DateTimeOffset.UtcNow;
                MarkAsDirty();
                History.Clear();

                string header = result.HasErrors
                    ? "Импорт завершён с ошибками"
                    : "Импорт завершён";

                _notificationService.ShowSuccess(
                    $"Импортирован проект: {result.Elements.Count} элементов, " +
                    $"{result.Assets.Images.Count} изображений.");

                await _dialogService.ShowReportAsync(
                    "Импорт проекта",
                    header,
                    BuildImportReport(scrPath, result));
            }
            catch (Exception ex)
            {
                _notificationService.ShowError($"Ошибка импорта: {ex.Message}");
            }
        }

        private static string BuildImportReport(
            string scrPath,
            ScrImportResult result)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Файл: {scrPath}");
            builder.AppendLine($"Версия: {result.Version ?? "—"}");
            builder.AppendLine($"Изображений: {result.Assets.Images.Count}");
            builder.AppendLine($"Цветов: {result.Assets.Colors.Count}");
            builder.AppendLine($"Шрифтов: {result.Assets.Fonts.Count}");
            builder.AppendLine($"Элементов: {result.Elements.Count}");
            builder.AppendLine(
                $"Нод логики: {result.Logic?.Nodes.Count ?? 0}");
            builder.AppendLine($"Предупреждений: {result.WarningCount}");
            builder.AppendLine(
                $"Ошибок: {result.Diagnostics.Count(item => item.IsError)}");

            if (result.Diagnostics.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Сообщения:");

                foreach (var item in result.Diagnostics
                             .OrderBy(item => item.LineNumber)
                             .ThenBy(item => item.Message))
                {
                    string kind = item.IsError ? "Ошибка" : "Предупреждение";
                    string line = item.LineNumber > 0
                        ? $"Строка {item.LineNumber}: "
                        : "";
                    builder.AppendLine($"{kind}: {line}{item.Message}");
                }
            }

            return builder.ToString().TrimEnd();
        }

        /// <summary>
        /// Сохраняет текущий проект (или вызывает SaveProjectAsAsync, если путь не задан).
        /// </summary>
        public async Task SaveProjectAsync()
        {
            if (string.IsNullOrEmpty(_currentProjectPath))
            {
                await SaveProjectAsAsync();
                return;
            }
            await ExecuteSaveAsync(_currentProjectPath);
        }

        /// <summary>
        /// Сохраняет проект в новый файл.
        /// </summary>
        public async Task SaveProjectAsAsync()
        {
            var filters = new FilePickerFileType[] { new(AppInfo.Name) { Patterns = new[] { AppInfo.ProjectFilePattern } } };
            var filePath = await _dialogService.ShowSaveFileDialogAsync("Сохранить проект как", AppInfo.ProjectFileExtension, filters);
            if (string.IsNullOrEmpty(filePath)) return;

            SetCurrentProjectPath(filePath);
            await ExecuteSaveAsync(filePath);
        }

        /// <summary>
        /// Запрашивает сохранение перед закрытием приложения.
        /// </summary>
        public async Task<bool> SaveBeforeCloseAsync()
        {
            if (!IsDirty) return true;
            
            var result = await _dialogService.ShowYesNoCancelAsync("Сохранить изменения?", "Проект содержит несохранённые изменения. Сохранить перед закрытием?");
            if (result == DialogResult.Yes)
            {
                await SaveProjectAsync();
                return !IsDirty;
            }
            return result == DialogResult.No;
        }

        /// <summary>
        /// Пытается загрузить последний проект из _work/ при запуске.
        /// Повреждённый project.json не должен ронять приложение: файл убирается в .corrupt,
        /// после чего создаётся пустой проект.
        /// </summary>
        public void TryLoadLastProject()
        {
            var storage = new ProjectStorage();

            try
            {
                storage.InitializeWorkDirectory();
                var document = storage.LoadProjectJson();

                if (document != null)
                {
                    bool hasElements = document.Elements != null && document.Elements.Any();
                    bool hasAssets = document.Assets != null && (document.Assets.Images.Any() || document.Assets.Colors.Any() || document.Assets.Fonts.Any());

                    if (hasElements || hasAssets)
                    {
                        LoadFromDocument(document, null);

                        // Восстанавливаем путь к файлу, чтобы «Сохранить»
                        // перезаписывал открытый ранее проект без диалога.
                        string? lastPath = _sessionState.LoadLastProjectPath();
                        if (!string.IsNullOrEmpty(lastPath) && File.Exists(lastPath))
                            SetCurrentProjectPath(lastPath);

                        _notificationService.ShowInfo("Загружен последний сеанс работы");

                        foreach (var warning in storage.LoadWarnings)
                            _notificationService.ShowWarning(warning);

                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                var quarantinePath = storage.QuarantineProjectJson();
                var suffix = quarantinePath != null
                    ? $" Файл сохранён как \"{Path.GetFileName(quarantinePath)}\"."
                    : "";

                _notificationService.ShowError($"Не удалось восстановить последний сеанс: {ex.Message}{suffix}");
            }

            _editor.Clear();
            _assets.Clear();
            RememberProjectPath(null);
            _logic.Clear();
            _logic.Reconcile(_editor.Elements);
            _createdAt = DateTimeOffset.UtcNow;
            MarkAsClean();
            _notificationService.ShowInfo("Создан новый пустой проект");
        }

        private void LoadFromDocument(ProjectDocument document, string? filePath)
        {
            _logic.BeginLoad();

            try
            {
                _editor.Clear();
                _assets.Clear();

                if (document.Assets != null)
                {
                    if (document.Assets.Images != null) foreach (var img in document.Assets.Images) _assets.AddImage(img);
                    if (document.Assets.Colors != null) foreach (var col in document.Assets.Colors) _assets.AddColor(col);
                    if (document.Assets.Fonts != null) foreach (var font in document.Assets.Fonts) _assets.AddFont(font);
                }

                if (document.Elements != null)
                {
                    foreach (var element in document.Elements) _editor.AddElement(element);
                }
            }
            finally
            {
                _logic.EndLoad();
            }

            ElementAutoSizeService.Fit(_editor.Elements, _assets);
            _logic.LoadFromDocument(document.Logic, _editor.Elements);
            SetCurrentProjectPath(filePath);

            if (DateTimeOffset.TryParse(document.Metadata?.CreatedAt, out var createdAt))
                _createdAt = createdAt;
            else
                _createdAt = DateTimeOffset.UtcNow;

            // Команды прошлого проекта не должны откатывать элементы
            // только что открытого проекта.
            History.Clear();
            MarkAsClean();
        }

        /// <summary>
        /// Обновляет путь к файлу проекта и заголовок окна.
        /// </summary>
        private void SetCurrentProjectPath(string? filePath)
        {
            if (string.Equals(_currentProjectPath, filePath, StringComparison.Ordinal))
                return;

            _currentProjectPath = filePath;
            OnPropertyChanged(nameof(ProjectFileName));
            OnPropertyChanged(nameof(WindowTitle));
        }

        /// <summary>
        /// Обновляет путь к проекту и запоминает его между запусками.
        /// </summary>
        private void RememberProjectPath(string? filePath)
        {
            SetCurrentProjectPath(filePath);
            _sessionState.SaveLastProjectPath(filePath);
        }

        private async Task ExecuteSaveAsync(string filePath)
        {
            try
            {
                _notificationService.ShowInfo("Сохранение проекта...");
                var storage = new ProjectStorage();
                var snapshot = GetSnapshot();
                
                storage.SaveProjectJson(snapshot);
                await Task.Run(() => storage.SaveToFile(filePath));
                
                MarkAsClean();
                _sessionState.SaveLastProjectPath(filePath);
                _notificationService.ShowSuccess($"Проект сохранён: {Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                _notificationService.ShowError($"Ошибка сохранения: {ex.Message}");
            }
        }
    }
}
