// ============================================================================
// DigitElement.cs
// ============================================================================
// Числовое значение, выводимое шрифтом.
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Цифровой элемент DIGT.
    /// </summary>
    public sealed class DigitElement : Element, IAlignedElement, IColorAssetElement, IFontAssetElement, IAutoSizedElement, ISignalInput
    {
        private string _fontAssetId = "";
        private string _colorAssetId = "";
        private TextAlignment _alignment = TextAlignment.Left;
        private int _dps;
        private DigitFormat _format = DigitFormat.Numeric;
        private string _input = "";
        private double _fontSize = 30;
        private double _previewValue = 123.45;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Digit;

        /// <inheritdoc />
        public override ElementAnchor Anchor => ElementAnchor.AlignmentEdge;

        /// <summary>
        /// Стабильный ID шрифта.
        /// </summary>
        public string FontAssetId
        {
            get => _fontAssetId;
            set => SetProperty(ref _fontAssetId, value);
        }

        /// <summary>
        /// Стабильный ID цвета.
        /// </summary>
        public string ColorAssetId
        {
            get => _colorAssetId;
            set => SetProperty(ref _colorAssetId, value);
        }

        /// <summary>
        /// Выравнивание значения.
        /// </summary>
        public TextAlignment Alignment
        {
            get => _alignment;
            set => SetProperty(ref _alignment, value);
        }

        /// <summary>
        /// Количество знаков после запятой.
        /// </summary>
        public int Dps
        {
            get => _dps;
            set => SetProperty(ref _dps, value);
        }

        /// <summary>
        /// Предустановленный формат.
        /// </summary>
        public DigitFormat Format
        {
            get => _format;
            set => SetProperty(ref _format, value);
        }

        /// <inheritdoc />
        public string Input
        {
            get => _input;
            set => SetProperty(ref _input, value);
        }

        /// <summary>
        /// Размер шрифта в редакторе. В scr.txt размер запечён в .fon.
        /// </summary>
        public double FontSize
        {
            get => _fontSize;
            set => SetProperty(ref _fontSize, value);
        }

        /// <summary>
        /// Тестовое значение для предпросмотра в редакторе.
        /// </summary>
        public double PreviewValue
        {
            get => _previewValue;
            set => SetProperty(ref _previewValue, value);
        }
    }
}
