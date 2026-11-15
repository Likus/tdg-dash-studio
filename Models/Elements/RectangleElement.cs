// ============================================================================
// RectangleElement.cs
// ============================================================================
// Прямоугольник: заливка, два цвета и поворот.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Прямоугольный элемент с заливкой.
    /// </summary>
    public sealed class RectangleElement : Element, IRotatable
    {
        private RectangleFillMode _fillMode = RectangleFillMode.Solid;
        private string _colorAssetId = "";
        private string _secondaryColorAssetId = "";
        private double _rotation;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Rectangle;

        /// <summary>
        /// Режим заливки.
        /// </summary>
        public RectangleFillMode FillMode
        {
            get => _fillMode;
            set => SetProperty(ref _fillMode, value);
        }

        /// <summary>
        /// Стабильный ID основного цвета из библиотеки.
        /// </summary>
        public string ColorAssetId
        {
            get => _colorAssetId;
            set => SetProperty(ref _colorAssetId, value);
        }

        /// <summary>
        /// Стабильный ID вторичного цвета для градиента.
        /// </summary>
        public string SecondaryColorAssetId
        {
            get => _secondaryColorAssetId;
            set => SetProperty(ref _secondaryColorAssetId, value);
        }

        /// <summary>
        /// Угол поворота в градусах (по часовой стрелке).
        /// </summary>
        public double Rotation
        {
            get => _rotation;
            set => SetProperty(ref _rotation, RoundPixel(value));
        }
    }
}
