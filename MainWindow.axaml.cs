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
using tdg_dash_studio.ViewModels;
using System;
using System.Threading.Tasks;
using System.Text.Json;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.IO.Compression;
using System.Security.Cryptography;

namespace tdg_dash_studio;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private MainViewModel ViewModel => (MainViewModel)DataContext!;

/*
До рефакторинга
*/
    //private ObservableCollection<Element> ViewModel.Elements = new();
    //public ObservableCollection<ImageAsset> ImageAssets => ViewModel.Assets.Images;
    //private Element? ViewModel.SelectedElement;
    /*public Element? SelectedElement
    {
        get => ViewModel.SelectedElement;
        set
        {
            if (ViewModel.SelectedElement != value)
            {
                ViewModel.SelectedElement = value;
                OnPropertyChanged(); // Уведомляем UI, что выбранный элемент сменился
            }
        }
    }*/
    private Control? _selectedUiElement;
    private SelectionFrame? _selectionFrame;
    //private ProjectAssets ViewModel.Assets = new();
    
    private readonly int[] _pages = Enumerable.Range(1, 10).ToArray();
    //private int ViewModel.CurrentPage = 1;
    //private bool _isDirty = false;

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

    /*private void MarkAsDirty()
    {
        if (!_isDirty)
        {
            _isDirty = true;
            UpdateWindowTitle();
        }
    }*/

    /*private void MarkAsClean()
    {
        if (_isDirty)
        {
            _isDirty = false;
            UpdateWindowTitle();
        }
    }*/

    /*private void UpdateWindowTitle()
    {
        Title = _isDirty ? "TDG Dash Studio *" : "TDG Dash Studio";
    }*/

    public MainWindow()
    {
        // Создаём рабочую папку проекта
        InitializeWorkDirectory();

        InitializeComponent();

        // Устанавливаем ViewModel как DataContext
        DataContext = new MainViewModel();

        ViewModel.Elements.CollectionChanged += (_, e) =>
        {
            if (e.NewItems != null)
                foreach (Element el in e.NewItems) el.PropertyChanged += ElementChanged;
            if (e.OldItems != null)
                foreach (Element el in e.OldItems) el.PropertyChanged -= ElementChanged;
            ScheduleAutosave();
        };

        _selectionFrame = new SelectionFrame(EditorCanvas);
        _selectionFrame.Hide();
        foreach (var handle in _selectionFrame.Handles)
            handle.PointerPressed += Handle_PointerPressed;

        _selectionFrame.RotateHandle.PointerPressed += RotateHandle_PointerPressed;

        InitializePages();
        InitializeAssets();

        // Отслеживаем изменения элементов
        //ViewModel.Elements.CollectionChanged += (_, _) => MarkAsDirty();

        // Отслеживаем изменения ассетов
        //ViewModel.Assets.Images.CollectionChanged += (_, _) => MarkAsDirty();
        //ViewModel.Assets.Colors.CollectionChanged += (_, _) => MarkAsDirty();
        //ViewModel.Assets.Fonts.CollectionChanged += (_, _) => MarkAsDirty();

        // Отслеживаем закрытие окна
        this.Closing += MainWindow_Closing;

        // Автозагрузка проекта из _work/
        //LoadProjectFromWorkDirectory();
        this.Opened += MainWindow_Opened;

        // Реагируем на изменение выделенного элемента в ViewModel
        ViewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.SelectedElement))
            {
                OnSelectedElementChanged();
            }
        };
    }

    private void OnSelectedElementChanged()
    {
        var newElement = ViewModel.SelectedElement;

        // 1. Отписываемся от старого элемента
        if (ViewModel.SelectedElement != null) // Здесь был баг в логике: нужно отписываться от СТАРОГО, а не нового
        {
            // Исправление: нам нужно знать предыдущий элемент. 
            // Но проще всего отписаться от всех, а потом подписаться на новый.
            // Или хранить ссылку на текущий UI-элемент.
        }
        
        // Более чистый подход:
        // Сначала отписываемся от того, от чего были подписаны (если _selectedUiElement.Tag был элементом)
        if (_selectedUiElement?.Tag is Element oldElement)
        {
            oldElement.PropertyChanged -= SelectedElement_PropertyChanged;
        }

        // 2. Обновляем внутреннее поле View
        _selectedUiElement = null;
        if (newElement != null)
        {
            // Ищем соответствующий Control на холсте по Tag
            _selectedUiElement = EditorCanvas.Children
                .OfType<Control>()
                .FirstOrDefault(c => c.Tag == newElement);

            if (_selectedUiElement != null)
            {
                newElement.PropertyChanged += SelectedElement_PropertyChanged;
            }
        }

        // 3. Обновляем рамку выделения
        if (_selectionFrame != null)
        {
            if (newElement != null && _selectedUiElement != null)
            {
                _selectionFrame.Show();
                UpdateSelectionFrame();
            }
            else
            {
                _selectionFrame.Hide();
            }
        }

        // 4. Обновляем панель свойств
        var propertiesPanel = this.FindControl<Border>("PropertiesPanel");
        if (propertiesPanel != null)
        {
            propertiesPanel.DataContext = newElement;
        }

        // 5. Синхронизируем ListBox (пока вручную, как ты и сказал)
        var listBox = this.FindControl<ListBox>("ElementsListBox");
        if (listBox != null)
        {
            listBox.SelectedItem = newElement;
        }

        // 6. Обновляем ComboBox ассетов
        UpdateImageAssetComboBox();

        // 7. Логирование
        if (newElement != null)
        {
            Console.WriteLine($"[DEBUG] Выбран элемент: {newElement.Name}, X={newElement.X}, Y={newElement.Y}");
        }
        else
        {
            Console.WriteLine("[DEBUG] Выделение снято");
        }
    }

    private async void MainWindow_Opened(object? sender, EventArgs e)
    {
        // Отписываемся, чтобы этот код сработал только один раз при запуске
        this.Opened -= MainWindow_Opened;
        
        // Теперь окно полностью видимо, и ShowMessageBox/ShowConfirm будут работать корректно
        LoadProjectFromWorkDirectory();
    }

    private async void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!ViewModel.IsDirty) return;
        
        // Отменяем закрытие
        e.Cancel = true;
        
        var result = await ShowSaveConfirmation();
        
        if (result == SaveConfirmationResult.Save)
        {
            await SaveProjectAndClose();
        }
        else if (result == SaveConfirmationResult.DontSave)
        {
            ViewModel.MarkAsClean();
            Close();
        }
        // Cancel - ничего не делаем, окно остаётся открытым
    }

    private enum SaveConfirmationResult { Save, DontSave, Cancel }

    private async Task<SaveConfirmationResult> ShowSaveConfirmation()
    {
        var window = new Window
        {
            Title = "Сохранить изменения?",
            Width = 400,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = new SolidColorBrush(Color.Parse("#2D2D30"))
        };
        
        var tcs = new TaskCompletionSource<SaveConfirmationResult>();
        
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 15 };
        
        panel.Children.Add(new TextBlock 
        { 
            Text = "Есть несохранённые изменения.\nСохранить перед закрытием?", 
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.White
        });
        
        var buttonPanel = new StackPanel 
        { 
            Orientation = Avalonia.Layout.Orientation.Horizontal, 
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 10
        };
        
        var saveButton = new Button { Content = "Сохранить", Width = 100 };
        saveButton.Click += (_, _) => { tcs.SetResult(SaveConfirmationResult.Save); window.Close(); };
        
        var dontSaveButton = new Button { Content = "Не сохранять", Width = 100 };
        dontSaveButton.Click += (_, _) => { tcs.SetResult(SaveConfirmationResult.DontSave); window.Close(); };
        
        var cancelButton = new Button { Content = "Отмена", Width = 80 };
        cancelButton.Click += (_, _) => { tcs.SetResult(SaveConfirmationResult.Cancel); window.Close(); };
        
        buttonPanel.Children.Add(saveButton);
        buttonPanel.Children.Add(dontSaveButton);
        buttonPanel.Children.Add(cancelButton);
        panel.Children.Add(buttonPanel);
        
        window.Content = panel;
        await window.ShowDialog(this);
        
        return await tcs.Task;
    }

    private async Task SaveProjectAndClose()
    {
        var file = await this.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить проект",
            SuggestedFileName = "project",
            DefaultExtension = "tdgds",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("TDG Dash Studio Project")
                {
                    Patterns = new[] { "*.tdgds" }
                }
            }
        });
        
        if (file == null) return; // Пользователь отменил сохранение
        
        var savePath = file.Path.LocalPath;
        
        try
        {
            WriteWorkProject();
            
            var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
            var checksum = CalculateProjectChecksum(workDir);
            var checksumPath = Path.Combine(workDir, "checksum.sha256");
            File.WriteAllText(checksumPath, checksum);
            
            if (File.Exists(savePath)) File.Delete(savePath);
            ZipFile.CreateFromDirectory(workDir, savePath);
            File.Delete(checksumPath);
            
            ViewModel.MarkAsClean();
            Close();
        }
        catch (Exception ex)
        {
            ShowMessageBox($"Ошибка сохранения:\n{ex.Message}");
        }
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
        
        if (imagesListBox != null) imagesListBox.ItemsSource = ViewModel.Assets.Images;
        if (colorsListBox != null) colorsListBox.ItemsSource = ViewModel.Assets.Colors;
        if (fontsListBox != null) fontsListBox.ItemsSource = ViewModel.Assets.Fonts;
        
        // Добавляем тестовые цвета (как в оригинальном scr.txt)
        ViewModel.Assets.Colors.Add(new ColorAsset { Name = "White", Hex = "#FFFFFFFF" });
        ViewModel.Assets.Colors.Add(new ColorAsset { Name = "Green", Hex = "#FF19CE3D" });
        ViewModel.Assets.Colors.Add(new ColorAsset { Name = "Red", Hex = "#FFFF0000" });

        ViewModel.Assets.Images.CollectionChanged += (_, _) => 
        {
            ScheduleAutosave();
            UpdateImageAssetComboBox(); // Обновляем ComboBox при изменении библиотеки
        };
        ViewModel.Assets.Colors.CollectionChanged += (_, _) => ScheduleAutosave();
        ViewModel.Assets.Fonts.CollectionChanged += (_, _) => ScheduleAutosave();
    }

    private void PagesListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is int page)
        {
            ViewModel.CurrentPage = page;
            RefreshCanvas(); // Перерисовываем холст с элементами текущей страницы
        }
    }

    private void RefreshCanvas()
    {
        if (ViewModel.SelectedElement != null)
        {
            ViewModel.SelectedElement.PropertyChanged -= SelectedElement_PropertyChanged;
        }

        foreach (var child in EditorCanvas.Children.OfType<Image>()
                          .Where(i => i.Tag is Element).ToList())
        EditorCanvas.Children.Remove(child);
        
        ViewModel.SelectedElement = null;
        _selectedUiElement = null;

        var panel = this.FindControl<Border>("PropertiesPanel");
        if (panel != null) panel.DataContext = null;

        // Показываем только элементы текущей страницы
        var pageElements = ViewModel.Elements.Where(e => e.Page == ViewModel.CurrentPage);
        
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
                // Ассет не найден — красный квадрат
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
        string.IsNullOrEmpty(id) ? null : ViewModel.Assets.Images.FirstOrDefault(a => a.Id == id);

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
        if (ViewModel.Assets.Images.Count == 0)
        {
            ShowMessageBox("Библиотека изображений пуста. Добавьте изображения через библиотеку.");
            return;
        }
        
        // Берём первое изображение из библиотеки (позже будет диалог выбора)
        var imageAsset = ViewModel.Assets.Images[0];
        
        if (!File.Exists(imageAsset.FullPath))
        {
            ShowMessageBox($"Файл не найден: {imageAsset.FullPath}");
            return;
        }

        var bitmap = LoadBitmap(imageAsset.FullPath);
        
        var element = new Element
        {
            Page = ViewModel.CurrentPage,
            Type = "IMAGE",
            Name = $"Image {ViewModel.Elements.Count + 1}",
            X = 100 + (ViewModel.Elements.Count * 20),
            Y = 100 + (ViewModel.Elements.Count * 20),
            Width = bitmap.Size.Width,
            Height = bitmap.Size.Height,
            Rotation = 0,
            ImageAssetId = imageAsset.Id // Связь с ассетом по ID
        };
        
        ViewModel.Elements.Add(element);
        RefreshCanvas();
        
        var uiImg = EditorCanvas.Children.OfType<Control>().LastOrDefault(i => i.Tag == element);
        if (uiImg != null) ViewModel.SelectElement(element);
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
                    ViewModel.SelectElement(element);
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
        ViewModel.ClearSelection();
    }

    /*private void ClearSelection()
    {
        if (ViewModel.SelectedElement != null)
        {
            ViewModel.SelectedElement.PropertyChanged -= SelectedElement_PropertyChanged;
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
    }*/

    private void Canvas_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_isResizing)
        {
            ResizeSelectedElement(e.GetPosition(EditorCanvas));
            return;
        }
        if (_isRotating && ViewModel.SelectedElement != null)
        {
            var mouse = e.GetPosition(EditorCanvas);
            var el = ViewModel.SelectedElement;
            var center = new Point(el.X + el.Width / 2, el.Y + el.Height / 2);

            var currentAngle = Math.Atan2(mouse.Y - center.Y, mouse.X - center.X) * 180.0 / Math.PI;
            var delta = currentAngle - _rotateStartAngle;

            el.Rotation = _rotateElementStartRotation + delta;
            return;
        }
        if (!_isDragging || ViewModel.SelectedElement == null || _selectedUiElement == null) return;

        var pos = e.GetPosition(EditorCanvas);
        double dx = pos.X - _startMousePos.X;
        double dy = pos.Y - _startMousePos.Y;

        ViewModel.SelectedElement.X = _startElementX + (pos.X - _startMousePos.X);
        ViewModel.SelectedElement.Y = _startElementY + (pos.Y - _startMousePos.Y);
        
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
        var pageElements = ViewModel.Elements.Where(e => e.Page == ViewModel.CurrentPage).ToList();
        listBox.ItemsSource = pageElements;
        
        // Если есть выбранный элемент — выделяем его в списке
        if (ViewModel.SelectedElement != null && pageElements.Contains(ViewModel.SelectedElement))
        {
            listBox.SelectedItem = ViewModel.SelectedElement;
        }
    }

    /*private void ElementsListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        var listBox = this.FindControl<ListBox>("ElementsListBox");
        if (listBox == null || listBox.SelectedItem is not Element selectedElement) return;
        
        var uiImg = EditorCanvas.Children.OfType<Image>().FirstOrDefault(i => i.Tag == selectedElement);
        if (uiImg != null)
        {
            ViewModel.SelectElement(selectedElement);
        }
    }
*/
    private void MoveElementUp_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedElement == null) return;
        
        int index = ViewModel.Elements.IndexOf(ViewModel.SelectedElement);
        if (index > 0)
        {
            ViewModel.Elements.Move(index, index - 1);
            RefreshCanvas();
            RefreshElementsList();
        }
    }

    private void MoveElementDown_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedElement == null) return;
        
        int index = ViewModel.Elements.IndexOf(ViewModel.SelectedElement);
        if (index < ViewModel.Elements.Count - 1)
        {
            ViewModel.Elements.Move(index, index + 1);
            RefreshCanvas();
            RefreshElementsList();
        }
    }

    private void DeleteElement_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedElement == null) return;
        
        //SelectedElement.PropertyChanged -= Element_PropertyChanged; // Отписываемся
        ViewModel.Elements.Remove(ViewModel.SelectedElement);
        ViewModel.SelectedElement = null;
        _selectedUiElement = null;
        
        RefreshCanvas();
        RefreshElementsList();
    }

    private void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        // Игнорируем, если фокус в TextBox (пользователь печатает)
        if (FocusManager?.GetFocusedElement() is TextBox) return;
        
        if (e.Key == Key.Delete && ViewModel.SelectedElement != null)
        {
            DeleteElement_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && ViewModel.SelectedElement != null)
        {
            ViewModel.ClearSelection();
            e.Handled = true;
        }
    }

    /*private void SelectElement(Element element, Control uiElement)
    {
        if (ViewModel.SelectedElement != null)
        {
            ViewModel.SelectedElement.PropertyChanged -= SelectedElement_PropertyChanged;
        }

        ViewModel.SelectedElement = element;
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
    }*/

    private void UpdateImageAssetComboBox()
    {
        var comboBox = this.FindControl<ComboBox>("ImageAssetComboBox");
        if (comboBox == null) return;
        
        // Заполняем список ассетов
        comboBox.ItemsSource = ViewModel.Assets.Images;
        
        // Выбираем текущий ассет элемента
        if (ViewModel.SelectedElement != null && !string.IsNullOrEmpty(ViewModel.SelectedElement.ImageAssetId))
        {
            var currentAsset = ViewModel.Assets.Images.FirstOrDefault(a => a.Id == ViewModel.SelectedElement.ImageAssetId);
            comboBox.SelectedItem = currentAsset;
        }
        else
        {
            comboBox.SelectedItem = null;
        }
    }

    private void SelectedElement_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Обновляем рамку при любом изменении свойств элемента
        UpdateSelectionFrame();
        ViewModel.MarkAsDirty(); // Помечаем как изменённый
    }

    private void UpdateSelectionFrame()
    {
        if (_selectionFrame == null || ViewModel.SelectedElement == null) return;
        
        _selectionFrame.UpdatePosition(
            ViewModel.SelectedElement.X,
            ViewModel.SelectedElement.Y,
            ViewModel.SelectedElement.Width,
            ViewModel.SelectedElement.Height,
            ViewModel.SelectedElement.Rotation
        );
    }

    // Сохранение
    private async void SaveProject_Click(object? sender, RoutedEventArgs e)
    {
        var file = await this.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить проект",
            SuggestedFileName = "project",
            DefaultExtension = "tdgds",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("TDG Dash Studio Project")
                {
                    Patterns = new[] { "*.tdgds" }
                }
            }
        });
        
        if (file == null) return;
        
        var savePath = file.Path.LocalPath;
        
        try
        {
            // Резервная копия: если файл уже существует, переименовываем в .bak
            if (File.Exists(savePath))
            {
                var backupPath = savePath + ".bak";
                
                // Если бэкап уже существует — удаляем старый
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }
                
                // Переименовываем текущий файл в бэкап
                File.Move(savePath, backupPath);
            }

            // Сначала записываем актуальный project.json в _work/
            WriteWorkProject();
            
            var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
            
            // Вычисляем и сохраняем контрольную сумму
            var checksum = CalculateProjectChecksum(workDir);
            var checksumPath = Path.Combine(workDir, "checksum.sha256");
            File.WriteAllText(checksumPath, checksum);

            // Если файл уже существует — удаляем (ZipFile не перезаписывает)
            if (File.Exists(savePath)) File.Delete(savePath);
            
            // Создаём ZIP-архив из содержимого _work/
            ZipFile.CreateFromDirectory(workDir, savePath);

            File.Delete(checksumPath);
            
            ViewModel.MarkAsClean();
            ShowMessageBox($"Проект сохранён:\n{savePath}");
        }
        catch (Exception ex)
        {
            ShowMessageBox($"Ошибка сохранения:\n{ex.Message}");
        }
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
        if (ViewModel.SelectedElement == null) return;

        var el = ViewModel.SelectedElement;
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
        var el = ViewModel.SelectedElement;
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
        if (ViewModel.SelectedElement == null) return;

        var el = ViewModel.SelectedElement;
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
            
            ViewModel.Assets.Images.Add(new ImageAsset
            {
                FileName = fileName,
                RelativePath = relativePath
            });
        }
    }

    private void AddColorAsset_Click(object? sender, RoutedEventArgs e)
    {
        // Пока добавляем фиксированный цвет — потом сделаем диалог выбора
        ViewModel.Assets.Colors.Add(new ColorAsset
        {
            Name = $"Color {ViewModel.Assets.Colors.Count + 1}",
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
        
        ViewModel.Assets.Fonts.Add(new FontAsset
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
            var doc = BuildProjectDocument();
            var json = JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AUTOSAVE ERROR] {ex.Message}");
        }
    }

    private ProjectDocument BuildProjectDocument()
    {
        var pagesWithContent = ViewModel.Elements
            .GroupBy(el => el.Page).OrderBy(g => g.Key).Select(g => g.Key).ToList();
        
        return new ProjectDocument
        {
            Metadata = new ProjectMetadata
            {
                Format = "TDG_DASH_STUDIO_PROJECT",
                Version = "1.0",
                App = "TDG Dash Studio",
                CreatedAt = _createdAt.ToString("o"),
                ModifiedAt = DateTime.Now.ToString("o"),
                TotalPages = 10
            },
            Canvas = new CanvasSettings
            {
                Width = 1024,
                Height = 600
            },
            Pages = pagesWithContent,
            Assets = new ProjectAssets
            {
                Images = ViewModel.Assets.Images,
                Colors = ViewModel.Assets.Colors,
                Fonts = ViewModel.Assets.Fonts
            },
            Elements = ViewModel.Elements.ToList()
        };
    }

    public bool IsAssetUsed(string assetId)
    {
        if (string.IsNullOrEmpty(assetId)) return false;
        return ViewModel.Elements.Any(e => 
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
        
        var asset = ViewModel.Assets.Images.FirstOrDefault(a => a.Id == assetId);
        if (asset != null)
        {
            // 1. Удаляем физический файл из _work/
            if (File.Exists(asset.FullPath))
            {
                try { File.Delete(asset.FullPath); }
                catch { /* Игнорируем ошибки удаления файла, если он вдруг залочен */ }
            }
            
            // 2. Удаляем из коллекции (это автоматически обновит UI и запустит автосейв)
            ViewModel.Assets.Images.Remove(asset);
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
        
        var asset = ViewModel.Assets.Fonts.FirstOrDefault(a => a.Id == assetId);
        if (asset != null)
        {
            if (File.Exists(asset.FullPath)) File.Delete(asset.FullPath);
            ViewModel.Assets.Fonts.Remove(asset);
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
        
        var asset = ViewModel.Assets.Colors.FirstOrDefault(a => a.Id == assetId);
        if (asset != null)
        {
            // Цвета не имеют физического файла, просто удаляем из коллекции
            ViewModel.Assets.Colors.Remove(asset);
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
        if (ViewModel.SelectedElement == null) return;
        if (comboBox.SelectedItem is not ImageAsset selectedAsset) return;
        
        ViewModel.SelectedElement.ImageAssetId = selectedAsset.Id;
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
        if (ViewModel.SelectedElement == null) return;
        if (string.IsNullOrEmpty(ViewModel.SelectedElement.ImageAssetId)) return;
        
        var asset = ViewModel.Assets.Images.FirstOrDefault(a => a.Id == ViewModel.SelectedElement.ImageAssetId);
        if (asset == null || !File.Exists(asset.FullPath)) return;
        
        try
        {
            using var bitmap = new Bitmap(new MemoryStream(File.ReadAllBytes(asset.FullPath)));
            ViewModel.SelectedElement.Width = bitmap.Size.Width;
            ViewModel.SelectedElement.Height = bitmap.Size.Height;
            ScheduleAutosave();
        }
        catch { }
    }

    private async void RemoveUnusedImages_Click(object? sender, RoutedEventArgs e)
    {
        var unused = ViewModel.Assets.Images.Where(a => !ViewModel.Elements.Any(el => el.ImageAssetId == a.Id)).ToList();
        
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
            ViewModel.Assets.Images.Remove(asset);
        }
        
        ScheduleAutosave();
    }

    private async void RemoveUnusedColors_Click(object? sender, RoutedEventArgs e)
    {
        var unused = ViewModel.Assets.Colors.Where(a => !ViewModel.Elements.Any(el => el.ColorAssetId == a.Id)).ToList();
        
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
            ViewModel.Assets.Colors.Remove(asset);
        }
        
        ScheduleAutosave();
    }

    private async void RemoveUnusedFonts_Click(object? sender, RoutedEventArgs e)
    {
        var unused = ViewModel.Assets.Fonts.Where(a => !ViewModel.Elements.Any(el => el.FontAssetId == a.Id)).ToList();
        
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
            ViewModel.Assets.Fonts.Remove(asset);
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

    private async void NewProject_Click(object? sender, RoutedEventArgs e)
    {
        // Подтверждение, если есть элементы
        if (ViewModel.Elements.Count > 0 || ViewModel.Assets.Images.Count > 0 || ViewModel.Assets.Colors.Count > 0 || ViewModel.Assets.Fonts.Count > 0)
        {
            var confirm = await ShowConfirm("Создать новый проект?\nВсе несохранённые изменения будут потеряны.");
            if (!confirm) return;
        }
        
        // 1. Очистка модели в памяти
        ViewModel.Elements.Clear();
        ViewModel.Assets.Images.Clear();
        ViewModel.Assets.Colors.Clear();
        ViewModel.Assets.Fonts.Clear();
        
        // 2. Очистка _work/
        var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
        
        try
        {
            if (Directory.Exists(workDir))
            {
                Directory.Delete(workDir, recursive: true);
            }
            
            // 3. Создание структуры заново
            InitializeWorkDirectory();
        }
        catch (Exception ex)
        {
            ShowMessageBox($"Ошибка при очистке рабочей папки:\n{ex.Message}");
            return;
        }
        
        // 4. Обновление UI
        ViewModel.SelectedElement = null;
        _selectedUiElement = null;
        _selectionFrame?.Hide();
        
        var propertiesPanel = this.FindControl<Border>("PropertiesPanel");
        if (propertiesPanel != null) propertiesPanel.DataContext = null;
        
        RefreshCanvas();
        RefreshElementsList();
        
        // 5. Создание пустого project.json
        WriteWorkProject();
        
        ViewModel.MarkAsClean();
        ShowMessageBox("Новый проект создан");
    }

    private async void OpenProject_Click(object? sender, RoutedEventArgs e)
    {
        // Подтверждение, если есть несохранённые изменения
        if (ViewModel.Elements.Count > 0 || ViewModel.Assets.Images.Count > 0)
        {
            var confirm = await ShowConfirm("Открыть проект?\nВсе несохранённые изменения будут потеряны.");
            if (!confirm) return;
        }
        
        var file = await this.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Открыть проект",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("TDG Dash Studio Project")
                {
                    Patterns = new[] { "*.tdgds" }
                }
            }
        });
        
        if (file == null || file.Count == 0) return;
        
        var openPath = file[0].Path.LocalPath;
        LoadProjectFromTdgds(openPath);
    }

    private void LoadProjectFromTdgds(string tdgdsPath)
    {
        var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
        var warnings = new List<string>();
        
        try
        {
            // 1. Очистка _work/
            if (Directory.Exists(workDir))
            {
                Directory.Delete(workDir, recursive: true);
            }
            
            // 2. Распаковка ZIP в _work/
            ZipFile.ExtractToDirectory(tdgdsPath, workDir);

            VerifyChecksum(workDir, warnings, Path.GetFileName(tdgdsPath));
            
            // 3. Проверка наличия project.json
            var jsonPath = Path.Combine(workDir, "project.json");
            if (!File.Exists(jsonPath))
            {
                throw new Exception("Файл project.json не найден в архиве");
            }
            
            // 4. Чтение и парсинг JSON
            var json = File.ReadAllText(jsonPath);
            var doc = JsonSerializer.Deserialize<ProjectDocument>(json);
            
            if (doc == null)
            {
                throw new Exception("Не удалось прочитать проект из архива");
            }
            
            // 5. Загрузка с мягкой валидацией
            LoadProjectFromDocument(doc, Path.GetFileName(tdgdsPath), warnings);
        }
        catch (Exception ex)
        {
            ShowMessageBox($"Ошибка открытия проекта:\n{ex.Message}");
        }
    }

    private void LoadProjectFromWorkDirectory()
    {
        var workDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_work");
        var jsonPath = Path.Combine(workDir, "project.json");
        //var warnings = new List<string>();
        
        if (!File.Exists(jsonPath))
        {
            // Нет проекта в _work/ — просто создаём пустой project.json
            WriteWorkProject();
            return;
        }
        
        try
        {
            //VerifyChecksum(workDir, warnings, "рабочая папка");

            var json = File.ReadAllText(jsonPath);
            var doc = JsonSerializer.Deserialize<ProjectDocument>(json);
            
            if (doc == null)
            {
                ShowMessageBox("⚠️ Не удалось прочитать проект из рабочей папки.\nСоздан новый пустой проект.");
                WriteWorkProject();
                return;
            }
            
            LoadProjectFromDocument(doc, "рабочая папка", new List<string>());
        }
        catch (Exception ex)
        {
            ShowMessageBox($"⚠️ Ошибка при автозагрузке проекта:\n{ex.Message}\n\nСоздан новый пустой проект.");
            WriteWorkProject();
        }
    }

    private void LoadProjectFromDocument(ProjectDocument doc, string sourceName, List<string> existingWarnings)
    {
        var warnings = existingWarnings ?? new List<string>();
        
        // 1. Валидация метаданных (мягкая)
        if (doc.Metadata == null)
        {
            warnings.Add("• Отсутствуют метаданные проекта");
        }
        else
        {
            if (doc.Metadata.Format != "TDG_DASH_STUDIO_PROJECT")
            {
                warnings.Add($"• Неизвестный формат файла: {doc.Metadata.Format}");
            }
            
            if (doc.Metadata.Version != "1.0")
            {
                warnings.Add($"• Версия формата {doc.Metadata.Version} может не поддерживаться полностью");
            }
        }
        
        // 2. Очистка текущей модели
        ViewModel.Elements.Clear();
        ViewModel.Assets.Images.Clear();
        ViewModel.Assets.Colors.Clear();
        ViewModel.Assets.Fonts.Clear();
        
        // 3. Загрузка ассетов с проверкой файлов
        if (doc.Assets != null)
        {
            if (doc.Assets.Images != null)
            {
                foreach (var img in doc.Assets.Images)
                {
                    if (!File.Exists(img.FullPath))
                    {
                        warnings.Add($"• Отсутствует файл изображения: {img.FileName}");
                    }
                    ViewModel.Assets.Images.Add(img);
                }
            }
            
            if (doc.Assets.Colors != null)
            {
                foreach (var col in doc.Assets.Colors)
                {
                    ViewModel.Assets.Colors.Add(col);
                }
            }
            
            if (doc.Assets.Fonts != null)
            {
                foreach (var fnt in doc.Assets.Fonts)
                {
                    if (!File.Exists(fnt.FullPath))
                    {
                        warnings.Add($"• Отсутствует файл шрифта: {fnt.FileName}");
                    }
                    ViewModel.Assets.Fonts.Add(fnt);
                }
            }
        }
        else
        {
            warnings.Add("• Секция ассетов отсутствует в проекте");
        }
        
        // 4. Загрузка элементов
        if (doc.Elements != null)
        {
            foreach (var elem in doc.Elements)
            {
                // Проверяем ссылки на ассеты
                if (!string.IsNullOrEmpty(elem.ImageAssetId) && 
                    !ViewModel.Assets.Images.Any(a => a.Id == elem.ImageAssetId))
                {
                    warnings.Add($"• Элемент '{elem.Name}' ссылается на отсутствующее изображение");
                }
                
                if (!string.IsNullOrEmpty(elem.FontAssetId) && 
                    !ViewModel.Assets.Fonts.Any(a => a.Id == elem.FontAssetId))
                {
                    warnings.Add($"• Элемент '{elem.Name}' ссылается на отсутствующий шрифт");
                }
                
                if (!string.IsNullOrEmpty(elem.ColorAssetId) && 
                    !ViewModel.Assets.Colors.Any(a => a.Id == elem.ColorAssetId))
                {
                    warnings.Add($"• Элемент '{elem.Name}' ссылается на отсутствующий цвет");
                }
                
                ViewModel.Elements.Add(elem);
            }
        }
        else
        {
            warnings.Add("• Секция элементов отсутствует в проекте");
        }
        
        // 5. Обновление UI
        ViewModel.SelectedElement = null;
        _selectedUiElement = null;
        _selectionFrame?.Hide();
        
        var propertiesPanel = this.FindControl<Border>("PropertiesPanel");
        if (propertiesPanel != null) propertiesPanel.DataContext = null;
        
        RefreshCanvas();
        RefreshElementsList();
        
        ViewModel.MarkAsClean();
        // 6. Показываем все предупреждения одним диалогом
        if (warnings.Count > 0)
        {
            var message = $"⚠️ Предупреждения при загрузке из {sourceName}:\n\n" + 
                        string.Join("\n", warnings);
            ShowMessageBox(message);
        }
    }

    private string CalculateProjectChecksum(string workDir)
    {
        using var sha256 = SHA256.Create();
        var filesToHash = new List<string>();
        
        var jsonPath = Path.Combine(workDir, "project.json");
        if (File.Exists(jsonPath))
        {
            filesToHash.Add(jsonPath);
        }
        
        var assetsDir = Path.Combine(workDir, "assets");
        if (Directory.Exists(assetsDir))
        {
            // Собираем все файлы ассетов
            filesToHash.AddRange(Directory.GetFiles(assetsDir, "*.*", SearchOption.AllDirectories));
        }
        
        // Сортируем пути, чтобы порядок файлов в ZIP не влиял на хэш
        filesToHash.Sort(StringComparer.OrdinalIgnoreCase);
        
        foreach (var file in filesToHash)
        {
            var bytes = File.ReadAllBytes(file);
            sha256.TransformBlock(bytes, 0, bytes.Length, null, 0);
        }
        
        // Завершаем хэширование
        sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        
        // Преобразуем в hex-строку
        return BitConverter.ToString(sha256.Hash).Replace("-", "").ToLowerInvariant();
    }

    private void VerifyChecksum(string workDir, List<string> warnings, string sourceName)
    {
        var checksumFile = Path.Combine(workDir, "checksum.sha256");
        
        if (!File.Exists(checksumFile))
        {
            warnings.Add($"⚠️ Контрольная сумма отсутствует! Файл '{sourceName}' может быть повреждён.");
            return; 
        }
        
        try
        {
            var expectedChecksum = File.ReadAllText(checksumFile).Trim();
            var actualChecksum = CalculateProjectChecksum(workDir);
            
            if (expectedChecksum != actualChecksum)
            {
                warnings.Add($"⚠️ Контрольная сумма не совпадает! Файл '{sourceName}' мог быть повреждён или изменён вручную.");
            }
        }
        catch
        {
            warnings.Add("⚠️ Не удалось прочитать или проверить контрольную сумму.");
        }
    }
}