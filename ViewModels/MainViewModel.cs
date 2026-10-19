using System.ComponentModel;
using System.Collections.Specialized;
using System.Collections.ObjectModel;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        public MainViewModel()
        {
            // Подписываемся на изменения коллекций, чтобы помечать проект как изменённый
            Elements.CollectionChanged += Collection_Changed;
            Assets.Images.CollectionChanged += Collection_Changed;
            Assets.Colors.CollectionChanged += Collection_Changed;
            Assets.Fonts.CollectionChanged += Collection_Changed;
        }

        private void Collection_Changed(object? sender, NotifyCollectionChangedEventArgs e)
        {
            MarkAsDirty();
        }

        private ObservableCollection<Element> _elements = new();
        public ObservableCollection<Element> Elements
        {
            get => _elements;
            set => SetProperty(ref _elements, value);
        }

        private ProjectAssets _assets = new ProjectAssets
        {
            Images = new ObservableCollection<ImageAsset>(),
            Colors = new ObservableCollection<ColorAsset>(),
            Fonts = new ObservableCollection<FontAsset>()
        };
        public ProjectAssets Assets
        {
            get => _assets;
            set => SetProperty(ref _assets, value);
        }
    
        private int _currentPage = 1;
        public int CurrentPage
        {
            get => _currentPage;
            set
            {
                if (SetProperty(ref _currentPage, value))
                {
                    SelectedElement = null;
                }
            }
        }
    
        private Element? _selectedElement;
        public Element? SelectedElement
        {
            get => _selectedElement;
            set
            {
                if (_selectedElement != value)
                {
                    // Отписываемся от старого элемента
                    if (_selectedElement != null)
                    {
                        _selectedElement.PropertyChanged -= Element_PropertyChanged;
                    }

                    _selectedElement = value;

                    // Подписываемся на новый элемент
                    if (_selectedElement != null)
                    {
                        _selectedElement.PropertyChanged += Element_PropertyChanged;
                    }

                    OnPropertyChanged();
                }
            }
        }
    
        private bool _isDirty;
        public bool IsDirty
        {
            get => _isDirty;
            set
            {
                if (SetProperty(ref _isDirty, value))
                {
                    // При изменении флага IsDirty уведомляем, что изменился и заголовок
                    OnPropertyChanged(nameof(WindowTitle));
                }
            }
        }

        public string WindowTitle => IsDirty ? "TDG Dash Studio *" : "TDG Dash Studio";

        private void Element_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // Любое изменение свойства выделенного элемента помечает проект как изменённый
            MarkAsDirty();
        }

        public void SelectElement(Element? element) => SelectedElement = element;
        public void ClearSelection() => SelectedElement = null;
        public void SwitchPage(int page) => CurrentPage = page;
    
        public void MarkAsDirty()
        {
            if (!_isDirty)
            {
                IsDirty = true;
            }
        }
        public void MarkAsClean()
        {
            if (_isDirty)
            {
                IsDirty = false;
            }
        }
    }
}