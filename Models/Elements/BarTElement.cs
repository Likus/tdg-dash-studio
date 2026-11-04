// ============================================================================
// BarTElement.cs
// ============================================================================
// Горизонтальный или вертикальный бар с изображением.
// 
// Автор: Likus
// 04.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Бар BAR_T.
    /// </summary>
    public sealed class BarTElement : Element, IRangeInput
    {
        private string _imageAssetId = "";
        private BarOrientation _orientation = BarOrientation.Horizontal;
        private string _colorAssetId = "";
        private bool _reColor = true;
        private double _firstInput;
        private double _lastInput = 100;
        private string _input = "";

        /// <inheritdoc />
        public override ElementType Type => ElementType.BarT;

        /// <summary>
        /// Стабильный ID изображения.
        /// </summary>
        public string ImageAssetId
        {
            get => _imageAssetId;
            set => SetProperty(ref _imageAssetId, value);
        }

        /// <summary>
        /// Ориентация бара.
        /// </summary>
        public BarOrientation Orientation
        {
            get => _orientation;
            set => SetProperty(ref _orientation, value);
        }

        /// <summary>
        /// Стабильный ID цвета тонировки.
        /// </summary>
        public string ColorAssetId
        {
            get => _colorAssetId;
            set => SetProperty(ref _colorAssetId, value);
        }

        /// <summary>
        /// Применять ли тонировку изображения.
        /// </summary>
        public bool ReColor
        {
            get => _reColor;
            set => SetProperty(ref _reColor, value);
        }

        /// <inheritdoc />
        public double FirstInput
        {
            get => _firstInput;
            set => SetProperty(ref _firstInput, value);
        }

        /// <inheritdoc />
        public double LastInput
        {
            get => _lastInput;
            set => SetProperty(ref _lastInput, value);
        }

        /// <inheritdoc />
        public string Input
        {
            get => _input;
            set => SetProperty(ref _input, value);
        }
    }
}
