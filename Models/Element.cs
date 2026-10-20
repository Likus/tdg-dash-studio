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
    public class Element : INotifyPropertyChanged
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
            set 
            { 
                if (_name != value) 
                { 
                    _name = value; 
                    OnPropertyChanged(); 
                } 
            } 
        }
        /// <summary>
        /// Координата X левого верхнего угла элемента относительно холста.
        /// </summary>
        public double X
        { 
            get => _x; 
            set { if (_x != value) { _x = value; OnPropertyChanged(); } } 
        }
        /// <summary>
        /// Координата Y левого верхнего угла элемента относительно холста.
        /// </summary>
        public double Y 
        { 
            get => _y; 
            set { if (_y != value) { _y = value; OnPropertyChanged(); } } 
        }
        /// <summary>
        /// Ширина элемента в пикселях.
        /// </summary>
        public double Width 
        { 
            get => _width; 
            set { if (_width != value) { _width = value; OnPropertyChanged(); } } 
        }
        /// <summary>
        /// Высота элемента в пикселях.
        /// </summary>
        public double Height 
        { 
            get => _height; 
            set { if (_height != value) { _height = value; OnPropertyChanged(); } } 
        }
        /// <summary>
        /// Угол поворота элемента в градусах (по часовой стрелке).
        /// </summary>
        public double Rotation 
        { 
            get => _rotation; 
            set { if (_rotation != value) { _rotation = value; OnPropertyChanged(); } } 
        }
        /// <summary>
        /// Флаг видимости элемента на холсте.
        /// </summary>
        public bool Visible 
        { 
            get => _visible; 
            set { if (_visible != value) { _visible = value; OnPropertyChanged(); } } 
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

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}