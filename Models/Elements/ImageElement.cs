// ============================================================================
// ImageElement.cs
// ============================================================================
// Статичное изображение без тонировки.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Изображение в нативном размере.
    /// </summary>
    public sealed class ImageElement : Element, IRotatable, IImageAssetElement
    {
        private string _imageAssetId = "";
        private double _rotation;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Image;

        /// <summary>
        /// Стабильный ID изображения из библиотеки.
        /// </summary>
        public string ImageAssetId
        {
            get => _imageAssetId;
            set => SetProperty(ref _imageAssetId, value);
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
