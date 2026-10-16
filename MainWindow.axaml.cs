using Avalonia;
using Avalonia.Data;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Interactivity;
using tdg_dash_studio.Models;
using System;
using System.Text.Json;
using System.Text.Json.Serialization; // Добавь эту строку
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace tdg_dash_studio;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private ObservableCollection<Element> _elements = new();
    private Element? _selectedElement;
    public Element? SelectedElement
    {
        get => _selectedElement;
        set
        {
            if (_selectedElement != value)
            {
                _selectedElement = value;
                OnPropertyChanged(); // Уведомляем UI, что выбранный элемент сменился
            }
        }
    }
    private Image? _selectedUiElement;
    
    private readonly int[] _pages = Enumerable.Range(1, 10).ToArray();
    private int _currentPage = 1;

    // Для перетаскивания
    private bool _isDragging = false;
    private Point _startMousePos;
    private double _startElementX, _startElementY;

    public MainWindow()
    {
        InitializeComponent();
        InitializePages();
    }

    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private void InitializePages()
    {
        // Привязываем вкладки к ListBox
        var pagesListBox = this.FindControl<ListBox>("PagesListBox");
        if (pagesListBox != null)
        {
            pagesListBox.ItemsSource = _pages;
            pagesListBox.SelectedIndex = 0;
            pagesListBox.SelectionChanged += PagesListBox_SelectionChanged;
        }
    }

    private void PagesListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is int page)
        {
            _currentPage = page;
            RefreshCanvas(); // Перерисовываем холст с элементами текущей страницы
        }
    }

    private void RefreshCanvas()
    {
        EditorCanvas.Children.Clear();
        
        // Показываем только элементы текущей страницы
        var pageElements = _elements.Where(e => e.Page == _currentPage);
        
        foreach (var element in pageElements)
        {
            if (element.Type == "IMAGE" && !string.IsNullOrEmpty(element.ImagePath))
            {
                var img = new Image
                {
                    Source = new Bitmap(element.ImagePath),
                    Width = 100,
                    Height = 100,
                    RenderTransformOrigin = new Avalonia.RelativePoint(0.5, 0.5, Avalonia.RelativeUnit.Relative),
                    Tag = element
                };
                
                // 🔥 МАГИЯ BINDING: Привязываем UI напрямую к модели!
                img.Bind(Canvas.LeftProperty, new Binding("X") { Source = element });
                img.Bind(Canvas.TopProperty, new Binding("Y") { Source = element });
                
                // Настраиваем трансформации (поворот и масштаб)
                var rotateTransform = new RotateTransform();
                rotateTransform.Bind(RotateTransform.AngleProperty, new Binding("Rotation") { Source = element });
                
                var scaleTransform = new ScaleTransform();
                scaleTransform.Bind(ScaleTransform.ScaleXProperty, new Binding("Scale") { Source = element });
                scaleTransform.Bind(ScaleTransform.ScaleYProperty, new Binding("Scale") { Source = element });

                var transformGroup = new TransformGroup();
                transformGroup.Children.Add(scaleTransform);
                transformGroup.Children.Add(rotateTransform);
                
                img.RenderTransform = transformGroup;
                
                EditorCanvas.Children.Add(img);
            }
        }
    }

    // Кнопка: Добавить картинку
    private void AddImage_Click(object? sender, RoutedEventArgs e)
    {
        // Для теста берем любую картинку из папки с проектом
        string testImagePath = AssetPath("nils.png");
        if (!File.Exists(testImagePath))
        {
            ShowMessageBox($"Ассет не найден:\n{testImagePath}\n\nПоложи картинку в Assets/ и пересобери проект.");
            return;
        }

        var element = new Element
        {
            Page = _currentPage,
            AssetIndex = 0,
            X = 100, Y = 100,
            ImagePath = testImagePath
        };
        _elements.Add(element);

        var img = new Image
        {
            Source = new Bitmap(testImagePath),
            Width = 100, Height = 100, // Задай реальные размеры картинки тут
            RenderTransformOrigin = new Avalonia.RelativePoint(0.5, 0.5, Avalonia.RelativeUnit.Relative)
        };
        
        // Привязываем UI элемент к модели
        img.Tag = element; 
        
        RefreshCanvas(); // Перерисовываем, чтобы создать UI-элемент с биндингами
        
        // Находим только что созданный UI-элемент и выбираем его
        var uiImg = EditorCanvas.Children.OfType<Image>().LastOrDefault(i => i.Tag == element);
        if (uiImg != null) SelectElement(element, uiImg);
    }

    // Логика выделения и перетаскивания
    private void Canvas_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var pos = e.GetPosition(EditorCanvas);
        
        // Ищем, по какому элементу кликнули (перебираем с верха вниз)
        foreach (var child in EditorCanvas.Children.Reverse())
        {
            if (child is Image img && child.Tag is Element element)
            {
                var bounds = new Rect(Canvas.GetLeft(img), Canvas.GetTop(img), img.Width, img.Height);
                if (bounds.Contains(pos))
                {
                    SelectElement(element, img);
                    _isDragging = true;
                    _startMousePos = pos;
                    _startElementX = element.X;
                    _startElementY = element.Y;
                    e.Pointer.Capture(EditorCanvas); // Захватываем мышь
                    return;
                }
            }
        }
    }

    private void Canvas_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDragging || _selectedElement == null || _selectedUiElement == null) return;

        var pos = e.GetPosition(EditorCanvas);
        double dx = pos.X - _startMousePos.X;
        double dy = pos.Y - _startMousePos.Y;

        SelectedElement.X = _startElementX + (pos.X - _startMousePos.X);
        SelectedElement.Y = _startElementY + (pos.Y - _startMousePos.Y);
    }

    private void Canvas_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDragging = false;
        e.Pointer.Capture(null);
    }

    private void SelectElement(Element element, Image uiElement)
    {
        _selectedElement = element;
        _selectedUiElement = uiElement;
    }

    // Сохранение в наш JSON
    private void SaveProject_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            // Используем абсолютный путь - папка с .exe файлом
            string savePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "project.json");
            
            var pagesWithContent = _elements
                .GroupBy(el => el.Page)
                .OrderBy(g => g.Key)
                .Select(g => g.Key)
                .ToList();

            var project = new 
            {
                metadata = new 
                {
                    format = "TDG_CONFIGURATOR_PROJECT",
                    version = "1.0",
                    app = "TDG Configurator",
                    created = DateTime.Now.ToString("o"),
                    modified = DateTime.Now.ToString("o"),
                    totalPages = 10
                },
                canvas = new { width = 1024, height = 600 },
                pages = pagesWithContent,
                assets = new { images = new List<string>() },
                elements = _elements
            };
            
            string json = JsonSerializer.Serialize(project, new JsonSerializerOptions { 
                WriteIndented = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });
            
            File.WriteAllText(savePath, json);
            
            // Показываем сообщение об успехе
            ShowMessageBox($"Проект успешно сохранен в:\n{savePath}\n\nКоличество слоев: {_elements.Count}");
        }
        catch (Exception ex)
        {
            ShowMessageBox($"Ошибка при сохранении:\n{ex.Message}\n\nStack trace:\n{ex.StackTrace}");
        }
    }

    // Вспомогательный метод для показа сообщений (простая реализация через консоль)
    private void ShowMessageBox(string message)
    {
        Console.WriteLine("=== СООБЩЕНИЕ ===");
        Console.WriteLine(message);
        Console.WriteLine("=================");
        
        // Если хочешь видеть в UI, можно использовать диалог Avalonia:
        // var msgBox = new Window { Title = "Сообщение", Width = 400, Height = 200 };
        // msgBox.Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
        // msgBox.ShowDialog(this);
    }

    private static string AssetPath(string fileName)
    {
        // 1) Рядом с exe (запуск билда)
        var byExe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
        if (File.Exists(byExe)) return byExe;

        // 2) Рядом с проектом (запуск через dotnet run / F5)
        var byCwd = Path.Combine(Directory.GetCurrentDirectory(), fileName);
        if (File.Exists(byCwd)) return byCwd;

        // 3) В подпапке Assets (наш новый вариант)
        var byAssets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", fileName);
        if (File.Exists(byAssets)) return byAssets;

        return byExe; // чтобы в ошибке был внятный путь
    }
}