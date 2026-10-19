using System.Collections.ObjectModel;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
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
                    // Отписываемся от старого элемента (если нужно будет для IsDirty)
                    // todo Пока оставляем подписку на все элементы через CollectionChanged в MainWindow
                    
                    _selectedElement = value;
                    OnPropertyChanged();
                }
            }
        }
    
    
        public void SelectElement(Element? element)
        {
            SelectedElement = element;
        }
        public void ClearSelection()
        {
            SelectedElement = null;
        }
        public void SwitchPage(int page)
        {
            CurrentPage = page;
        }
    }
}