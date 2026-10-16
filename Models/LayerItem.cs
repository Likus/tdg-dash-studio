using System;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models
{
    public class Element
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Type { get; set; } = "IMAGE"; // IMAGE, TEXT, RECTANGLE, ARROW, BAR, DIGT, etc.
        
        public int Page { get; set; } = 1;
        // Общие свойства для всех типов
        public double X { get; set; }
        public double Y { get; set; }
        public double Rotation { get; set; }
        public double Scale { get; set; } = 1.0;
        public double Opacity { get; set; } = 1.0;
        public bool Visible { get; set; } = true;
        public string Name { get; set; } = "Layer"; // Имя слоя для UI
        
        // Специфичные свойства (используются в зависимости от Type)
        public int AssetIndex { get; set; } = -1; // Для IMAGE, ARROW
        public string Text { get; set; } = ""; // Для TEXT
        public int FontIndex { get; set; } = -1; // Для TEXT, DIGT
        public int ColorIndex { get; set; } = -1; // Для TEXT, RECTANGLE
        public double Width { get; set; } = 100; // Для RECTANGLE, BAR
        public double Height { get; set; } = 100; // Для RECTANGLE, BAR
        
        // Временное поле для UI, не сохраняется в JSON
        [JsonIgnore] 
        public string ImagePath { get; set; } = ""; 
    }
}