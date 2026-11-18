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
        }

        /// <summary>
        /// Вызывается сразу после открытия окна.
        /// Пытается загрузить последний проект из _work/, либо создаёт новый.
        /// </summary>
        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            var vm = (ViewModels.MainViewModel)DataContext!;
            
            vm.Project.TryLoadLastProject();
        }

        /// <summary>
        /// Обработка глобальных горячих клавиш окна.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            var vm = DataContext as ViewModels.MainViewModel;
            if (vm == null) return;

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
    }
}