// ============================================================================
// PropertiesPanel.axaml.cs
// ============================================================================
// Панель свойств выделенного элемента.
// Отправляет изменения в ViewModel только по Enter или потере фокуса.
// Отменяет изменение по Escape (не снимая выделение).
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services.Commands;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views.Components
{
    public partial class PropertiesPanel : UserControl
    {
        private PropertiesViewModel? _vm;

        private Element? _trackedElement;

        private bool _isUpdatingTestSlider;
        private bool _isTestSliderDragging;
        private double _testSliderOldValue;

        public PropertiesPanel()
        {
            InitializeComponent();

            foreach (var textBox in new[] { NameBox, XBox, YBox, WidthBox, HeightBox, RotationBox, GroupNameBox, GroupXBox, GroupYBox, TextContentBox, FontSizeBox, DigitFontSizeBox, DigitDpsBox, DigitPreviewBox, ArrowXcBox, ArrowYcBox, ArrowFirstAngleBox, ArrowLastAngleBox, ArrowFirstInputBox, ArrowLastInputBox, BarTRangeBox, BarTImageWidthBox, BarTImageHeightBox, BarTImageRotationBox, BarTFirstInputBox, BarTLastInputBox, BarLFirstInputBox, BarLLastInputBox, BarLFillWidthBox, BarLFillHeightBox, BarSFirstAngleBox, BarSLastAngleBox, BarSFirstInputBox, BarSLastInputBox, TicksYcBox, TicksFirstValueBox, TicksLastValueBox, TicksDividerBox })
            {
                if (textBox != null)
                {
                    textBox.KeyDown += TextBox_KeyDown;
                    textBox.LostFocus += TextBox_LostFocus;
                }
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (_vm != null)
                _vm.PropertyChanged -= OnViewModelPropertyChanged;

            _vm = DataContext as PropertiesViewModel;

            if (_vm != null)
            {
                _vm.PropertyChanged += OnViewModelPropertyChanged;
                UpdateTextBoxesFromModel();
            }
        }

        /// <summary>
        /// Реагирует на изменение SelectedElement в ViewModel.
        /// </summary>
        private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PropertiesViewModel.SelectedElement))
            {
                if (_trackedElement != null)
                {
                    _trackedElement.PropertyChanged -= OnTrackedElementPropertyChanged;
                    _trackedElement = null;
                }

                if (_vm?.SelectedElement != null)
                {
                    _trackedElement = _vm.SelectedElement;
                    _trackedElement.PropertyChanged += OnTrackedElementPropertyChanged;
                }

                UpdateTextBoxesFromModel();
            }
            else if (e.PropertyName == nameof(PropertiesViewModel.SelectedElementFont))
            {
                UpdateFontSizeField();
                UpdateDigitFields();
            }
            else if (e.PropertyName is nameof(EditorViewModel.HasSelectedGroup)
                or nameof(EditorViewModel.SelectedGroupName)
                or nameof(EditorViewModel.SelectedGroupOrigin)
                or nameof(EditorViewModel.SelectedGroupSize))
            {
                UpdateTextBoxesFromModel();
            }
        }

        /// <summary>
        /// Реагирует на изменение свойств выделенного элемента (X, Y, Width, Height, Name).
        /// Обновляет соответствующие поля в панели.
        /// </summary>
        private void OnTrackedElementPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (_vm?.SelectedElement == null) return;

            var el = _vm.SelectedElement;

            switch (e.PropertyName)
            {
                case nameof(Element.Name):
                    if (NameBox.Text != el.Name)
                        NameBox.Text = el.Name;
                    break;
                case nameof(Element.X):
                    if (XBox.Text != el.X.ToString("0.##"))
                        XBox.Text = el.X.ToString("0.##");
                    break;
                case nameof(Element.Y):
                    if (YBox.Text != el.Y.ToString("0.##"))
                        YBox.Text = el.Y.ToString("0.##");
                    break;
                case nameof(Element.Width):
                    if (WidthBox.Text != el.Width.ToString("0.##"))
                        WidthBox.Text = el.Width.ToString("0.##");
                    break;
                case nameof(Element.Height):
                    if (HeightBox.Text != el.Height.ToString("0.##"))
                        HeightBox.Text = el.Height.ToString("0.##");
                    break;
                case nameof(TextElement.Text):
                    if (el is TextElement textElement &&
                        TextContentBox.Text != textElement.Text)
                    {
                        TextContentBox.Text = textElement.Text;
                    }
                    break;
                case nameof(TextElement.FontSize):
                    UpdateFontSizeField();
                    UpdateDigitFields();
                    break;
                case nameof(TextElement.FontAssetId):
                    UpdateFontSizeField();
                    UpdateDigitFields();
                    break;
                case nameof(DigitElement.Dps):
                case nameof(DigitElement.PreviewValue):
                    UpdateDigitFields();
                    break;
                case nameof(DigitElement.Input):
                    UpdateDigitFields();
                    UpdateArrowFields();
                    UpdateBarTFields();
                    UpdateBarLFields();
                    UpdateBarSFields();
                    break;
                case nameof(ArrowElement.Xc):
                case nameof(ArrowElement.Yc):
                case nameof(ArrowElement.FirstAngle):
                case nameof(ArrowElement.LastAngle):
                case nameof(ArrowElement.FirstInput):
                case nameof(ArrowElement.LastInput):
                case nameof(ArrowElement.PreviewInput):
                    UpdateArrowFields();
                    UpdateBarTFields();
                    UpdateBarLFields();
                    UpdateBarSFields();
                    UpdateTicksFields();
                    UpdateTestInputSlider();
                    break;
                case nameof(BarTElement.Range):
                case nameof(BarTElement.ImageWidth):
                case nameof(BarTElement.ImageHeight):
                case nameof(BarTElement.ImageRotation):
                    UpdateBarTFields();
                    break;
                case nameof(BarLElement.FillWidth):
                case nameof(BarLElement.FillHeight):
                    UpdateBarLFields();
                    break;
                case nameof(TicksElement.FirstValue):
                case nameof(TicksElement.LastValue):
                case nameof(TicksElement.Divider):
                    UpdateTicksFields();
                    break;
                case nameof(IRotatable.Rotation):
                    if (el is IRotatable rotatable &&
                        RotationBox.Text != rotatable.Rotation.ToString("0.#"))
                    {
                        RotationBox.Text = rotatable.Rotation.ToString("0.#");
                    }
                    break;
                case nameof(Element.Group):
                    UpdateGroupFields();
                    break;
            }

            if (!string.IsNullOrWhiteSpace(el.Group) &&
                e.PropertyName is nameof(Element.X)
                    or nameof(Element.Y)
                    or nameof(Element.Width)
                    or nameof(Element.Height))
            {
                if (_vm.EditorVM.HasSelectedGroup)
                    UpdateGroupFields();
            }
        }

        /// <summary>
        /// Обновляет текст в полях из текущей модели (используется при смене выделения или отмене).
        /// </summary>
        private void UpdateTextBoxesFromModel()
        {
            var editor = _vm?.EditorVM;

            if (editor?.HasSelectedGroup == true)
            {
                FieldsPanel.IsVisible = false;
                NoSelectionMessage.IsVisible = false;
                UpdateGroupFields();
                return;
            }

            GroupFieldsPanel.IsVisible = false;

            if (_vm?.SelectedElement == null)
            {
                FieldsPanel.IsVisible = false;
                NoSelectionMessage.IsVisible = true;
                return;
            }

            FieldsPanel.IsVisible = true;
            NoSelectionMessage.IsVisible = false;

            var el = _vm.SelectedElement;
            NameBox.Text = el.Name;
            XBox.Text = el.X.ToString("0.##");
            YBox.Text = el.Y.ToString("0.##");
            WidthBox.Text = el.Width.ToString("0.##");
            HeightBox.Text = el.Height.ToString("0.##");
            SizePanel.IsVisible = el is not IAutoSizedElement &&
                                  el is not BarTElement &&
                                  el is not TicksElement;
            TextContentBox.Text = el is TextElement textElement ? textElement.Text : "";
            TextContentBox.IsEnabled = el is TextElement;
            UpdateFontSizeField();
            UpdateDigitFields();
            UpdateArrowFields();
            UpdateBarTFields();
            UpdateBarLFields();
            UpdateBarSFields();
            UpdateTicksFields();
            UpdateTestInputSlider(resetBaseline: true);
            RotationBox.Text = el is IRotatable rotatable
                ? rotatable.Rotation.ToString("0.#")
                : "0";
            RotationPanel.IsVisible = el is IRotatable;
            RotationBox.IsEnabled = el is IRotatable;
            RotationLabel.Text = el is ArrowElement
                ? "Базовый поворот (°)"
                : "Поворот (°)";
        }

        /// <summary>
        /// Показывает свойства выбранной группы.
        /// </summary>
        private void UpdateGroupFields()
        {
            var editor = _vm?.EditorVM;

            if (editor is null || !editor.HasSelectedGroup)
            {
                GroupFieldsPanel.IsVisible = false;
                GroupNameBox.Text = "";
                GroupXBox.Text = "";
                GroupYBox.Text = "";
                GroupCountText.Text = "";
                return;
            }

            var origin = editor.SelectedGroupOrigin;

            GroupFieldsPanel.IsVisible = true;
            GroupNameBox.Text = editor.SelectedGroupName;
            GroupXBox.Text = origin.X.ToString("0.##");
            GroupYBox.Text = origin.Y.ToString("0.##");
            GroupCountText.Text = editor.SelectedGroupSize == 1
                ? "1 элемент"
                : $"{editor.SelectedGroupSize} эл.";
        }

        /// <summary>
        /// Показывает размер шрифта: для .fon он запечён в файл и не редактируется.
        /// </summary>
        private void UpdateFontSizeField()
        {
            if (_vm?.SelectedElement is not TextElement text)
            {
                FontSizeBox.Text = "";
                FontSizeBox.IsEnabled = false;
                return;
            }

            var font = _vm.Assets.FindFontById(text.FontAssetId);

            if (font is { IsFon: true } && font.FonFont is { } fonFont)
            {
                FontSizeBox.Text = fonFont.Size.ToString("0.#");
                FontSizeBox.IsEnabled = false;
            }
            else
            {
                FontSizeBox.Text = text.FontSize.ToString("0.#");
                FontSizeBox.IsEnabled = true;
            }
        }

        /// <summary>
        /// Показывает поля DIGT.
        /// </summary>
        private void UpdateDigitFields()
        {
            if (_vm?.SelectedElement is not DigitElement digit)
            {
                DigitFontSizeBox.Text = "";
                DigitDpsBox.Text = "";
                DigitPreviewBox.Text = "";
                return;
            }

            var font = _vm.Assets.FindFontById(digit.FontAssetId);

            if (font is { IsFon: true } && font.FonFont is { } fonFont)
            {
                DigitFontSizeBox.Text = fonFont.Size.ToString("0.#", CultureInfo.InvariantCulture);
                DigitFontSizeBox.IsEnabled = false;
            }
            else
            {
                DigitFontSizeBox.Text = digit.FontSize.ToString("0.#", CultureInfo.InvariantCulture);
                DigitFontSizeBox.IsEnabled = true;
            }

            DigitDpsBox.Text = digit.Dps.ToString(CultureInfo.InvariantCulture);
            DigitPreviewBox.Text = digit.PreviewValue.ToString("0.####", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Показывает поля ARROW.
        /// </summary>
        private void UpdateArrowFields()
        {
            if (_vm?.SelectedElement is not ArrowElement arrow)
            {
                ArrowXcBox.Text = "";
                ArrowYcBox.Text = "";
                ArrowFirstAngleBox.Text = "";
                ArrowLastAngleBox.Text = "";
                ArrowFirstInputBox.Text = "";
                ArrowLastInputBox.Text = "";
                return;
            }

            ArrowXcBox.Text = arrow.Xc.ToString("0.##", CultureInfo.InvariantCulture);
            ArrowYcBox.Text = arrow.Yc.ToString("0.##", CultureInfo.InvariantCulture);
            ArrowFirstAngleBox.Text = arrow.FirstAngle.ToString("0.###", CultureInfo.InvariantCulture);
            ArrowLastAngleBox.Text = arrow.LastAngle.ToString("0.###", CultureInfo.InvariantCulture);
            ArrowFirstInputBox.Text = arrow.FirstInput.ToString("0.###", CultureInfo.InvariantCulture);
            ArrowLastInputBox.Text = arrow.LastInput.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Показывает поля BAR_T.
        /// </summary>
        private void UpdateBarTFields()
        {
            if (_vm?.SelectedElement is not BarTElement barT)
            {
                BarTRangeBox.Text = "";
                BarTImageWidthBox.Text = "";
                BarTImageHeightBox.Text = "";
                BarTImageRotationBox.Text = "";
                BarTFirstInputBox.Text = "";
                BarTLastInputBox.Text = "";
                return;
            }

            BarTRangeBox.Text = barT.Range.ToString("0.##", CultureInfo.InvariantCulture);
            BarTImageWidthBox.Text = barT.ImageWidth > 0
                ? barT.ImageWidth.ToString("0.##", CultureInfo.InvariantCulture)
                : "";
            BarTImageHeightBox.Text = barT.ImageHeight > 0
                ? barT.ImageHeight.ToString("0.##", CultureInfo.InvariantCulture)
                : "";
            BarTImageRotationBox.Text = barT.ImageRotation.ToString("0.###", CultureInfo.InvariantCulture);
            BarTFirstInputBox.Text = barT.FirstInput.ToString("0.###", CultureInfo.InvariantCulture);
            BarTLastInputBox.Text = barT.LastInput.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Показывает поля BAR_L.
        /// </summary>
        private void UpdateBarLFields()
        {
            if (_vm?.SelectedElement is not BarLElement barL)
            {
                BarLFirstInputBox.Text = "";
                BarLLastInputBox.Text = "";
                BarLFillWidthBox.Text = "";
                BarLFillHeightBox.Text = "";
                return;
            }

            BarLFirstInputBox.Text = barL.FirstInput.ToString("0.###", CultureInfo.InvariantCulture);
            BarLLastInputBox.Text = barL.LastInput.ToString("0.###", CultureInfo.InvariantCulture);
            var fillSize = _vm?.Assets
                .FindImageById(barL.Image2AssetId)?
                .PreviewImage?
                .Size;

            double fillWidth = barL.FillWidth > 0
                ? barL.FillWidth
                : fillSize?.Width ?? 0;
            double fillHeight = barL.FillHeight > 0
                ? barL.FillHeight
                : fillSize?.Height ?? 0;

            BarLFillWidthBox.Text = fillWidth > 0
                ? fillWidth.ToString("0.##", CultureInfo.InvariantCulture)
                : "";
            BarLFillHeightBox.Text = fillHeight > 0
                ? fillHeight.ToString("0.##", CultureInfo.InvariantCulture)
                : "";
        }

        /// <summary>
        /// Показывает поля BAR_S.
        /// </summary>
        private void UpdateBarSFields()
        {
            if (_vm?.SelectedElement is not BarSElement barS)
            {
                BarSFirstAngleBox.Text = "";
                BarSLastAngleBox.Text = "";
                BarSFirstInputBox.Text = "";
                BarSLastInputBox.Text = "";
                return;
            }

            BarSFirstAngleBox.Text = barS.FirstAngle.ToString("0.###", CultureInfo.InvariantCulture);
            BarSLastAngleBox.Text = barS.LastAngle.ToString("0.###", CultureInfo.InvariantCulture);
            BarSFirstInputBox.Text = barS.FirstInput.ToString("0.###", CultureInfo.InvariantCulture);
            BarSLastInputBox.Text = barS.LastInput.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Показывает поля TICKS.
        /// </summary>
        private void UpdateTicksFields()
        {
            if (_vm?.SelectedElement is not TicksElement ticks)
            {
                TicksYcBox.Text = "";
                TicksFirstValueBox.Text = "";
                TicksLastValueBox.Text = "";
                TicksDividerBox.Text = "";
                return;
            }

            TicksYcBox.Text = ticks.Yc.ToString("0.##", CultureInfo.InvariantCulture);
            TicksFirstValueBox.Text = ticks.FirstValue.ToString("0.###", CultureInfo.InvariantCulture);
            TicksLastValueBox.Text = ticks.LastValue.ToString("0.###", CultureInfo.InvariantCulture);
            TicksDividerBox.Text = ticks.Divider.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Подключает новый шрифт и сразу назначает его выбранному
        /// текстовому элементу или цифровому полю.
        /// </summary>
        private async void OnAddFontClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not PropertiesViewModel vm)
                return;

            FontAsset? added = await vm.AddFontAsync();

            if (added is not null &&
                vm.SelectedElement is TextElement or DigitElement)
            {
                vm.SelectedElementFont = added;
            }
        }

        /// <summary>
        /// Показывает общий слайдер тестового значения для динамических типов.
        /// </summary>
        private void UpdateTestInputSlider(bool resetBaseline = false)
        {
            _isUpdatingTestSlider = true;

            if (!TryGetPreviewInput(_vm?.SelectedElement, out double value) ||
                !TryGetPreviewRange(_vm?.SelectedElement, out double minimum, out double maximum))
            {
                TestInputPanel.IsVisible = false;
                TestInputValueText.Text = "";
                _isUpdatingTestSlider = false;
                return;
            }

            if (maximum - minimum < 1e-9)
                maximum = minimum + 1;

            TestInputPanel.IsVisible = true;
            TestInputSlider.Minimum = minimum;
            TestInputSlider.Maximum = maximum;
            TestInputSlider.Value = Math.Clamp(value, minimum, maximum);
            TestInputValueText.Text = value.ToString("0.###", CultureInfo.InvariantCulture);

            if (resetBaseline)
            {
                _isTestSliderDragging = false;
                _testSliderOldValue = value;
            }

            _isUpdatingTestSlider = false;
        }

        private void OnTestInputSliderPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is not Slider) return;

            _isTestSliderDragging = true;
            _testSliderOldValue = TryGetPreviewInput(_vm?.SelectedElement, out double value)
                ? value
                : TestInputSlider.Value;
        }

        private void OnTestInputSliderValueChanged(
            object? sender,
            RangeBaseValueChangedEventArgs e)
        {
            if (_isUpdatingTestSlider) return;
            if (!e.NewValue.Equals(e.OldValue) &&
                _vm?.SelectedElement is { } element)
            {
                SetPreviewInput(element, e.NewValue);
                TestInputValueText.Text = e.NewValue.ToString("0.###", CultureInfo.InvariantCulture);
            }
        }

        private void OnTestInputSliderPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!_isTestSliderDragging) return;

            _isTestSliderDragging = false;
            CommitTestInputSlider();
        }

        private void OnTestInputSliderGotFocus(object? sender, RoutedEventArgs e)
        {
            if (TryGetPreviewInput(_vm?.SelectedElement, out double value))
                _testSliderOldValue = value;
        }

        private void OnTestInputSliderLostFocus(object? sender, RoutedEventArgs e)
        {
            CommitTestInputSlider();
            UpdateTestInputSlider();
        }

        /// <summary>
        /// Записывает изменение слайдера в историю одной командой.
        /// </summary>
        private void CommitTestInputSlider()
        {
            var element = _vm?.SelectedElement;
            if (element is null ||
                !TryGetPreviewInput(element, out double current) ||
                Math.Abs(current - _testSliderOldValue) < 1e-6)
            {
                return;
            }

            var command = new ChangeProperty<double>(
                element,
                (el, value) => SetPreviewInput(el, value),
                _testSliderOldValue,
                current,
                "PreviewInput");

            _vm!.Project.History.Execute(command);
            _testSliderOldValue = current;
        }

        /// <summary>
        /// Возвращает тестовый вход динамического элемента.
        /// </summary>
        private static bool TryGetPreviewInput(Element? element, out double value)
        {
            switch (element)
            {
                case ArrowElement arrow:
                    value = arrow.PreviewInput;
                    return true;
                case BarTElement barT:
                    value = barT.PreviewInput;
                    return true;
                case BarLElement barL:
                    value = barL.PreviewInput;
                    return true;
                case BarSElement barS:
                    value = barS.PreviewInput;
                    return true;
                default:
                    value = 0;
                    return false;
            }
        }

        /// <summary>
        /// Возвращает диапазон тестового входа динамического элемента.
        /// </summary>
        private static bool TryGetPreviewRange(
            Element? element,
            out double minimum,
            out double maximum)
        {
            switch (element)
            {
                case ArrowElement arrow:
                    (minimum, maximum) = (arrow.FirstInput, arrow.LastInput);
                    break;
                case BarTElement barT:
                    (minimum, maximum) = (barT.FirstInput, barT.LastInput);
                    break;
                case BarLElement barL:
                    (minimum, maximum) = (barL.FirstInput, barL.LastInput);
                    break;
                case BarSElement barS:
                    (minimum, maximum) = (barS.FirstInput, barS.LastInput);
                    break;
                default:
                    minimum = 0;
                    maximum = 0;
                    return false;
            }

            if (minimum > maximum)
                (minimum, maximum) = (maximum, minimum);

            return true;
        }

        /// <summary>
        /// Напрямую задаёт тестовый вход без записи в историю.
        /// Команда создаётся при отпускании слайдера.
        /// </summary>
        private static void SetPreviewInput(Element element, double value)
        {
            switch (element)
            {
                case ArrowElement arrow:
                    arrow.PreviewInput = value;
                    break;
                case BarTElement barT:
                    barT.PreviewInput = value;
                    break;
                case BarLElement barL:
                    barL.PreviewInput = value;
                    break;
                case BarSElement barS:
                    barS.PreviewInput = value;
                    break;
            }
        }

        private void TextBox_KeyDown(object? sender, KeyEventArgs e)        {
            if (sender is not TextBox tb) return;

            if (e.Key == Key.Enter)
            {
                CommitValue(tb);
                Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                RevertValue(tb);
                Focus();
                e.Handled = true;
            }
        }

        private void TextBox_LostFocus(object? sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb)
            {
                CommitValue(tb);
            }
        }

        private void CommitValue(TextBox tb)
        {
            if (_vm == null) return;

            if (ReferenceEquals(tb, GroupNameBox))
            {
                if (_vm.EditorVM.TryRenameSelectedGroup(tb.Text ?? ""))
                    UpdateGroupFields();
                else
                    RevertValue(tb);

                return;
            }

            if (ReferenceEquals(tb, GroupXBox) ||
                ReferenceEquals(tb, GroupYBox))
            {
                if (TryCommitGroupPosition())
                    UpdateGroupFields();
                else
                    RevertValue(tb);

                return;
            }

            string propName = tb.Name switch
            {
                "NameBox" => "Name",
                "XBox" => "X",
                "YBox" => "Y",
                "WidthBox" => "Width",
                "HeightBox" => "Height",
                "RotationBox" => "Rotation",
                "TextContentBox" => "Text",
                "FontSizeBox" => "FontSize",
                "DigitFontSizeBox" => "FontSize",
                "DigitDpsBox" => "Dps",
                "DigitPreviewBox" => "PreviewValue",
                "ArrowXcBox" => "Xc",
                "ArrowYcBox" => "Yc",
                "ArrowFirstAngleBox" or "BarSFirstAngleBox" => "FirstAngle",
                "ArrowLastAngleBox" or "BarSLastAngleBox" => "LastAngle",
                "ArrowFirstInputBox" or "BarTFirstInputBox" or "BarLFirstInputBox" or "BarSFirstInputBox" => "FirstInput",
                "ArrowLastInputBox" or "BarTLastInputBox" or "BarLLastInputBox" or "BarSLastInputBox" => "LastInput",
                "BarTRangeBox" => "Range",
                "BarTImageWidthBox" => "ImageWidth",
                "BarTImageHeightBox" => "ImageHeight",
                "BarTImageRotationBox" => "ImageRotation",
                "BarLFillWidthBox" => "FillWidth",
                "BarLFillHeightBox" => "FillHeight",
                "TicksYcBox" => "Yc",
                "TicksFirstValueBox" => "FirstValue",
                "TicksLastValueBox" => "LastValue",
                "TicksDividerBox" => "Divider",
                _ => throw new InvalidOperationException()
            };

            if (!_vm.EditorVM.TryUpdateElementProperty(propName, tb.Text ?? ""))
            {
                RevertValue(tb);
            }
        }

        private void RevertValue(TextBox tb)
        {
            UpdateTextBoxesFromModel();
        }

        /// <summary>
        /// Применяет координаты группы из полей X/Y.
        /// </summary>
        private bool TryCommitGroupPosition()
        {
            if (_vm == null)
                return false;

            var culture = System.Globalization.CultureInfo.InvariantCulture;

            if (!double.TryParse(
                    GroupXBox.Text,
                    System.Globalization.NumberStyles.Any,
                    culture,
                    out double x) ||
                !double.TryParse(
                    GroupYBox.Text,
                    System.Globalization.NumberStyles.Any,
                    culture,
                    out double y))
            {
                return false;
            }

            return _vm.EditorVM.TryMoveSelectedGroup(x, y);
        }

        private void OnFitImageSizeClick(object? sender, RoutedEventArgs e)
        {
            _vm?.EditorVM.FitImageSizeToAsset();
        }

        private void OnFitBarLBackgroundClick(object? sender, RoutedEventArgs e)
        {
            _vm?.EditorVM.FitBarLBackgroundToImage();
        }

        private void OnFitBarLFillClick(object? sender, RoutedEventArgs e)
        {
            _vm?.EditorVM.FitBarLFillToImage();
        }
    }
}
