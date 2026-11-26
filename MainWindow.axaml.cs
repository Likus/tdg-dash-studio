using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace tdg_dash_studio
{
    public partial class MainWindow : Window
    {

        private bool _isClosingConfirmed = false;
        private Views.LogicEditorWindow? _logicWindow;
        private bool _isPropertiesCollapsed;

        public MainWindow()
        {
            InitializeComponent();

            var notificationService = new Services.NotificationService();
            var dialogService = new Services.DialogService(this);

            DataContext = new ViewModels.MainViewModel(dialogService, notificationService);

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
            _isPropertiesCollapsed = !_isPropertiesCollapsed;

            PropertiesPanelControl.IsVisible = !_isPropertiesCollapsed;
            RightPanel.RowDefinitions[0].Height = _isPropertiesCollapsed
                ? GridLength.Auto
                : new GridLength(1, GridUnitType.Star);

            PropertiesToggleButton.Content = _isPropertiesCollapsed
                ? "▸ Свойства"
                : "▾ Свойства";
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