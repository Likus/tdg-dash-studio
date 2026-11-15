// ============================================================================
// PictogramElement.cs
// ============================================================================
// Изображение с перекраской цветом палитры.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Пиктограмма: изображение с цветом тонировки.
    /// </summary>
    public sealed class PictogramElement : Element, IRotatable, IImageAssetElement, IColorAssetElement
    {
        private string _imageAssetId = "";
        private string _colorAssetId = "";
        private double _rotation;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Pictogram;

        /// <summary>
        /// Стабильный ID изображения из библиотеки.
        /// </summary>
        public string ImageAssetId
        {
            get => _imageAssetId;
            set => SetProperty(ref _imageAssetId, value);
        }

        /// <summary>
        /// Стабильный ID цвета перекраски.
        /// </summary>
        public string ColorAssetId
        {
            get => _colorAssetId;
            set => SetProperty(ref _colorAssetId, value);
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
