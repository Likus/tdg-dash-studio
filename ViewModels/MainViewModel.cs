// ============================================================================
// MainViewModel.cs
// ============================================================================
// Центральный координатор главного окна приложения.
// Создаёт и связывает специализированные ViewModel.
// 
// Автор: Likus
// 18.11.2026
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
        public IEnumerable<int> PageNumbers => Enumerable.Range(1, 10);
        public IReadOnlyList<ElementTypeDescriptor> ToolbarItems { get; }

        public ProjectViewModel Project { get; }
        public EditorViewModel EditorVM { get; }
        public AssetLibraryViewModel AssetsVM { get; }
        public ExportViewModel ExportVM { get; }
        public PropertiesViewModel PropertiesVM { get; }

        private readonly NotificationService _notificationService;

        /// <summary>
        /// Показывает предупреждение в общем списке уведомлений.
        /// </summary>
        public void ShowWarning(string message) =>
            _notificationService.ShowWarning(message);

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
            ExportVM = new ExportViewModel(Editor, Assets, Logic, dialogService, notificationService);
            PropertiesVM = new PropertiesViewModel(EditorVM, AssetsVM, Project, Assets);

            Editor.ElementsCollectionChanged += (s, e) =>
            {
                Logic.Reconcile(Editor.Elements);
            };
        }

    }
}