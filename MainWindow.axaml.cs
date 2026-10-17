using Avalonia;
using Avalonia.Data;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using tdg_dash_studio.Models;
using tdg_dash_studio.Helpers;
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
    private SelectionFrame? _selectionFrame;
    private ProjectAssets _assets = new();
    
    private readonly int[] _pages = Enumerable.Range(1, 10).ToArray();
    private int _currentPage = 1;

    // Для перетаскивания
    private bool _isDragging = false;
    private Point _startMousePos;
    private double _startElementX, _startElementY;
    private bool _isResizing = false;
    private int _resizeIndex = -1;
    private Point _resizeStartLocal;
    private Point _resizeCenter;
    private double _resizeStartX, _resizeStartY, _resizeStartW, _resizeStartH;
    private double _resizeRotation;
    private bool _isRotating = false;
    private double _rotateStartAngle;           // угол мыши в начале драга (градусы)
    private double _rotateElementStartRotation; // поворот элемента в начале драга

    public MainWindow()
    {
        InitializeComponent();

        _selectionFrame = new SelectionFrame(EditorCanvas);
        _selectionFrame.Hide();
        foreach (var handle in _selectionFrame.Handles)
            handle.PointerPressed += Handle_PointerPressed;

        _selectionFrame.RotateHandle.PointerPressed += RotateHandle_PointerPressed;

        InitializePages();
        InitializeAssets();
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

    private void InitializeAssets()
    {
        var imagesListBox = this.FindControl<ListBox>("ImagesListBox");
        var colorsListBox = this.FindControl<ListBox>("ColorsListBox");
        var fontsListBox = this.FindControl<ListBox>("FontsListBox");
        
        if (imagesListBox != null) imagesListBox.ItemsSource = _assets.Images;
        if (colorsListBox != null) colorsListBox.ItemsSource = _assets.Colors;
        if (fontsListBox != null) fontsListBox.ItemsSource = _assets.Fonts;
        
        // Добавляем тестовые цвета (как в оригинальном scr.txt)
        _assets.Colors.Add(new ColorAsset { Name = "White", Hex = "#FFFFFFFF" });
        _assets.Colors.Add(new ColorAsset { Name = "Green", Hex = "#FF19CE3D" });
        _assets.Colors.Add(new ColorAsset { Name = "Red", Hex = "#FFFF0000" });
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
        if (_selectedElement != null)
        {
            _selectedElement.PropertyChanged -= SelectedElement_PropertyChanged;
        }

        foreach (var child in EditorCanvas.Children.OfType<Image>()
                          .Where(i => i.Tag is Element).ToList())
        EditorCanvas.Children.Remove(child);
        
        _selectedElement = null;
        _selectedUiElement = null;

        var panel = this.FindControl<Border>("PropertiesPanel");
        if (panel != null) panel.DataContext = null;

        // Показываем только элементы текущей страницы
        var pageElements = _elements.Where(e => e.Page == _currentPage);
        
        foreach (var element in pageElements)
        {
            if (element.Type == "IMAGE" && !string.IsNullOrEmpty(element.ImagePath))
            {
                var img = new Image
                {
                    Source = new Bitmap(element.ImagePath),
                    RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                    Stretch = Stretch.Fill,
                    Tag = element
                };
                
                // BINDING: Привязываем UI напрямую к модели!
                img.Bind(Canvas.LeftProperty, new Binding("X") { Source = element });
                img.Bind(Canvas.TopProperty, new Binding("Y") { Source = element });

                // Привязываем размеры к модели (вместо жёстко заданных 100x100)
                img.Bind(Image.WidthProperty, new Binding("Width") { Source = element });
                img.Bind(Image.HeightProperty, new Binding("Height") { Source = element });
                
                // Настраиваем трансформации (поворот и масштаб)
                var rotateTransform = new RotateTransform();
                rotateTransform.Bind(RotateTransform.AngleProperty, new Binding("Rotation") { Source = element });

                var transformGroup = new TransformGroup();
                //transformGroup.Children.Add(scaleTransform);
                transformGroup.Children.Add(rotateTransform);
                
                img.RenderTransform = transformGroup;
                
                EditorCanvas.Children.Add(img);
            }
        }

        _selectionFrame?.Hide();
        _selectionFrame?.BringToFront();
        //Пересоздаём рамку (потому что Children.Clear() её удалил)
        //_selectionFrame = new SelectionFrame(EditorCanvas);
        //_selectionFrame.Hide();

        RefreshElementsList();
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

        var bitmap = new Bitmap(testImagePath);
        double realWidth = bitmap.Size.Width;
        double realHeight = bitmap.Size.Height;

        var element = new Element
        {
            Page = _currentPage,
            AssetIndex = 0,
            X = 100, Y = 100,
            Rotation = 0,
            ImagePath = testImagePath,
            Width = realWidth,
            Height = realHeight,
            Name = $"Image {_elements.Count + 1}"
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
        if (_isResizing || _isRotating) return;
        EditorCanvas.Focus();
        var pos = e.GetPosition(EditorCanvas);
        
        // Ищем, по какому элементу кликнули (перебираем с верха вниз)
        foreach (var child in EditorCanvas.Children.Reverse())
        {
            if (child is Image img && child.Tag is Element element)
            {
                var local = ToLocal(pos,
                    element.X + element.Width / 2,
                    element.Y + element.Height / 2,
                    element.Rotation);

                var bounds = new Rect(element.X, element.Y, element.Width, element.Height);
                if (bounds.Contains(local))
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
        if (_isResizing)
        {
            ResizeSelectedElement(e.GetPosition(EditorCanvas));
            return;
        }
        if (_isRotating && SelectedElement != null)
        {
            var mouse = e.GetPosition(EditorCanvas);
            var el = SelectedElement;
            var center = new Point(el.X + el.Width / 2, el.Y + el.Height / 2);

            var currentAngle = Math.Atan2(mouse.Y - center.Y, mouse.X - center.X) * 180.0 / Math.PI;
            var delta = currentAngle - _rotateStartAngle;

            el.Rotation = _rotateElementStartRotation + delta;
            return;
        }
        if (!_isDragging || _selectedElement == null || _selectedUiElement == null) return;

        var pos = e.GetPosition(EditorCanvas);
        double dx = pos.X - _startMousePos.X;
        double dy = pos.Y - _startMousePos.Y;

        SelectedElement.X = _startElementX + (pos.X - _startMousePos.X);
        SelectedElement.Y = _startElementY + (pos.Y - _startMousePos.Y);
        
        UpdateSelectionFrame();
    }

    private void Canvas_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDragging = false;
        _isResizing = false;
        _resizeIndex = -1;
        _isRotating = false;
        e.Pointer.Capture(null);
    }

    private void PropertiesPanel_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        // Отдаём фокус холсту: TextBox его теряет, binding к этому моменту уже записан в модель
        EditorCanvas.Focus();
        e.Handled = true;
    }

    private void RefreshElementsList()
    {
        var listBox = this.FindControl<ListBox>("ElementsListBox");
        if (listBox == null) return;
        
        // Фильтруем элементы по текущей странице
        var pageElements = _elements.Where(e => e.Page == _currentPage).ToList();
        listBox.ItemsSource = pageElements;
        
        // Если есть выбранный элемент — выделяем его в списке
        if (SelectedElement != null && pageElements.Contains(SelectedElement))
        {
            listBox.SelectedItem = SelectedElement;
        }
    }

    private void ElementsListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        var listBox = this.FindControl<ListBox>("ElementsListBox");
        if (listBox == null || listBox.SelectedItem is not Element selectedElement) return;
        
        // Синхронизируем с холстом
        var uiImg = EditorCanvas.Children.OfType<Image>().FirstOrDefault(i => i.Tag == selectedElement);
        if (uiImg != null)
        {
            SelectElement(selectedElement, uiImg);
        }
    }

    private void MoveElementUp_Click(object? sender, RoutedEventArgs e)
    {
        if (SelectedElement == null) return;
        
        int index = _elements.IndexOf(SelectedElement);
        if (index > 0)
        {
            _elements.Move(index, index - 1);
            RefreshCanvas();
            RefreshElementsList();
        }
    }

    private void MoveElementDown_Click(object? sender, RoutedEventArgs e)
    {
        if (SelectedElement == null) return;
        
        int index = _elements.IndexOf(SelectedElement);
        if (index < _elements.Count - 1)
        {
            _elements.Move(index, index + 1);
            RefreshCanvas();
            RefreshElementsList();
        }
    }

    private void DeleteElement_Click(object? sender, RoutedEventArgs e)
    {
        if (SelectedElement == null) return;
        
        _elements.Remove(SelectedElement);
        SelectedElement = null;
        _selectedUiElement = null;
        
        RefreshCanvas();
        RefreshElementsList();
    }

    private void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        // Игнорируем, если фокус в TextBox (пользователь печатает)
        if (FocusManager?.GetFocusedElement() is TextBox) return;
        
        if (e.Key == Key.Delete && SelectedElement != null)
        {
            DeleteElement_Click(sender, e);
            e.Handled = true;
        }
    }

    private void SelectElement(Element element, Image uiElement)
    {
        if (_selectedElement != null)
        {
            _selectedElement.PropertyChanged -= SelectedElement_PropertyChanged;
        }

        _selectedElement = element;
        _selectedUiElement = uiElement;

        element.PropertyChanged += SelectedElement_PropertyChanged;

        _selectionFrame?.Show();
        UpdateSelectionFrame();

        var propertiesPanel = this.FindControl<Border>("PropertiesPanel");
        if (propertiesPanel != null)
        {
            propertiesPanel.DataContext = element;
        }
        var listBox = this.FindControl<ListBox>("ElementsListBox");
        if (listBox != null && listBox.ItemsSource is IEnumerable<Element> items && items.Contains(element))
        {
            listBox.SelectedItem = element;
        }

        Console.WriteLine($"[DEBUG] Выбран элемент: {element.Name}, X={element.X}, Y={element.Y}");
    }

    private void SelectedElement_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // 🔥 Обновляем рамку при любом изменении свойств элемента
        UpdateSelectionFrame();
    }

    private void UpdateSelectionFrame()
    {
        if (_selectionFrame == null || SelectedElement == null) return;
        
        _selectionFrame.UpdatePosition(
            SelectedElement.X,
            SelectedElement.Y,
            SelectedElement.Width,
            SelectedElement.Height,
            SelectedElement.Rotation
        );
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
                metadata = new { format = "TDG_DASH_STUDIO_PROJECT", version = "1.0", app = "TDG Dash Studio", totalPages = 10 },
                canvas = new { width = 1024, height = 600 },
                pages = pagesWithContent,
                assets = new 
                { 
                    images = _assets.Images.ToList(),
                    colors = _assets.Colors.ToList(),
                    fonts = _assets.Fonts.ToList()
                },
                elements = _elements.ToList()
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

    // Переводит экранные координаты в локальные (неповёрнутые) координаты элемента
    private static Point ToLocal(Point p, double cx, double cy, double rotationDeg)
    {
        double rad = -rotationDeg * Math.PI / 180.0;
        double dx = p.X - cx, dy = p.Y - cy;
        return new Point(
            cx + dx * Math.Cos(rad) - dy * Math.Sin(rad),
            cy + dx * Math.Sin(rad) + dy * Math.Cos(rad));
    }

    private void Handle_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border handle || handle.Tag is not int index) return;
        if (SelectedElement == null) return;

        var el = SelectedElement;
        _resizeIndex = index;
        _resizeStartX = el.X;
        _resizeStartY = el.Y;
        _resizeStartW = el.Width;
        _resizeStartH = el.Height;
        _resizeRotation = el.Rotation;
        _resizeCenter = new Point(el.X + el.Width / 2, el.Y + el.Height / 2);

        _resizeStartLocal = ToLocal(e.GetPosition(EditorCanvas),
            _resizeCenter.X, _resizeCenter.Y, _resizeRotation);

        _isResizing = true;
        e.Pointer.Capture(EditorCanvas);
        e.Handled = true;
    }

    private void ResizeSelectedElement(Point mouse)
    {
        var el = SelectedElement;
        if (el == null) return;

        int i = _resizeIndex;
        bool left   = i is 0 or 6 or 7;
        bool right  = i is 2 or 3 or 4;
        bool top    = i is 0 or 1 or 2;
        bool bottom = i is 4 or 5 or 6;

        // 1. Мышь в локальной системе, ЗАФИКСИРОВАННОЙ на начало драга.
        //    Берём именно старую точку отсчёта, иначе центр будет "уплывать"
        //    по мере изменения размера и появится обратная связь.
        var p = ToLocal(mouse, _resizeCenter.X, _resizeCenter.Y, _resizeRotation);
        double dx = p.X - _resizeStartLocal.X;
        double dy = p.Y - _resizeStartLocal.Y;

        // 2. Новый прямоугольник в той же локальной системе.
        double l = _resizeStartX + (left ? dx : 0);
        double r = _resizeStartX + _resizeStartW + (right ? dx : 0);
        double t = _resizeStartY + (top ? dy : 0);
        double b = _resizeStartY + _resizeStartH + (bottom ? dy : 0);

        const double minSize = 5;
        if (r - l < minSize) { if (left) l = r - minSize; else r = l + minSize; }
        if (b - t < minSize) { if (top) t = b - minSize; else b = t + minSize; }

        double w = r - l, h = b - t;

        // 3. Якорь — противоположная от маркера сторона.
        //    Чтобы он стоял на месте на ЭКРАНЕ, а не в локальных координатах,
        //    компенсируем сдвиг центра поворотом: C_new = C_old + R(θ)·(off_old − off_new).
        //    При θ = 0 формула вырождается в обычное "противоположный угол на месте".
        double ax = left ? 0.5 : right ? -0.5 : 0;
        double ay = top  ? 0.5 : bottom ? -0.5 : 0;

        double ox = ax * (_resizeStartW - w);
        double oy = ay * (_resizeStartH - h);

        double rad = _resizeRotation * Math.PI / 180.0;
        double cx = _resizeCenter.X + ox * Math.Cos(rad) - oy * Math.Sin(rad);
        double cy = _resizeCenter.Y + ox * Math.Sin(rad) + oy * Math.Cos(rad);

        // 4. Пишем в модель — картинка и рамка обновятся сами через Binding.
        el.Width = w;
        el.Height = h;
        el.X = cx - w / 2;
        el.Y = cy - h / 2;
    }

    private void RotateHandle_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (SelectedElement == null) return;

        var el = SelectedElement;
        var mouse = e.GetPosition(EditorCanvas);
        var center = new Point(el.X + el.Width / 2, el.Y + el.Height / 2);

        // Запоминаем угол от центра до мыши и текущий поворот элемента
        _rotateStartAngle = Math.Atan2(mouse.Y - center.Y, mouse.X - center.X) * 180.0 / Math.PI;
        _rotateElementStartRotation = el.Rotation;

        _isRotating = true;
        e.Pointer.Capture(EditorCanvas);
        e.Handled = true; // 🔥 Чтобы клик не всплыл до Canvas_PointerPressed
    }

    private async void AddImageAsset_Click(object? sender, RoutedEventArgs e)
    {
        var files = await this.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Выберите изображения",
            AllowMultiple = true,
            FileTypeFilter = new[] 
            { 
                new FilePickerFileType("Images") 
                { 
                    Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp" } 
                } 
            }
        });
        
        if (files == null || files.Count == 0) return;
        
        foreach (var file in files)
        {
            var sourcePath = file.Path.LocalPath;
            var fileName = Path.GetFileName(sourcePath);
            var destPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", fileName);
            
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            File.Copy(sourcePath, destPath, overwrite: true);
            
            _assets.Images.Add(new ImageAsset
            {
                FileName = fileName,
                FullPath = destPath
            });
        }
    }

    private void AddColorAsset_Click(object? sender, RoutedEventArgs e)
    {
        // Пока добавляем фиксированный цвет — потом сделаем диалог выбора
        _assets.Colors.Add(new ColorAsset
        {
            Name = $"Color {_assets.Colors.Count + 1}",
            Hex = "#FF" + Guid.NewGuid().ToString("N")[..6].ToUpper()
        });
    }

    private async void AddFontAsset_Click(object? sender, RoutedEventArgs e)
    {
        var files = await this.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Выберите шрифт",
            AllowMultiple = false,
            FileTypeFilter = new[] 
            { 
                new FilePickerFileType("Fonts") 
                { 
                    Patterns = new[] { "*.fon", "*.ttf", "*.otf" } 
                } 
            }
        });
        
        if (files == null || files.Count == 0) return;
        
        var file = files[0];
        var sourcePath = file.Path.LocalPath;
        var fileName = Path.GetFileName(sourcePath);
        var destPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", fileName);
        
        Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
        File.Copy(sourcePath, destPath, overwrite: true);
        
        _assets.Fonts.Add(new FontAsset
        {
            FileName = fileName,
            FullPath = destPath
        });
    }
}