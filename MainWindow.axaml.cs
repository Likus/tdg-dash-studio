using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Interactivity;
using tdg_dash_studio.Models;
using System;
using System.Text.Json;
using System.Text.Json.Serialization; // Добавь эту строку
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace tdg_dash_studio;

public partial class MainWindow : Window
{
    private List<Element> _elements = new();
    private Element? _selectedLayer;
    private Image? _selectedUiElement;
    
    // Для перетаскивания
    private bool _isDragging = false;
    private Point _startMousePos;
    private double _startElementX, _startElementY;

    public MainWindow()
    {
        InitializeComponent();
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
        
        Canvas.SetLeft(img, element.X);
        Canvas.SetTop(img, element.Y);
        
        EditorCanvas.Children.Add(img);
        SelectElement(element, img);
    }

    // Логика выделения и перетаскивания
    private void Canvas_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var pos = e.GetPosition(EditorCanvas);
        
        // Ищем, по какому элементу кликнули (перебираем с верха вниз)
        foreach (var child in EditorCanvas.Children.Reverse())
        {
            if (child is Image img && child.Tag is Element layer)
            {
                var bounds = new Rect(Canvas.GetLeft(img), Canvas.GetTop(img), img.Width, img.Height);
                if (bounds.Contains(pos))
                {
                    SelectElement(layer, img);
                    _isDragging = true;
                    _startMousePos = pos;
                    _startElementX = layer.X;
                    _startElementY = layer.Y;
                    e.Pointer.Capture(EditorCanvas); // Захватываем мышь
                    return;
                }
            }
        }
    }

    private void Canvas_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDragging || _selectedLayer == null || _selectedUiElement == null) return;

        var pos = e.GetPosition(EditorCanvas);
        double dx = pos.X - _startMousePos.X;
        double dy = pos.Y - _startMousePos.Y;

        _selectedLayer.X = _startElementX + dx;
        _selectedLayer.Y = _startElementY + dy;

        Canvas.SetLeft(_selectedUiElement, _selectedLayer.X);
        Canvas.SetTop(_selectedUiElement, _selectedLayer.Y);

        // Обновляем поля справа
        TxtX.Text = _selectedLayer.X.ToString("F0");
        TxtY.Text = _selectedLayer.Y.ToString("F0");
    }

    private void Canvas_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDragging = false;
        e.Pointer.Capture(null);
    }

    private void SelectElement(Element element, Image uiElement)
    {
        _selectedLayer = element;
        _selectedUiElement = uiElement;
        
        TxtX.Text = element.X.ToString("F0");
        TxtY.Text = element.Y.ToString("F0");
        TxtRot.Text = element.Rotation.ToString("F0");
    }

    // Сохранение в наш JSON
    private void SaveProject_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            // Используем абсолютный путь - папка с .exe файлом
            string savePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "project.json");
            
            var project = new 
            {
                metadata = new 
                {
                    format = "TDG_CONFIGURATOR_PROJECT",
                    version = "1.0",
                    app = "TDG Configurator",
                    created = DateTime.Now.ToString("o"),
                    modified = DateTime.Now.ToString("o")
                },
                canvas = new { width = 1024, height = 600 },
                assets = new { images = new List<string>() },
                layers = _elements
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