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
            Format = AppInfo.Name.Replace(" ", "_").ToUpper(),
            Version = AppInfo.FormatVersion,
            App = AppInfo.FullName,
            CreatedAt = DateTimeOffset.UtcNow.ToString("O"),
            ModifiedAt = DateTimeOffset.UtcNow.ToString("O"),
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

    storage.SaveProjectJson(document);
    var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tdgds_test.tdgds");

    // Тест 1: Первое сохранение (бэкапа быть не должно)
    storage.SaveToFile(path);
    Console.WriteLine($"[STORAGE] Первое сохранение: {System.IO.File.Exists(path)}");
    Console.WriteLine($"[STORAGE] Бэкап после первого сохранения: {System.IO.File.Exists(path + ".bak")}"); // False

    // Тест 2: Второе сохранение (должен появиться бэкап)
    document.Elements![0].Name = "Modified Element";
    storage.SaveProjectJson(document);
    storage.SaveToFile(path);
    Console.WriteLine($"[STORAGE] Второе сохранение: {System.IO.File.Exists(path)}");
    Console.WriteLine($"[STORAGE] Бэкап после второго сохранения: {System.IO.File.Exists(path + ".bak")}"); // True

    // Тест 3: Загрузка из основного файла
    storage.ClearWorkDirectory();
    storage.LoadFromFile(path);
    var loaded = storage.LoadProjectJson();
    Console.WriteLine($"[STORAGE] Загружено из основного: {loaded?.Elements?[0].Name}"); // Modified Element

    // Тест 4: Загрузка из бэкапа (если основной повреждён)
    System.IO.File.Delete(path);
    System.IO.File.Move(path + ".bak", path);
    storage.ClearWorkDirectory();
    storage.LoadFromFile(path);
    loaded = storage.LoadProjectJson();
    Console.WriteLine($"[STORAGE] Загружено из бэкапа: {loaded?.Elements?[0].Name}"); // Test Element
}

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}