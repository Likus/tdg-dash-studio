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

        // Коллекция ассетов с инициализацией через ObservableCollection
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
    }
}