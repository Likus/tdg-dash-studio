// ============================================================================
// Element.cs
// ============================================================================
// Базовая модель элемента на холсте.
// Реализует INotifyPropertyChanged для двустороннего Binding в MVVM.
// 
// Автор: Likus
// 20.10.2026
// ============================================================================

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace tdg_dash_studio.Models
{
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

        /// <summary>
        /// Стабильный уникальный идентификатор элемента (без дефисов).
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        /// <summary>
        /// Тип элемента (IMAGE, TEXT, RECTANGLE, ARROW, BAR, DIGT и т.д.).
        /// Определяет, какие специфичные свойства и ассеты используются.
        /// </summary>
        public string Type { get; set; } = "IMAGE"; // IMAGE, TEXT, RECTANGLE, ARROW, BAR, DIGT, etc.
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
        /// Текстовое содержимое (используется для типов TEXT, DIGT).
        /// </summary>
        public string Text { get; set; } = ""; // Для TEXT
        /// <summary>
        /// Стабильный ID изображения из библиотеки (пустая строка = не используется).
        /// </summary>
        public string ImageAssetId { get; set; } = ""; // ID ассета из библиотеки
        /// <summary>
        /// Стабильный ID шрифта из библиотеки (для TEXT, DIGT).
        /// </summary>
        public string FontAssetId { get; set; } = "";    // Для TEXT, DIGT
        /// <summary>
        /// Стабильный ID цвета из библиотеки.
        /// </summary>
        public string ColorAssetId { get; set; } = "";
    }
}