// ============================================================================
// Element.cs
// ============================================================================
// Базовая модель элемента на холсте.
// Реализует INotifyPropertyChanged для двустороннего Binding в MVVM.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Режимы заливки для прямоугольников.
    /// </summary>
    public enum RectangleFillMode
    {
        Solid,              // Сплошной цвет
        VerticalGradient,   // Вертикальный градиент
        HorizontalGradient  // Горизонтальный градиент
    }

    /// <summary>
    /// Представляет визуальный элемент на холсте редактора.
    /// </summary>
    public class Element : ObservableObject
    {
        private string _name = "Element";
        private double _x;
        private double _y;
        private double _width = 100;
        private double _height = 100;
        private double _rotation;
        private bool _visible = true;
        private ElementType _type = ElementType.Rectangle;
        
        // Поля для заливки (добавлены)
        private RectangleFillMode _fillMode = RectangleFillMode.Solid;
        private string _colorAssetId = "";
        private string _secondaryColorAssetId = "";

        /// <summary>
        /// Стабильный уникальный идентификатор элемента (без дефисов).
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Тип элемента.
        /// </summary>
        public ElementType Type
        {
            get => _type;
            set => SetProperty(ref _type, value);
        }

        /// <summary>
        /// Номер страницы, к которой привязан элемент (1-10).
        /// </summary>
        public int Page { get; set; } = 1;

        /// <summary>
        /// Отображаемое имя элемента в списке и на холсте.
        /// </summary>
        public string Name 
        { 
            get => _name; 
            set => SetProperty(ref _name, value); 
        }

        /// <summary>
        /// Координата X левого верхнего угла элемента относительно холста.
        /// </summary>
        public double X
        { 
            get => _x; 
            set => SetProperty(ref _x, value); 
        }

        /// <summary>
        /// Координата Y левого верхнего угла элемента относительно холста.
        /// </summary>
        public double Y 
        { 
            get => _y; 
            set => SetProperty(ref _y, value); 
        }

        /// <summary>
        /// Ширина элемента в пикселях.
        /// </summary>
        public double Width 
        { 
            get => _width; 
            set => SetProperty(ref _width, value); 
        }

        /// <summary>
        /// Высота элемента в пикселях.
        /// </summary>
        public double Height 
        { 
            get => _height; 
            set => SetProperty(ref _height, value); 
        }

        /// <summary>
        /// Угол поворота элемента в градусах (по часовой стрелке).
        /// </summary>
        public double Rotation 
        { 
            get => _rotation; 
            set => SetProperty(ref _rotation, value); 
        }

        /// <summary>
        /// Флаг видимости элемента на холсте.
        /// </summary>
        public bool Visible 
        { 
            get => _visible; 
            set => SetProperty(ref _visible, value); 
        }

        /// <summary>
        /// Текстовое содержимое (используется для типов TEXT, DIGIT).
        /// </summary>
        public string Text { get; set; } = ""; 

        /// <summary>
        /// Стабильный ID изображения из библиотеки (пустая строка = не используется).
        /// </summary>
        public string ImageAssetId { get; set; } = ""; 

        /// <summary>
        /// Стабильный ID шрифта из библиотеки (для TEXT, DIGIT).
        /// </summary>
        public string FontAssetId { get; set; } = "";    

        /// <summary>
        /// Стабильный ID основного цвета из библиотеки (для заливки прямоугольника или цвета текста).
        /// Изменено на SetProperty для корректного уведомления UI и отслеживания IsDirty.
        /// </summary>
        public string ColorAssetId 
        { 
            get => _colorAssetId; 
            set => SetProperty(ref _colorAssetId, value); 
        }

        /// <summary>
        /// Режим заливки (актуально для типа Rectangle).
        /// </summary>
        public RectangleFillMode FillMode 
        { 
            get => _fillMode; 
            set => SetProperty(ref _fillMode, value); 
        }

        /// <summary>
        /// Стабильный ID вторичного цвета из библиотеки (для градиентной заливки прямоугольника).
        /// </summary>
        public string SecondaryColorAssetId 
        { 
            get => _secondaryColorAssetId; 
            set => SetProperty(ref _secondaryColorAssetId, value); 
        }
    }
}