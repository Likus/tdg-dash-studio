using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;

namespace tdg_dash_studio
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Подключаем ViewModel к окну
            DataContext = new ViewModels.MainViewModel();
            
            Opened += MainWindow_Opened;
            KeyDown += MainWindow_KeyDown;
        }

        private void MainWindow_Opened(object? sender, System.EventArgs e)
{
    var vm = (ViewModels.MainViewModel)DataContext!;
    var storage = new Services.ProjectStorage();

    storage.ClearWorkDirectory();

    var document = new Models.ProjectDocument
    {
        Metadata = new Models.ProjectMetadata
        {
            Format = "TDG_DASH_STUDIO_PROJECT",
            Version = "1.0",
            App = AppInfo.FullName,
            CreatedAt = System.DateTimeOffset.UtcNow.ToString("O"),
            ModifiedAt = System.DateTimeOffset.UtcNow.ToString("O"),
            TotalPages = 10
        },
        Canvas = new Models.CanvasSettings { Width = 1920, Height = 1080 },
        Pages = new System.Collections.Generic.List<int> { 1 },
        Assets = new Models.ProjectAssets(),
        Elements = new System.Collections.Generic.List<Models.Element>
        {
            new Models.Element { Name = "Test Element", X = 100, Y = 100, Width = 150, Height = 100 }
        }
    };

    // Сохраняем. CalculateChecksum вызывать НЕ нужно — SaveToFile делает сам.
    storage.SaveProjectJson(document);
    var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tdgds_test.tdgds");
    storage.SaveToFile(path);

    Console.WriteLine($"[STORAGE] Файл: {path}");
    Console.WriteLine($"[STORAGE] Существует: {System.IO.File.Exists(path)}");

    // Уничтожаем рабочую область и восстанавливаем из архива.
    storage.ClearWorkDirectory();
    storage.LoadFromFile(path);   // внутри проверяет целостность
    var loaded = storage.LoadProjectJson();

    Console.WriteLine($"[STORAGE] Загружено элементов: {loaded?.Elements?.Count ?? 0}");
    Console.WriteLine($"[STORAGE] Имя элемента: {loaded?.Elements?[0].Name}");

    // Проверяем, что детектор повреждений реально работает.
    storage.CalculateChecksum();
    Console.WriteLine($"[STORAGE] Целостность: {storage.VerifyChecksum()}"); // True

    document.Elements![0].Name = "Corrupted";
    storage.SaveProjectJson(document);
    Console.WriteLine($"[STORAGE] Целостность после изменения JSON: {storage.VerifyChecksum()}"); // False
}

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}