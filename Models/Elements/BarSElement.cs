// ============================================================================
// BarSElement.cs
// ============================================================================
// Дуговой или линейный бар, задаваемый углами.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Бар BAR_S.
    /// </summary>
    public sealed class BarSElement : Element, IRangeInput
    {
        private BarType _barType = BarType.Circular;
        private double _firstAngle = -120;
        private double _lastAngle = 120;
        private string _color1AssetId = "";
        private string _color2AssetId = "";
        private double _firstInput;
        private double _lastInput = 100;
        private string _input = "";
        private double _previewInput;

        /// <inheritdoc />
        public override ElementType Type => ElementType.BarS;

        /// <inheritdoc />
        public override ElementAnchor Anchor => ElementAnchor.Center;

        /// <summary>
        /// Тип бара.
        /// </summary>
        public BarType BarType
        {
            get => _barType;
            set => SetProperty(ref _barType, value);
        }

        /// <summary>
        /// Начальный угол.
        /// </summary>
        public double FirstAngle
        {
            get => _firstAngle;
            set => SetProperty(ref _firstAngle, value);
        }

        /// <summary>
        /// Конечный угол.
        /// </summary>
        public double LastAngle
        {
            get => _lastAngle;
            set => SetProperty(ref _lastAngle, value);
        }

        /// <summary>
        /// Стабильный ID первого цвета.
        /// </summary>
        public string Color1AssetId
        {
            get => _color1AssetId;
            set => SetProperty(ref _color1AssetId, value);
        }

        /// <summary>
        /// Стабильный ID второго цвета.
        /// </summary>
        public string Color2AssetId
        {
            get => _color2AssetId;
            set => SetProperty(ref _color2AssetId, value);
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
        /// Тестовый вход для предпросмотра заполнения дуги.
        /// </summary>
        public double PreviewInput
        {
            get => _previewInput;
            set => SetProperty(ref _previewInput, value);
        }
    }
}
