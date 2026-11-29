using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using tdg_dash_studio.Services;

namespace tdg_dash_studio
{
    public partial class MainWindow : Window
    {

        private bool _isClosingConfirmed = false;
        private Views.LogicEditorWindow? _logicWindow;
        private Views.MessagesWindow? _messagesWindow;
        private Views.SplashWindow? _splashWindow;
        private bool _isPropertiesCollapsed;
        private bool _isLibraryCollapsed;
        private bool _isSimulationCollapsed = true;
        private bool _propertiesAutoCollapsed;
        private bool _libraryAutoCollapsed;
        private bool _simulationAutoExpanded;
        private double _propertiesWeight = 2;
        private double _libraryWeight = 3;
        private double _simulationHeight = 280;
        private string _theme = "Dark";

        public MainWindow()
        {
            InitializeComponent();

            ApplyUiLayout(UiLayoutSettingsService.Load());

            LeftColumnSplitter.PointerReleased += (_, _) => SaveUiLayout();
            RightColumnSplitter.PointerReleased += (_, _) => SaveUiLayout();
            RightSplitter.PointerReleased += (_, _) =>
            {
                CaptureRightRowWeights();
                SaveUiLayout();
            };
            SimulationSplitter.PointerReleased += (_, _) =>
            {
                CaptureRightRowWeights();
                SaveUiLayout();
            };

            CanvasViewControl.PreviewModeChanged += OnPreviewModeChanged;

            var notificationService = new Services.NotificationService();
            var dialogService = new Services.DialogService(this);

            DataContext = new ViewModels.MainViewModel(dialogService, notificationService);

            if (DataContext is ViewModels.MainViewModel mainViewModel)
            {
                mainViewModel.Project.ProjectSaved += OnProjectSaved;
            }

            // Отпускание пробела вне окна не приходит: сбрасываем
            // режим панорамирования при потере фокуса.
            Deactivated += (_, _) => CanvasViewControl.SetSpacePanPressed(false);
        }

        /// <summary>
        /// Вызывается сразу после открытия окна.
        /// Пытается загрузить последний проект из _work/, либо создаёт новый.
        /// Если приложение запущено двойным кликом по файлу, открывает его.
        /// </summary>
        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            var vm = (ViewModels.MainViewModel)DataContext!;

            vm.Project.TryLoadLastProject();

            string? startupPath = App.StartupProjectPath;
            App.StartupProjectPath = null;

            if (!string.IsNullOrWhiteSpace(startupPath))
                _ = OpenProjectFromExternalAsync(startupPath);
        }

        /// <summary>
        /// Активирует окно и открывает проект, переданный извне
        /// (аргументы запуска или второй экземпляр приложения).
        /// </summary>
        public async System.Threading.Tasks.Task OpenProjectFromExternalAsync(
            string? filePath)
        {
            RestoreAndActivate();

            if (DataContext is not ViewModels.MainViewModel vm ||
                string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            if (!File.Exists(filePath))
            {
                vm.ShowWarning($"Файл проекта не найден: {filePath}");
                return;
            }

            await vm.Project.OpenExternalProjectAsync(filePath);
        }

        /// <summary>
        /// Возвращает окно из свёрнутого состояния и выводит на передний план.
        /// </summary>
        public void RestoreAndActivate()
        {
            if (!IsVisible)
                Show();

            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;

            Activate();
        }

        /// <summary>
        /// Обработка глобальных горячих клавиш окна.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            var vm = DataContext as ViewModels.MainViewModel;
            if (vm == null) return;

            if (e.Key == Key.Space &&
                e.KeyModifiers == KeyModifiers.None &&
                !IsTextEditing(e.Source))
            {
                CanvasViewControl.SetSpacePanPressed(true);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control)
            {
                _ = vm.Project.SaveProjectAsync();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape && CanvasViewControl.IsPreviewMode)
            {
                CanvasViewControl.ExitPreviewMode();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape && vm.EditorVM.SelectedElement != null)
            {
                vm.EditorVM.SelectedElement = null;
                e.Handled = true;
                return;
            }

            if (e.Key == Key.C && e.KeyModifiers == KeyModifiers.Control && !IsTextEditing(e.Source))
            {
                vm.EditorVM.CopySelectedElement();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.V && e.KeyModifiers == KeyModifiers.Control && !IsTextEditing(e.Source))
            {
                vm.EditorVM.PasteElement();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.D && e.KeyModifiers == KeyModifiers.Control && !IsTextEditing(e.Source))
            {
                vm.EditorVM.DuplicateSelectedElement();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Delete && vm.EditorVM.SelectedElement != null)
            {
                _ = vm.EditorVM.RemoveElementAsync();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Z && e.KeyModifiers == KeyModifiers.Control)
            {
                vm.Project.History.Undo();
                e.Handled = true;
                return;
            }

            if ((e.Key == Key.Z && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift)) ||
                (e.Key == Key.Y && e.KeyModifiers == KeyModifiers.Control))
            {
                vm.Project.History.Redo();
                e.Handled = true;
                return;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);

