// ============================================================================
// MainViewModel.cs
// ============================================================================
// Центральный координатор главного окна приложения.
// Создаёт и связывает специализированные ViewModel.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Координатор состояния главного окна. Делегирует логику специализированным ViewModel.
    /// </summary>
    public class MainViewModel : ObservableObject
    {
        public EditorState Editor { get; }
        public AssetLibrary Assets { get; }
        public LogicState Logic { get; }
        public ElementTypeRegistry TypeRegistry { get; }
        public ObservableCollection<Notification> Notifications => _notificationService.Notifications;
        public ObservableCollection<Notification> NotificationHistory => _notificationService.History;
        public IEnumerable<int> PageNumbers => Enumerable.Range(1, 10);
        public IReadOnlyList<ElementTypeDescriptor> ToolbarItems { get; }

        public ProjectViewModel Project { get; }
        public EditorViewModel EditorVM { get; }
        public AssetLibraryViewModel AssetsVM { get; }
        public ExportViewModel ExportVM { get; }
        public PropertiesViewModel PropertiesVM { get; }
        public SimulationViewModel Simulation { get; }

        private readonly NotificationService _notificationService;

        /// <summary>
        /// Показывает предупреждение в общем списке уведомлений.
        /// </summary>
        public void ShowWarning(string message) =>
            _notificationService.ShowWarning(message);

        /// <summary>
        /// Показывает информационное сообщение.
        /// </summary>
        public void ShowInfo(string message) =>
            _notificationService.ShowInfo(message);

        /// <summary>
        /// Показывает сообщение об успешной операции.
        /// </summary>
        public void ShowSuccess(string message) =>
            _notificationService.ShowSuccess(message);

        /// <summary>
        /// Показывает сообщение об ошибке.
        /// </summary>
        public void ShowError(string message) =>
            _notificationService.ShowError(message);

        /// <summary>
        /// Очищает журнал сообщений.
        /// </summary>
        public void ClearNotificationHistory() =>
            _notificationService.ClearHistory();

        public MainViewModel(DialogService dialogService, NotificationService notificationService)
        {
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));

            Editor = new EditorState();
            Assets = new AssetLibrary();
            Logic = new LogicState();
            TypeRegistry = new ElementTypeRegistry();
            ToolbarItems = TypeRegistry.GetAllDescriptors().ToList();

            Project = new ProjectViewModel(Editor, Assets, Logic, dialogService, notificationService);
            EditorVM = new EditorViewModel(Editor, Assets, dialogService, notificationService, Project.MarkAsDirty, Project.History, TypeRegistry);
            AssetsVM = new AssetLibraryViewModel(Assets, Editor, dialogService, notificationService, Project.MarkAsDirty);
            ExportVM = new ExportViewModel(Editor, Assets, Logic, Project, dialogService, notificationService);
            PropertiesVM = new PropertiesViewModel(EditorVM, AssetsVM, Project, Assets);
            Simulation = new SimulationViewModel(Editor, Assets);

            // При загрузке проекта все группы в списке свёрнуты.
            Project.ProjectLoaded += (_, _) => EditorVM.CollapseAllGroups();

            Editor.ElementsCollectionChanged += (s, e) =>
            {
                Logic.Reconcile(Editor.Elements);
            };
        }

    }
}