using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models
{
    public class Element : INotifyPropertyChanged
    {
        private string _name = "Element";
        private double _x;
        private double _y;
        private double _width = 100;
        private double _height = 100;
        private double _rotation;
        //private double _scale = 1.0;

        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Type { get; set; } = "IMAGE"; // IMAGE, TEXT, RECTANGLE, ARROW, BAR, DIGT, etc.
        public int Page { get; set; } = 1;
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

        // Общие свойства для всех типов
        public double X
        { 
            get => _x; 
            set { if (_x != value) { _x = value; OnPropertyChanged(); } } 
        }
        public double Y 
        { 
            get => _y; 
            set { if (_y != value) { _y = value; OnPropertyChanged(); } } 
        }
        public double Width 
        { 
            get => _width; 
            set { if (_width != value) { _width = value; OnPropertyChanged(); } } 
        }
        public double Height 
        { 
            get => _height; 
            set { if (_height != value) { _height = value; OnPropertyChanged(); } } 
        }
        public double Rotation 
        { 
            get => _rotation; 
            set { if (_rotation != value) { _rotation = value; OnPropertyChanged(); } } 
        }
        //public double Scale 
        //{ 
        //   get => _scale; 
        //   set { if (_scale != value) { _scale = value; OnPropertyChanged(); } } 
        //}
        public double Opacity { get; set; } = 1.0;
        public bool Visible { get; set; } = true;
        
        // Специфичные свойства (используются в зависимости от Type)
        public int AssetIndex { get; set; } = -1; // Для IMAGE, ARROW
        public string Text { get; set; } = ""; // Для TEXT
        public int FontIndex { get; set; } = -1; // Для TEXT, DIGT
        public int ColorIndex { get; set; } = -1; // Для TEXT, RECTANGLE
        public string ImageAssetId { get; set; } = ""; // ID ассета из библиотеки

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}