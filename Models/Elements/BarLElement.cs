// ============================================================================
// BarLElement.cs
// ============================================================================
// Бар из двух изображений: фон и заливка.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Бар BAR_L: фоновое изображение и заливка поверх него.
    /// </summary>
    public sealed class BarLElement : Element, IRangeInput
    {
        private string _image1AssetId = "";
        private string _image2AssetId = "";
        private BarOrientation _orientation = BarOrientation.Horizontal;
        private double _firstInput;
        private double _lastInput = 100;
        private string _input = "";
        private double _previewInput;
        private double _fillWidth;
        private double _fillHeight;

        /// <inheritdoc />
        public override ElementType Type => ElementType.BarL;

        /// <summary>
        /// Стабильный ID фонового изображения.
        /// </summary>
        public string Image1AssetId
        {
            get => _image1AssetId;
            set => SetProperty(ref _image1AssetId, value);
        }

        /// <summary>
        /// Стабильный ID изображения заливки.
        /// </summary>
        public string Image2AssetId
        {
            get => _image2AssetId;
            set => SetProperty(ref _image2AssetId, value);
        }

        /// <summary>
        /// Ориентация бара.
        /// </summary>
        public BarOrientation Orientation
        {
            get => _orientation;
            set => SetProperty(ref _orientation, value);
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

        /// <summary>
        /// Тестовый вход для предпросмотра заполнения.
        /// </summary>
        public double PreviewInput
        {
            get => _previewInput;
            set => SetProperty(ref _previewInput, value);
        }

        /// <summary>
        /// Ширина изображения заливки. Фон масштабируется по Width элемента.
        /// </summary>
        public double FillWidth
        {
            get => _fillWidth;
            set => SetProperty(ref _fillWidth, value);
        }

        /// <summary>
        /// Высота изображения заливки. Фон масштабируется по Height элемента.
        /// </summary>
        public double FillHeight
        {
            get => _fillHeight;
            set => SetProperty(ref _fillHeight, value);
        }
    }
}
