using Avalonia;
using Avalonia.Data;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using tdg_dash_studio.Models;
using tdg_dash_studio.Helpers;
using System;
using System.Threading.Tasks;
using System.Text.Json;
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
    public ObservableCollection<ImageAsset> ImageAssets => _assets.Images;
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
    private Control? _selectedUiElement;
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

    private readonly DateTime _createdAt = DateTime.Now;
    private DispatcherTimer? _autosaveTimer;

    public MainWindow()
    {
        // Создаём рабочую папку проекта
        InitializeWorkDirectory();

        _elements.CollectionChanged += (_, e) =>
        {
            if (e.NewItems != null)
                foreach (Element el in e.NewItems) el.PropertyChanged += ElementChanged;
            if (e.OldItems != null)
                foreach (Element el in e.OldItems) el.PropertyChanged -= ElementChanged;
            ScheduleAutosave();
        };

        InitializeComponent();
        DataContext = this;

        _selectionFrame = new SelectionFrame(EditorCanvas);
        _selectionFrame.Hide();
        foreach (var handle in _selectionFrame.Handles)
            handle.PointerPressed += Handle_PointerPressed;

        _selectionFrame.RotateHandle.PointerPressed += RotateHandle_PointerPressed;

        InitializePages();
        InitializeAssets();

        WriteWorkProject();
    }

    private void ElementChanged(object? sender, PropertyChangedEventArgs e) => ScheduleAutosave();

    private void InitializeWorkDirectory()
    {
        var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
        var assetsDir = Path.Combine(workDir, "assets");
        var imagesDir = Path.Combine(assetsDir, "images");
        var fontsDir = Path.Combine(assetsDir, "fonts");
        
        Directory.CreateDirectory(imagesDir);
        Directory.CreateDirectory(fontsDir);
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

        _assets.Images.CollectionChanged += (_, _) => 
        {
            ScheduleAutosave();
            UpdateImageAssetComboBox(); // Обновляем ComboBox при изменении библиотеки
        };
        _assets.Colors.CollectionChanged += (_, _) => ScheduleAutosave();
        _assets.Fonts.CollectionChanged += (_, _) => ScheduleAutosave();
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
            if (element.Type != "IMAGE") continue;
            
            var asset = FindImageAsset(element.ImageAssetId);
            var bmp = (asset != null && File.Exists(asset.FullPath)) ? LoadBitmap(asset.FullPath) : null;

            Control uiElement;
    
            if (bmp != null)
            {
                // Нормальный элемент с картинкой
                uiElement = new Image
                {
                    Source = bmp,
                    Stretch = Stretch.Fill
                };
            }
            else
            {
                // 🔥 Ассет не найден — красный квадрат
                uiElement = new Border
                {
                    Background = new SolidColorBrush(Colors.DarkRed),
                    BorderBrush = new SolidColorBrush(Colors.Red),
                    BorderThickness = new Thickness(2)
                };
            }
            uiElement.Tag = element; 
            
            // BINDING: Привязываем UI напрямую к модели!
            uiElement.Bind(Canvas.LeftProperty, new Binding("X") { Source = element });
            uiElement.Bind(Canvas.TopProperty, new Binding("Y") { Source = element });

            // Привязываем размеры к модели (вместо жёстко заданных 100x100)
            uiElement.Bind(Image.WidthProperty, new Binding("Width") { Source = element });
            uiElement.Bind(Image.HeightProperty, new Binding("Height") { Source = element });
            
            // Настраиваем трансформации (поворот и масштаб)
            var rotateTransform = new RotateTransform();
            rotateTransform.Bind(RotateTransform.AngleProperty, new Binding("Rotation") { Source = element });

            var transformGroup = new TransformGroup();
            //transformGroup.Children.Add(scaleTransform);
            transformGroup.Children.Add(rotateTransform);
            
            uiElement.RenderTransform = transformGroup;
            
            EditorCanvas.Children.Add(uiElement);
            
            //element.PropertyChanged -= Element_PropertyChanged; // Сначала отписываемся (на случай повторного вызова)
            //element.PropertyChanged += Element_PropertyChanged;
        }

        _selectionFrame?.Hide();
        _selectionFrame?.BringToFront();
        //Пересоздаём рамку (потому что Children.Clear() её удалил)
        //_selectionFrame = new SelectionFrame(EditorCanvas);
        //_selectionFrame.Hide();

        RefreshElementsList();
    }

    private ImageAsset? FindImageAsset(string id) =>
        string.IsNullOrEmpty(id) ? null : _assets.Images.FirstOrDefault(a => a.Id == id);

    // Читаем в память, чтобы не держать файл открытым — иначе повторный импорт
    // с таким же именем не сможет его перезаписать
    private static Bitmap LoadBitmap(string path) =>
        new Bitmap(new MemoryStream(File.ReadAllBytes(path)));

    /*private void Element_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // При изменении Name обновляем список элементов
        if (e.PropertyName == nameof(Element.Name))
        {
            RefreshElementsList();
        }
    }*/

    private void CreateImage_Click(object? sender, RoutedEventArgs e)
    {
        if (_assets.Images.Count == 0)
        {
            ShowMessageBox("Библиотека изображений пуста. Добавьте изображения через библиотеку.");
            return;
        }
        
        // Берём первое изображение из библиотеки (позже будет диалог выбора)
        var imageAsset = _assets.Images[0];
        
        if (!File.Exists(imageAsset.FullPath))
        {
            ShowMessageBox($"Файл не найден: {imageAsset.FullPath}");
            return;
        }

        var bitmap = LoadBitmap(imageAsset.FullPath);
        
        var element = new Element
        {
            Page = _currentPage,
            Type = "IMAGE",
            Name = $"Image {_elements.Count + 1}",
            X = 100 + (_elements.Count * 20),
            Y = 100 + (_elements.Count * 20),
            Width = bitmap.Size.Width,
            Height = bitmap.Size.Height,
            Rotation = 0,
            ImageAssetId = imageAsset.Id // Связь с ассетом по ID
        };
        
        _elements.Add(element);
        RefreshCanvas();
        
        var uiImg = EditorCanvas.Children.OfType<Control>().LastOrDefault(i => i.Tag == element);
        if (uiImg != null) SelectElement(element, uiImg);
    }

    // Логика выделения и перетаскивания
    private void Canvas_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_isResizing || _isRotating) return;
        EditorCanvas.Focus();
        var pos = e.GetPosition(EditorCanvas);

    Console.WriteLine($"[DEBUG] Click at: X={pos.X:F0}, Y={pos.Y:F0}");
    Console.WriteLine($"[DEBUG] Children count: {EditorCanvas.Children.Count}");
        
        // Ищем, по какому элементу кликнули (перебираем с верха вниз)
        foreach (var child in EditorCanvas.Children.Reverse())
        {
            Console.WriteLine($"[DEBUG] Child: {child.GetType().Name}, Tag: {child.Tag?.GetType().Name ?? "null"}");
            if (child.Tag is Element element)
            {
                Console.WriteLine($"[DEBUG] Found element: {element.Name} at X={element.X:F0}, Y={element.Y:F0}");
                var local = ToLocal(pos,
                    element.X + element.Width / 2,
                    element.Y + element.Height / 2,
                    element.Rotation);

                var bounds = new Rect(element.X, element.Y, element.Width, element.Height);
                Console.WriteLine($"[DEBUG] Bounds: {bounds}, Local: {local}, Contains: {bounds.Contains(local)}");
                if (bounds.Contains(local))
                {
                    Console.WriteLine($"[DEBUG] SELECTED: {element.Name}");
                    SelectElement(element, child);
                    _isDragging = true;
                    _startMousePos = pos;
                    _startElementX = element.X;
                    _startElementY = element.Y;
                    e.Pointer.Capture(EditorCanvas); // Захватываем мышь
                    return;
                }
            }
        }
        Console.WriteLine("[DEBUG] No element selected");
        // Если клик не попал ни на один элемент — сбрасываем выделение
        ClearSelection();
    }

    private void ClearSelection()
    {
        if (_selectedElement != null)
        {
            _selectedElement.PropertyChanged -= SelectedElement_PropertyChanged;
        }
        
        SelectedElement = null;
        _selectedUiElement = null;
        
        _selectionFrame?.Hide();
        
        // Очищаем DataContext панели свойств
        var panel = this.FindControl<Border>("PropertiesPanel");
        if (panel != null)
        {
            panel.DataContext = null;
        }
        
        // Снимаем выделение в списке элементов
        var listBox = this.FindControl<ListBox>("ElementsListBox");
        if (listBox != null)
        {
            listBox.SelectedItem = null;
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
        
        //SelectedElement.PropertyChanged -= Element_PropertyChanged; // Отписываемся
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
        else if (e.Key == Key.Escape && SelectedElement != null)
        {
            ClearSelection();
            e.Handled = true;
        }
    }

    private void SelectElement(Element element, Control uiElement)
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
        // Обновляем ComboBox с ассетами
        UpdateImageAssetComboBox();

        Console.WriteLine($"[DEBUG] Выбран элемент: {element.Name}, X={element.X}, Y={element.Y}");
    }

    private void UpdateImageAssetComboBox()
    {
        var comboBox = this.FindControl<ComboBox>("ImageAssetComboBox");
        if (comboBox == null) return;
        
        // Заполняем список ассетов
        comboBox.ItemsSource = _assets.Images;
        
        // Выбираем текущий ассет элемента
        if (SelectedElement != null && !string.IsNullOrEmpty(SelectedElement.ImageAssetId))
        {
            var currentAsset = _assets.Images.FirstOrDefault(a => a.Id == SelectedElement.ImageAssetId);
            comboBox.SelectedItem = currentAsset;
        }
        else
        {
            comboBox.SelectedItem = null;
        }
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
        WriteWorkProject();
        ShowMessageBox("Проект сохранён в _work/project.json");
    }

    // Вспомогательный метод для показа сообщений (простая реализация через консоль)
    private void ShowMessageBox(string message)
    {
        //Console.WriteLine("=== СООБЩЕНИЕ ===");
        //Console.WriteLine(message);
        //Console.WriteLine("=================");
        
        // Если хочешь видеть в UI, можно использовать диалог Avalonia:
        var msgBox = new Window { Title = "Сообщение", Width = 400, Height = 200 };
        msgBox.Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
        msgBox.ShowDialog(this);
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
        
        var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
        
        foreach (var file in files)
        {
            var sourcePath = file.Path.LocalPath;
            var fileName = Path.GetFileName(sourcePath);
            var destPath = Path.Combine(workDir, "assets", "images", fileName);
            
            // Копируем файл в рабочую папку
            File.Copy(sourcePath, destPath, overwrite: true);
            
            var relativePath = Path.GetRelativePath(workDir, destPath);
            
            _assets.Images.Add(new ImageAsset
            {
                FileName = fileName,
                RelativePath = relativePath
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
        
        var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
        var destPath = Path.Combine(workDir, "assets", "fonts", fileName);
        
        // Копируем файл в рабочую папку
        File.Copy(sourcePath, destPath, overwrite: true);
        
        var relativePath = Path.GetRelativePath(workDir, destPath);
        
        _assets.Fonts.Add(new FontAsset
        {
            FileName = fileName,
            RelativePath = relativePath
        });
    }

    private void ScheduleAutosave()
    {
        _autosaveTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _autosaveTimer.Tick -= AutosaveTimer_Tick;
        _autosaveTimer.Tick += AutosaveTimer_Tick;
        _autosaveTimer.Stop();
        _autosaveTimer.Start();
    }

    private void AutosaveTimer_Tick(object? sender, EventArgs e)
    {
        _autosaveTimer!.Stop();
        WriteWorkProject();
    }

    private void WriteWorkProject()
    {
        try
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work", "project.json");
            var json = JsonSerializer.Serialize(BuildProjectDocument(),
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AUTOSAVE ERROR] {ex.Message}");
        }
    }

    private object BuildProjectDocument()
    {
        var pagesWithContent = _elements
            .GroupBy(el => el.Page).OrderBy(g => g.Key).Select(g => g.Key).ToList();

        return new
        {
            metadata = new
            {
                format = "TDG_DASH_STUDIO_PROJECT",
                version = "1.0",
                app = "TDG Dash Studio",
                createdAt = _createdAt.ToString("o"),
                modifiedAt = DateTime.Now.ToString("o"),
                totalPages = 10
            },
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
    }

    public bool IsAssetUsed(string assetId)
    {
        if (string.IsNullOrEmpty(assetId)) return false;
        return _elements.Any(e => 
            e.ImageAssetId == assetId || 
            e.FontAssetId == assetId || 
            e.ColorAssetId == assetId);
    }

    private void DeleteImageAsset(string assetId)
    {
        if (IsAssetUsed(assetId))
        {
            ShowMessageBox("⚠️ Невозможно удалить: этот ассет используется в элементах на холсте!\nСначала удалите или измените элементы, которые его используют.");
            return;
        }
        
        var asset = _assets.Images.FirstOrDefault(a => a.Id == assetId);
        if (asset != null)
        {
            // 1. Удаляем физический файл из _work/
            if (File.Exists(asset.FullPath))
            {
                try { File.Delete(asset.FullPath); }
                catch { /* Игнорируем ошибки удаления файла, если он вдруг залочен */ }
            }
            
            // 2. Удаляем из коллекции (это автоматически обновит UI и запустит автосейв)
            _assets.Images.Remove(asset);
            ScheduleAutosave();
        }
    }

    // Аналогично для шрифтов (цвета удалять пока не будем, они просто значения в JSON)
    private void DeleteFontAsset(string assetId)
    {
        if (IsAssetUsed(assetId))
        {
            ShowMessageBox("⚠️ Невозможно удалить: этот шрифт используется в текстовых элементах!");
            return;
        }
        
        var asset = _assets.Fonts.FirstOrDefault(a => a.Id == assetId);
        if (asset != null)
        {
            if (File.Exists(asset.FullPath)) File.Delete(asset.FullPath);
            _assets.Fonts.Remove(asset);
            ScheduleAutosave();
        }
    }

    private void DeleteImageAsset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is ImageAsset asset)
        {
            DeleteImageAsset(asset.Id);
        }
    }

    private void DeleteFontAsset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is FontAsset asset)
        {
            DeleteFontAsset(asset.Id);
        }
    }

    private void DeleteColorAsset(string assetId)
    {
        if (IsAssetUsed(assetId))
        {
            ShowMessageBox("⚠️ Невозможно удалить: этот цвет используется в элементах на холсте!\nСначала удалите или измените элементы, которые его используют.");
            return;
        }
        
        var asset = _assets.Colors.FirstOrDefault(a => a.Id == assetId);
        if (asset != null)
        {
            // Цвета не имеют физического файла, просто удаляем из коллекции
            _assets.Colors.Remove(asset);
            ScheduleAutosave();
        }
    }

    private void DeleteColorAsset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is ColorAsset asset)
        {
            DeleteColorAsset(asset.Id);
        }
    }

    private async void EditColorAsset_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.DataContext is not ColorAsset asset) return;
        
        var dialog = new Views.ColorEditorDialog();
        dialog.Initialize(asset.Name, asset.Hex);
        
        await dialog.ShowDialog(this);
        
        if (dialog.IsConfirmed && dialog.ResultName != null && dialog.ResultHex != null)
        {
            asset.Name = dialog.ResultName;
            asset.Hex = dialog.ResultHex;
            ScheduleAutosave();
            //var listBox = this.FindControl<ListBox>("ColorsListBox");
            //listBox?.Items.Refresh();
        }
    }

    private async void ColorItem_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount != 2) return;
        if (sender is not StackPanel panel) return;
        if (panel.DataContext is not ColorAsset asset) return;
        
        var dialog = new Views.ColorEditorDialog();
        dialog.Initialize(asset.Name, asset.Hex);
        
        await dialog.ShowDialog(this);
        
        if (dialog.IsConfirmed && dialog.ResultName != null && dialog.ResultHex != null)
        {
            asset.Name = dialog.ResultName;
            asset.Hex = dialog.ResultHex;
            ScheduleAutosave();
        }
        
        e.Handled = true;
    }

    private void ImageAssetComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox comboBox) return;
        if (SelectedElement == null) return;
        if (comboBox.SelectedItem is not ImageAsset selectedAsset) return;
        
        SelectedElement.ImageAssetId = selectedAsset.Id;
        ScheduleAutosave();

        // Обновляем изображение на холсте
        if (_selectedUiElement is Image img)
        {
            if (File.Exists(selectedAsset.FullPath))
            {
                try
                {
                    img.Source = new Bitmap(new MemoryStream(File.ReadAllBytes(selectedAsset.FullPath)));
                }
                catch { }
            }
        }
    }

    private void ResetSize_Click(object? sender, RoutedEventArgs e)
    {
        if (SelectedElement == null) return;
        if (string.IsNullOrEmpty(SelectedElement.ImageAssetId)) return;
        
        var asset = _assets.Images.FirstOrDefault(a => a.Id == SelectedElement.ImageAssetId);
        if (asset == null || !File.Exists(asset.FullPath)) return;
        
        try
        {
            using var bitmap = new Bitmap(new MemoryStream(File.ReadAllBytes(asset.FullPath)));
            SelectedElement.Width = bitmap.Size.Width;
            SelectedElement.Height = bitmap.Size.Height;
            ScheduleAutosave();
        }
        catch { }
    }

    private async void RemoveUnusedImages_Click(object? sender, RoutedEventArgs e)
    {
        var unused = _assets.Images.Where(a => !_elements.Any(el => el.ImageAssetId == a.Id)).ToList();
        
        if (unused.Count == 0)
        {
            ShowMessageBox("Все изображения используются");
            return;
        }
        
        var names = string.Join("\n", unused.Select(a => a.FileName));
        var confirm = await ShowConfirm($"Удалить {unused.Count} неиспользуемых изображений?\n\n{names}");
        
        if (!confirm) return;
        
        foreach (var asset in unused)
        {
            if (File.Exists(asset.FullPath)) File.Delete(asset.FullPath);
            _assets.Images.Remove(asset);
        }
        
        ScheduleAutosave();
    }

    private async void RemoveUnusedColors_Click(object? sender, RoutedEventArgs e)
    {
        var unused = _assets.Colors.Where(a => !_elements.Any(el => el.ColorAssetId == a.Id)).ToList();
        
        if (unused.Count == 0)
        {
            ShowMessageBox("Все цвета используются");
            return;
        }
        
        var names = string.Join("\n", unused.Select(a => a.Name));
        var confirm = await ShowConfirm($"Удалить {unused.Count} неиспользуемых цветов?\n\n{names}");
        
        if (!confirm) return;
        
        foreach (var asset in unused)
        {
            _assets.Colors.Remove(asset);
        }
        
        ScheduleAutosave();
    }

    private async void RemoveUnusedFonts_Click(object? sender, RoutedEventArgs e)
    {
        var unused = _assets.Fonts.Where(a => !_elements.Any(el => el.FontAssetId == a.Id)).ToList();
        
        if (unused.Count == 0)
        {
            ShowMessageBox("Все шрифты используются");
            return;
        }
        
        var names = string.Join("\n", unused.Select(a => a.FileName));
        var confirm = await ShowConfirm($"Удалить {unused.Count} неиспользуемых шрифтов?\n\n{names}");
        
        if (!confirm) return;
        
        foreach (var asset in unused)
        {
            if (File.Exists(asset.FullPath)) File.Delete(asset.FullPath);
            _assets.Fonts.Remove(asset);
        }
        
        ScheduleAutosave();
    }

    private async Task<bool> ShowConfirm(string message)
    {
        var window = new Window
        {
            Title = "Подтверждение",
            Width = 400,
            Height = 250,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = new SolidColorBrush(Color.Parse("#2D2D30"))
        };
        
        var tcs = new TaskCompletionSource<bool>();
        
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 15 };
        
        panel.Children.Add(new TextBlock 
        { 
            Text = message, 
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.White
        });
        
        var buttonPanel = new StackPanel 
        { 
            Orientation = Avalonia.Layout.Orientation.Horizontal, 
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 10
        };
        
        var yesButton = new Button { Content = "Да", Width = 80 };
        yesButton.Click += (_, _) => { tcs.SetResult(true); window.Close(); };
        
        var noButton = new Button { Content = "Нет", Width = 80 };
        noButton.Click += (_, _) => { tcs.SetResult(false); window.Close(); };
        
        buttonPanel.Children.Add(yesButton);
        buttonPanel.Children.Add(noButton);
        panel.Children.Add(buttonPanel);
        
        window.Content = panel;
        await window.ShowDialog(this);
        
        return await tcs.Task;
    }
}