            if (e.Key == Key.Space && !IsTextEditing(e.Source))
            {
                CanvasViewControl.SetSpacePanPressed(false);
                e.Handled = true;
            }
        }

        protected override async void OnClosing(WindowClosingEventArgs e)
        {
            base.OnClosing(e);

            if (_isClosingConfirmed) return;

            var vm = DataContext as ViewModels.MainViewModel;

            if (vm != null && vm.Project.IsDirty)
            {
                e.Cancel = true;

                bool canClose = await vm.Project.SaveBeforeCloseAsync();

                if (canClose)
                {
                    _isClosingConfirmed = true;
                    this.Close();
                }
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            SaveUiLayout();

            if (DataContext is ViewModels.MainViewModel vm)
                vm.Simulation.Dispose();

            _messagesWindow?.Close();
            _messagesWindow = null;
            _splashWindow?.Close();
            _splashWindow = null;
            _logicWindow?.Close();
            _logicWindow = null;
            base.OnClosed(e);
        }

        private bool IsTextEditing(object? source)
        {
            return source is TextBox ||
                   (source is Control control &&
                    control.FindAncestorOfType<TextBox>() != null);
        }

        private void OnTogglePropertiesClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            _propertiesAutoCollapsed = false;
            SetPropertiesCollapsed(!_isPropertiesCollapsed);
        }

        private void SetPropertiesCollapsed(bool collapsed)
        {
            _isPropertiesCollapsed = collapsed;

            PropertiesPanelControl.IsVisible = !collapsed;
            PropertiesToggleButton.Content = collapsed
                ? "▸ Свойства"
                : "▾ Свойства";

            UpdateRightRows();
        }

        private void OnToggleLibraryClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            _libraryAutoCollapsed = false;
            SetLibraryCollapsed(!_isLibraryCollapsed);
        }

        private void SetLibraryCollapsed(bool collapsed)
        {
            _isLibraryCollapsed = collapsed;

            LibraryContentHost.IsVisible = !collapsed;
            LibraryToggleButton.Content = collapsed
                ? "▸ Библиотека"
                : "▾ Библиотека";

            UpdateRightRows();
        }

        /// <summary>
        /// Сворачивает или разворачивает панель симуляции.
        /// </summary>
        private void OnToggleSimulationClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            _simulationAutoExpanded = false;
            SetSimulationExpanded(_isSimulationCollapsed);
        }

        /// <summary>
        /// Сбрасывает все сигналы симуляции.
        /// </summary>
        private void OnResetSimulationClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                vm.Simulation.Reset();
        }

        /// <summary>
        /// Автоматически раскрывает симуляцию при входе в предпросмотр
        /// и сворачивает её при выходе, если раскрыли не вручную.
        /// </summary>
        private void OnPreviewModeChanged(object? sender, bool isPreview)
        {
            if (isPreview)
            {
                if (!_isPropertiesCollapsed)
                {
                    _propertiesAutoCollapsed = true;
                    SetPropertiesCollapsed(true);
                }

                if (!_isLibraryCollapsed)
                {
                    _libraryAutoCollapsed = true;
                    SetLibraryCollapsed(true);
                }

                if (_isSimulationCollapsed)
                {
                    _simulationAutoExpanded = true;
                    SetSimulationExpanded(true);
                }

                return;
            }

            if (_propertiesAutoCollapsed)
            {
                _propertiesAutoCollapsed = false;
                SetPropertiesCollapsed(false);
            }

            if (_libraryAutoCollapsed)
            {
                _libraryAutoCollapsed = false;
                SetLibraryCollapsed(false);
            }

            if (!_simulationAutoExpanded)
                return;

            _simulationAutoExpanded = false;

            if (!_isSimulationCollapsed)
                SetSimulationExpanded(false);
        }

        private void SetSimulationExpanded(bool expanded)
        {
            _isSimulationCollapsed = !expanded;
            SimulationContentHost.IsVisible = expanded;
            SimulationToggleButton.Content = expanded
                ? "▾ Симуляция"
                : "▸ Симуляция";

            if (DataContext is ViewModels.MainViewModel vm)
                vm.Simulation.SetActive(expanded);

            UpdateRightRows();
        }

        /// <summary>
        /// Открывает окно предпросмотра и выбора заставки панели.
        /// </summary>
        private void OnSplashClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.MainViewModel vm)
                return;

            if (_splashWindow is { IsVisible: true })
            {
                _splashWindow.Activate();
                return;
            }

            _splashWindow = new Views.SplashWindow
            {
                DataContext = vm
            };

            _splashWindow.Closed += (_, _) => _splashWindow = null;
            _splashWindow.Show(this);
        }

        /// <summary>
        /// Открывает журнал сообщений.
        /// </summary>
        private void OnMessagesClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.MainViewModel vm)
                return;

            if (_messagesWindow is { IsVisible: true })
            {
                _messagesWindow.Activate();
                return;
            }

            _messagesWindow = new Views.MessagesWindow
            {
                DataContext = vm
            };

            _messagesWindow.Closed += (_, _) => _messagesWindow = null;
            _messagesWindow.Show(this);
        }

        /// <summary>
        /// Переключает светлую и тёмную тему.
        /// </summary>
        private void OnToggleThemeClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            bool light = Application.Current?.RequestedThemeVariant ==
                         ThemeVariant.Light;

            ThemeVariant next = light
                ? ThemeVariant.Dark
                : ThemeVariant.Light;

            if (Application.Current is { } application)
                application.RequestedThemeVariant = next;

            _theme = next == ThemeVariant.Light ? "Light" : "Dark";
            SaveUiLayout();
        }

        private void OnLayoutSplitterDragCompleted(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            CaptureRightRowWeights();
            SaveUiLayout();
        }

        /// <summary>
        /// Обновляет миниатюру проекта после сохранения.
        /// </summary>
        private void OnProjectSaved(object? sender, string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return;

            string previewPath = ProjectPreviewService.GetPreviewPath(filePath);
            CanvasViewControl.TrySavePreview(previewPath);
        }

        private void UpdateRightRows()
        {
            RightPanel.RowDefinitions[0].Height = _isPropertiesCollapsed
                ? GridLength.Auto
                : new GridLength(_propertiesWeight, GridUnitType.Star);

            RightPanel.RowDefinitions[2].Height = _isLibraryCollapsed
                ? GridLength.Auto
                : new GridLength(_libraryWeight, GridUnitType.Star);

            bool simulationFills =
                !_isSimulationCollapsed &&
                _isPropertiesCollapsed &&
                _isLibraryCollapsed;

            RightPanel.RowDefinitions[4].Height = _isSimulationCollapsed
                ? GridLength.Auto
                : simulationFills
                    ? new GridLength(1, GridUnitType.Star)
                    : new GridLength(Math.Clamp(_simulationHeight, 160, 800));

            UpdateRightSplitterVisibility();
        }

        private void UpdateRightSplitterVisibility()
        {
            bool bothExpanded =
                !_isPropertiesCollapsed && !_isLibraryCollapsed;

            RightSplitter.IsVisible = bothExpanded;
            RightPanel.RowDefinitions[1].Height = bothExpanded
                ? new GridLength(4)
                : new GridLength(0);

            bool simulationSplitter =
                !_isSimulationCollapsed &&
                (!_isPropertiesCollapsed || !_isLibraryCollapsed);

            SimulationSplitter.IsVisible = simulationSplitter;
            RightPanel.RowDefinitions[3].Height = simulationSplitter
                ? new GridLength(4)
                : new GridLength(0);
        }

        private void CaptureRightRowWeights()
        {
            if (!_isSimulationCollapsed &&
                !_isPropertiesCollapsed &&
                !_isLibraryCollapsed &&
                SimulationSection.Bounds.Height > 80)
            {
                _simulationHeight = SimulationSection.Bounds.Height;
            }

            if (_isPropertiesCollapsed || _isLibraryCollapsed)
                return;

            double properties = PropertiesSection.Bounds.Height;
            double library = LibrarySection.Bounds.Height;

            if (properties > 10 && library > 10)
            {
                _propertiesWeight = properties;
                _libraryWeight = library;
            }
        }

        private void ApplyUiLayout(UiLayoutSettings settings)
        {
            _propertiesWeight = Math.Clamp(settings.PropertiesWeight, 0.1, 10000);
            _libraryWeight = Math.Clamp(settings.LibraryWeight, 0.1, 10000);
            _simulationHeight = Math.Clamp(settings.SimulationHeight, 160, 800);
            _theme = string.Equals(
                settings.Theme,
                "Light",
                StringComparison.OrdinalIgnoreCase)
                ? "Light"
                : "Dark";

            MainLayoutGrid.ColumnDefinitions[0].Width = new GridLength(
                Math.Clamp(settings.LeftPanelWidth, 180, 520));

            MainLayoutGrid.ColumnDefinitions[4].Width = new GridLength(
                Math.Clamp(settings.RightPanelWidth, 230, 620));

            UpdateRightRows();
        }

        private void SaveUiLayout()
        {
            try
            {
                CaptureRightRowWeights();

                double leftWidth = LeftPanel.Bounds.Width > 10
                    ? LeftPanel.Bounds.Width
                    : MainLayoutGrid.ColumnDefinitions[0].Width.Value;

                double rightWidth = RightPanel.Bounds.Width > 10
                    ? RightPanel.Bounds.Width
                    : MainLayoutGrid.ColumnDefinitions[4].Width.Value;

                // Заставку по умолчанию меняет окно заставки,
                // поэтому сохраняем её текущее значение.
                var currentSettings = UiLayoutSettingsService.Load();

                UiLayoutSettingsService.Save(new UiLayoutSettings
                {
                    LeftPanelWidth = Math.Clamp(leftWidth, 180, 520),
                    RightPanelWidth = Math.Clamp(rightWidth, 230, 620),
                    PropertiesWeight = _propertiesWeight,
                    LibraryWeight = _libraryWeight,
                    SimulationHeight = _simulationHeight,
                    Theme = _theme,
                    SplashImagePath = currentSettings.SplashImagePath
                });
            }
            catch
            {
                // Настройки интерфейса не должны мешать закрытию.
            }
        }

        private async void OnCreateProjectClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.CreateNewProjectAsync();
        }

        private async void OnOpenProjectClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.OpenProjectAsync();
        }

        private async void OnCreateFromTemplateClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                await vm.Project.CreateFromTemplateAsync();
        }

        private async void OnSaveTemplateClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                await vm.Project.SaveAsTemplateAsync();
        }

        private async void OnDeleteTemplateClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                await vm.Project.DeleteTemplateAsync();
        }

        /// <summary>
        /// Показывает список недавних проектов.
        /// </summary>
        private void OnRecentProjectsClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.MainViewModel vm ||
                sender is not Button button)
            {
                return;
            }

            var flyout = new MenuFlyout();
            var paths = vm.Project.GetRecentProjects();

            if (paths.Count == 0)
            {
                flyout.Items.Add(new MenuItem
                {
                    Header = "Нет недавних проектов",
                    IsEnabled = false
                });
            }
            else
            {
                foreach (string path in paths)
                {
                    string fileName = Path.GetFileName(path);
                    var item = new MenuItem
                    {
                        Header = File.Exists(path)
                            ? fileName
                            : $"{fileName} (не найден)"
                    };

                    ToolTip.SetTip(item, path);

                    string previewPath = ProjectPreviewService.GetPreviewPath(path);
                    if (File.Exists(previewPath))
                    {
                        try
                        {
                            item.Icon = new Image
                            {
                                Source = new Avalonia.Media.Imaging.Bitmap(
                                    previewPath),
                                Width = 64,
                                Height = 38,
                                Stretch = Avalonia.Media.Stretch.UniformToFill
                            };
                        }
                        catch
                        {
                            // Битые миниатюры просто не показываем.
                        }
                    }

                    item.Click += async (_, _) =>
                        await vm.Project.OpenRecentProjectAsync(path);

                    flyout.Items.Add(item);
                }

                flyout.Items.Add(new Separator());

                var clear = new MenuItem
                {
                    Header = "Очистить список"
                };

                clear.Click += (_, _) => vm.Project.ClearRecentProjects();
                flyout.Items.Add(clear);
            }

            flyout.ShowAt(button);
        }

        private async void OnImportProjectClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.ImportProjectAsync();
        }

        /// <summary>
        /// Связывает .tdgds с текущим exe: двойной клик по проекту
        /// открывает именно это приложение.
        /// </summary>
        private void OnAssociateProjectFileClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.MainViewModel vm)
                return;

            if (!OperatingSystem.IsWindows())
            {
                vm.ShowWarning("Ассоциация файлов поддерживается только в Windows.");
                return;
            }

            string? exePath = Environment.ProcessPath;

            if (string.IsNullOrWhiteSpace(exePath))
            {
                vm.ShowError("Не удалось определить путь к приложению.");
                return;
            }

            if (Services.ProjectFileAssociation.IsRegistered(exePath))
            {
                vm.ShowInfo("Файлы .tdgds уже открываются этим приложением.");
                return;
            }

            if (Services.ProjectFileAssociation.TryRegister(exePath, out string error))
                vm.ShowSuccess("Файлы .tdgds будут открываться этим приложением.");
            else
                vm.ShowError($"Не удалось связать файлы .tdgds: {error}");
        }

        private async void OnSaveProjectClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.SaveProjectAsync();
        }

        private async void OnSaveProjectAsClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.SaveProjectAsAsync();
        }

        private async void OnExportClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.ExportVM.ExportAsync();
        }

        /// <summary>
        /// Проверяет ссылки на ресурсы и показывает отчёт.
        /// </summary>
        private async void OnCheckAssetsClick(
            object? sender,
            Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                await vm.Project.CheckAssetsAsync();
        }

        private void OnOpenLogicClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.MainViewModel vm)
                return;

            if (_logicWindow is not null)
            {
                if (!_logicWindow.IsVisible)
                    _logicWindow.Show();

                _logicWindow.Activate();
                return;
            }

            _logicWindow = new Views.LogicEditorWindow(vm);
            _logicWindow.Closed += (_, _) => _logicWindow = null;
            _logicWindow.Show(this);
        }

        private void OnUndoClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                vm.Project.History.Undo();
        }

        private void OnRedoClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                vm.Project.History.Redo();
        }

        private void OnAddElementClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm &&
                sender is Button { DataContext: Models.ElementTypeDescriptor descriptor })
            {
                vm.EditorVM.AddElementOfType(descriptor.Type);
            }
        }

        /// <summary>
        /// Выравнивание и распределение выделенной группы элементов.
        /// </summary>
        private void OnArrangeClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.MainViewModel vm ||
                sender is not MenuItem { Tag: string tag })
            {
                return;
            }

            switch (tag)
            {
                case "left":
                    vm.EditorVM.AlignSelection(Services.ElementAlignment.Left);
                    break;
                case "center-h":
                    vm.EditorVM.AlignSelection(Services.ElementAlignment.CenterHorizontal);
                    break;
                case "right":
                    vm.EditorVM.AlignSelection(Services.ElementAlignment.Right);
                    break;
                case "top":
                    vm.EditorVM.AlignSelection(Services.ElementAlignment.Top);
                    break;
                case "center-v":
                    vm.EditorVM.AlignSelection(Services.ElementAlignment.CenterVertical);
                    break;
                case "bottom":
                    vm.EditorVM.AlignSelection(Services.ElementAlignment.Bottom);
                    break;
                case "distribute-h":
                    vm.EditorVM.DistributeSelection(horizontal: true);
                    break;
                case "distribute-v":
                    vm.EditorVM.DistributeSelection(horizontal: false);
                    break;
            }
        }

        /// <summary>
        /// Группировка и разгруппировка выделенных элементов.
        /// </summary>
        private void OnGroupClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.MainViewModel vm ||
                sender is not MenuItem { Tag: string tag })
            {
                return;
            }

            if (tag == "group")
                vm.EditorVM.GroupSelection();
            else
                vm.EditorVM.UngroupSelection();
        }
    }
}
