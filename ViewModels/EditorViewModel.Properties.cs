// ============================================================================
// EditorViewModel.Part2.cs
// ============================================================================
// Часть partial-класса EditorViewModel.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Commands;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.ViewModels
{
    public partial class EditorViewModel : ObservableObject
    {
        /// <summary>
        /// Выравнивание текущего элемента.
        /// </summary>
        public TextAlignment SelectedElementTextAlignment
        {
            get => SelectedElement is IAlignedElement aligned
                ? aligned.Alignment
                : TextAlignment.Left;
            set => AssignTextAlignment(value);
        }

        /// <summary>
        /// Варианты выравнивания для панели свойств.
        /// </summary>
        public TextAlignment[] TextAlignmentOptions { get; } =
        {
            TextAlignment.Left,
            TextAlignment.Center,
            TextAlignment.Right
        };

        /// <summary>
        /// Варианты формата DIGT.
        /// </summary>
        public string[] DigitFormatOptions { get; } =
        {
            "Numeric",
            "Time (XX:XX)",
            "Time (XX:XX:XX)",
            "Time (X:XX.XXX)",
            "Data (XX/XX/XX)",
            "MS (MIN/SEC/MS)"
        };

        /// <summary>
        /// Выбранный формат DIGT.
        /// </summary>
        public int SelectedDigitFormatIndex
        {
            get => SelectedElement is DigitElement digit ? (int)digit.Format : 0;
            set
            {
                if (SelectedElement is not DigitElement digit ||
                    value < 0 ||
                    value >= DigitFormatOptions.Length)
                {
                    return;
                }

                var newFormat = (DigitFormat)value;
                if (digit.Format == newFormat)
                    return;

                var command = new ChangeProperty<DigitFormat>(
                    digit,
                    (el, v) =>
                    {
                        var target = (DigitElement)el;
                        target.Format = v;
                        FitDigitElement(target);
                    },
                    digit.Format,
                    newFormat,
                    "Format");

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedDigitFormatIndex));
            }
        }

        private void AssignTextAlignment(TextAlignment alignment)
        {
            if (SelectedElement is not IAlignedElement aligned ||
                aligned.Alignment == alignment)
            {
                return;
            }

            var command = new ChangeProperty<TextAlignment>(
                SelectedElement,
                (el, value) => ((IAlignedElement)el).Alignment = value,
                aligned.Alignment,
                alignment,
                "Alignment");

            _history.Execute(command);
            OnPropertyChanged(nameof(SelectedElementTextAlignment));
        }

        private void FitTextElement(TextElement textElement) => FitAutoSizedElement(textElement);

        private void FitDigitElement(DigitElement digitElement) => FitAutoSizedElement(digitElement);

        private void FitAutoSizedElement(Element element) =>
            ElementAutoSizeService.Fit(element, _assets);

        public IEnumerable<Element> ElementsOnCurrentPage => _editor.GetElementsForPage(_editor.CurrentPage);

        public string[] FillModeOptions { get; } = new[] { "Сплошной", "Вертикальный градиент", "Горизонтальный градиент" };
        public bool IsGradientMode => SelectedFillModeIndex == (int)RectangleFillMode.VerticalGradient || SelectedFillModeIndex == (int)RectangleFillMode.HorizontalGradient;

        private int _selectedFillModeIndex;
        public int SelectedFillModeIndex
        {
            get => _selectedFillModeIndex;
            set
            {
                if (SetProperty(ref _selectedFillModeIndex, value))
                {
                    if (SelectedElement is RectangleElement rectangle && value >= 0 && value < FillModeOptions.Length)
                    {
                        var oldMode = rectangle.FillMode;
                        var newMode = (RectangleFillMode)value;

                        if (oldMode != newMode)
                        {
                            var command = new ChangeProperty<RectangleFillMode>(
                                rectangle, (el, v) => ((RectangleElement)el).FillMode = v, oldMode, newMode, "FillMode");
                            _history.Execute(command);
                        }
                    }
                    OnPropertyChanged(nameof(IsGradientMode));
                }
            }
        }

        private ColorAsset? _selectedFillColor;
        public ColorAsset? SelectedFillColor
        {
            get => _selectedFillColor;
            set
            {
                if (SetProperty(ref _selectedFillColor, value))
                {
                    if (SelectedElement is RectangleElement rectangle)
                    {
                        var oldId = rectangle.ColorAssetId;
                        var newId = value?.Id ?? "";

                        if (oldId != newId)
                        {
                            var command = new ChangeProperty<string>(
                                rectangle, (el, v) => ((RectangleElement)el).ColorAssetId = v, oldId, newId, "ColorAssetId");
                            _history.Execute(command);
                        }
                    }
                }
            }
        }

        private ColorAsset? _selectedSecondaryColor;
        public ColorAsset? SelectedSecondaryColor
        {
            get => _selectedSecondaryColor;
            set
            {
                if (SetProperty(ref _selectedSecondaryColor, value))
                {
                    if (SelectedElement is RectangleElement rectangle)
                    {
                        var oldId = rectangle.SecondaryColorAssetId;
                        var newId = value?.Id ?? "";

                        if (oldId != newId)
                        {
                            var command = new ChangeProperty<string>(
                                rectangle, (el, v) => ((RectangleElement)el).SecondaryColorAssetId = v, oldId, newId, "SecondaryColorAssetId");
                            _history.Execute(command);
                        }
                    }
                }
            }
        }
        private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EditorState.CurrentPage))
            {
                SelectedElement = null;
                RebuildElementRows();
                NotifyOverlayProperties();
                OnPropertyChanged(nameof(ElementsOnCurrentPage));
            }
        }

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Remove && e.OldItems != null)
            {
                foreach (Element removed in e.OldItems)
                    _selectedElements.Remove(removed);

                if (SelectedElement is not null &&
                    !_selectedElements.Contains(SelectedElement))
                {
                    SetPrimarySelection(_selectedElements.LastOrDefault());
                }

                NotifySelectionChanged();
            }

            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                // Clear() при загрузке: выделение прошлого проекта неактуально.
                _selectedElements.Clear();
                SetPrimarySelection(null);
                NotifySelectionChanged();
            }

            OnPropertyChanged(nameof(ElementsOnCurrentPage));
            RebuildElementRows();
            NotifyOverlayProperties();
            _onStateChanged();
        }

        public bool TryUpdateElementProperty(string propertyName, string rawValue)
        {
            if (SelectedElement == null) return false;
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            switch (propertyName)
            {
                case nameof(Element.Name):
                {
                    var old = SelectedElement.Name;
                    var command = new ChangeProperty<string>(
                        SelectedElement, (el, v) => el.Name = v, old, rawValue, "Name");
                    _history.Execute(command);
                    return true;
                }

                case nameof(Element.X):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double x))
                    {
                        var old = SelectedElement.X;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.X = v, old, x, "X");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Координата X должна быть числом");
                    return false;

                case nameof(Element.Y):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double y))
                    {
                        var old = SelectedElement.Y;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.Y = v, old, y, "Y");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Координата Y должна быть числом");
                    return false;

                case nameof(Element.Width):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double w) && w > 0)
                    {
                        var old = SelectedElement.Width;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.Width = v, old, w, "Width");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Ширина должна быть числом > 0");
                    return false;

                case nameof(Element.Height):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double h) && h > 0)
                    {
                        var old = SelectedElement.Height;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => el.Height = v, old, h, "Height");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Высота должна быть числом > 0");
                    return false;

                case nameof(TextElement.Text):
                {
                    if (SelectedElement is not TextElement textElement)
                        return false;

                    var old = textElement.Text;
                    var command = new ChangeProperty<string>(
                        textElement,
                        (el, value) =>
                        {
                            var text = (TextElement)el;
                            text.Text = value;
                            FitTextElement(text);
                        },
                        old,
                        rawValue,
                        "Text");

                    _history.Execute(command);
                    return true;
                }

                case "FontSize":
                {
                    if (!double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double fontSize) ||
                        fontSize <= 0 ||
                        fontSize > 300)
                    {
                        _notificationService.ShowError("Размер шрифта должен быть числом от 1 до 300");
                        return false;
                    }

                    if (SelectedElement is TextElement textElement)
                    {
                        var currentFont = _assets.FindFontById(textElement.FontAssetId);
                        if (currentFont is { IsFon: true })
                        {
                            _notificationService.ShowError("Размер шрифта запечён в .fon.");
                            return false;
                        }

                        var command = new ChangeProperty<double>(
                            textElement,
                            (el, value) =>
                            {
                                var text = (TextElement)el;
                                text.FontSize = value;
                                FitTextElement(text);
                            },
                            textElement.FontSize,
                            fontSize,
                            "FontSize");

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is DigitElement digitElement)
                    {
                        var currentFont = _assets.FindFontById(digitElement.FontAssetId);
                        if (currentFont is { IsFon: true })
                        {
                            _notificationService.ShowError("Размер шрифта запечён в .fon.");
                            return false;
                        }

                        var command = new ChangeProperty<double>(
                            digitElement,
                            (el, value) =>
                            {
                                var digit = (DigitElement)el;
                                digit.FontSize = value;
                                FitDigitElement(digit);
                            },
                            digitElement.FontSize,
                            fontSize,
                            "FontSize");

                        _history.Execute(command);
                        return true;
                    }

                    return false;
                }

                case nameof(DigitElement.Dps):
                {
                    if (SelectedElement is not DigitElement digitElement)
                        return false;

                    if (!int.TryParse(rawValue, System.Globalization.NumberStyles.Integer, culture, out int dps) ||
                        dps < 0 ||
                        dps > 10)
                    {
                        _notificationService.ShowError("DPS должен быть целым числом от 0 до 10");
                        return false;
                    }

                    var command = new ChangeProperty<int>(
                        digitElement,
                        (el, value) =>
                        {
                            var digit = (DigitElement)el;
                            digit.Dps = value;
                            FitDigitElement(digit);
                        },
                        digitElement.Dps,
                        dps,
                        "Dps");

                    _history.Execute(command);
                    return true;
                }

                case nameof(DigitElement.Input):
                {
                    if (SelectedElement is DigitElement digitElement)
                    {
                        var command = new ChangeProperty<string>(
                            digitElement,
                            (el, value) => ((DigitElement)el).Input = value,
                            digitElement.Input,
                            rawValue,
                            "Input");

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is ArrowElement arrowElement)
                    {
                        var command = new ChangeProperty<string>(
                            arrowElement,
                            (el, value) => ((ArrowElement)el).Input = value,
                            arrowElement.Input,
                            rawValue,
                            "Input");

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarTElement barTElement)
                    {
                        var command = new ChangeProperty<string>(
                            barTElement,
                            (el, value) => ((BarTElement)el).Input = value,
                            barTElement.Input,
                            rawValue,
                            "Input");

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarLElement barLElement)
                    {
                        var command = new ChangeProperty<string>(
                            barLElement,
                            (el, value) => ((BarLElement)el).Input = value,
                            barLElement.Input,
                            rawValue,
                            "Input");

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarSElement barSElement)
                    {
                        var command = new ChangeProperty<string>(
                            barSElement,
                            (el, value) => ((BarSElement)el).Input = value,
                            barSElement.Input,
                            rawValue,
                            "Input");

                        _history.Execute(command);
                        return true;
                    }

                    return false;
                }

                case nameof(DigitElement.PreviewValue):
                {
                    if (SelectedElement is not DigitElement digitElement)
                        return false;

                    if (!double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double previewValue))
                    {
                        _notificationService.ShowError("Тестовое значение должно быть числом");
                        return false;
                    }

                    if (double.IsNaN(previewValue) ||
                        double.IsInfinity(previewValue) ||
                        Math.Abs(previewValue) > 1_000_000)
                    {
                        _notificationService.ShowError("Тестовое значение должно быть в диапазоне ±1 000 000");
                        return false;
                    }

                    var command = new ChangeProperty<double>(
                        digitElement,
                        (el, value) =>
                        {
                            var digit = (DigitElement)el;
                            digit.PreviewValue = value;
                            FitDigitElement(digit);
                        },
                        digitElement.PreviewValue,
                        previewValue,
                        "PreviewValue");

                    _history.Execute(command);
                    return true;
                }

                case nameof(IRotatable.Rotation):
                    if (SelectedElement is not IRotatable rotatable)
                        return false;

                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double r))
                    {
                        r = r % 360;
                        if (r < 0) r += 360;
                        var old = rotatable.Rotation;
                        var command = new ChangeProperty<double>(
                            SelectedElement, (el, v) => ((IRotatable)el).Rotation = v, old, r, "Rotation");
                        _history.Execute(command);
                        return true;
                    }
                    _notificationService.ShowError("Угол поворота должен быть числом");
                    return false;

                case nameof(ArrowElement.Xc):
                {
                    if (SelectedElement is not ArrowElement arrow)
                        return false;

                    if (!TryParseFinite(rawValue, 100_000, out double xc))
                    {
                        _notificationService.ShowError("X точки вращения должен быть числом от -100000 до 100000");
                        return false;
                    }

                    var command = new ChangeProperty<double>(
                        arrow, (el, v) => ((ArrowElement)el).Xc = v, arrow.Xc, xc, "Xc");
                    _history.Execute(command);
                    return true;
                }

                case nameof(ArrowElement.Yc):
                {
                    if (!TryParseFinite(rawValue, 100_000, out double yc))
                    {
                        _notificationService.ShowError("Y должен быть числом от -100000 до 100000");
                        return false;
                    }

                    if (SelectedElement is ArrowElement arrow)
                    {
                        var command = new ChangeProperty<double>(
                            arrow, (el, v) => ((ArrowElement)el).Yc = v, arrow.Yc, yc, "Yc");
                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is TicksElement ticks)
                    {
                        var command = new ChangeProperty<double>(
                            ticks, (el, v) => ((TicksElement)el).Yc = v, ticks.Yc, yc, "Yc");
                        _history.Execute(command);
                        return true;
                    }

                    return false;
                }

                case nameof(ArrowElement.FirstAngle):
                case nameof(ArrowElement.LastAngle):
                {
                    if (!TryParseFinite(rawValue, 100_000, out double angle))
                    {
                        _notificationService.ShowError("Угол должен быть числом от -100000 до 100000");
                        return false;
                    }

                    if (SelectedElement is ArrowElement arrow)
                    {
                        bool isFirst = propertyName == nameof(ArrowElement.FirstAngle);
                        double old = isFirst ? arrow.FirstAngle : arrow.LastAngle;

                        var command = new ChangeProperty<double>(
                            arrow,
                            (el, v) =>
                            {
                                var target = (ArrowElement)el;
                                if (isFirst)
                                    target.FirstAngle = v;
                                else
                                    target.LastAngle = v;
                            },
                            old,
                            angle,
                            propertyName);

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarSElement barS)
                    {
                        bool isFirst = propertyName == nameof(BarSElement.FirstAngle);
                        double old = isFirst ? barS.FirstAngle : barS.LastAngle;

                        var command = new ChangeProperty<double>(
                            barS,
                            (el, v) =>
                            {
                                var target = (BarSElement)el;
                                if (isFirst)
                                    target.FirstAngle = v;
                                else
                                    target.LastAngle = v;
                            },
                            old,
                            angle,
                            propertyName);

                        _history.Execute(command);
                        return true;
                    }

                    return false;
                }

                case nameof(ArrowElement.FirstInput):
                case nameof(ArrowElement.LastInput):
                {
                    if (!TryParseFinite(rawValue, 1_000_000, out double inputValue))
                    {
                        _notificationService.ShowError("Значение входа должно быть числом от -1000000 до 1000000");
                        return false;
                    }

                    bool isFirst = propertyName == nameof(ArrowElement.FirstInput);

                    if (SelectedElement is ArrowElement arrow)
                    {
                        double old = isFirst ? arrow.FirstInput : arrow.LastInput;

                        var command = new ChangeProperty<double>(
                            arrow,
                            (el, v) =>
                            {
                                var target = (ArrowElement)el;
                                if (isFirst)
                                    target.FirstInput = v;
                                else
                                    target.LastInput = v;
                            },
                            old,
                            inputValue,
                            propertyName);

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarTElement barT)
                    {
                        double old = isFirst ? barT.FirstInput : barT.LastInput;

                        var command = new ChangeProperty<double>(
                            barT,
                            (el, v) =>
                            {
                                var target = (BarTElement)el;
                                if (isFirst)
                                    target.FirstInput = v;
                                else
                                    target.LastInput = v;
                            },
                            old,
                            inputValue,
                            propertyName);

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarLElement barL)
                    {
                        double old = isFirst ? barL.FirstInput : barL.LastInput;

                        var command = new ChangeProperty<double>(
                            barL,
                            (el, v) =>
                            {
                                var target = (BarLElement)el;
                                if (isFirst)
                                    target.FirstInput = v;
                                else
                                    target.LastInput = v;
                            },
                            old,
                            inputValue,
                            propertyName);

                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarSElement barS)
                    {
                        double old = isFirst ? barS.FirstInput : barS.LastInput;

                        var command = new ChangeProperty<double>(
                            barS,
                            (el, v) =>
                            {
                                var target = (BarSElement)el;
                                if (isFirst)
                                    target.FirstInput = v;
                                else
                                    target.LastInput = v;
                            },
                            old,
                            inputValue,
                            propertyName);

                        _history.Execute(command);
                        return true;
                    }

                    return false;
                }

                case nameof(ArrowElement.PreviewInput):
                {
                    if (!TryParseFinite(rawValue, 1_000_000, out double previewInput))
                    {
                        _notificationService.ShowError("Тестовый вход должен быть числом от -1000000 до 1000000");
                        return false;
                    }

                    if (SelectedElement is ArrowElement arrow)
                    {
                        var command = new ChangeProperty<double>(
                            arrow,
                            (el, v) => ((ArrowElement)el).PreviewInput = v,
                            arrow.PreviewInput,
                            previewInput,
                            "PreviewInput");
                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarTElement barT)
                    {
                        var command = new ChangeProperty<double>(
                            barT,
                            (el, v) => ((BarTElement)el).PreviewInput = v,
                            barT.PreviewInput,
                            previewInput,
                            "PreviewInput");
                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarLElement barL)
                    {
                        var command = new ChangeProperty<double>(
                            barL,
                            (el, v) => ((BarLElement)el).PreviewInput = v,
                            barL.PreviewInput,
                            previewInput,
                            "PreviewInput");
                        _history.Execute(command);
                        return true;
                    }

                    if (SelectedElement is BarSElement barS)
                    {
                        var command = new ChangeProperty<double>(
                            barS,
                            (el, v) => ((BarSElement)el).PreviewInput = v,
                            barS.PreviewInput,
                            previewInput,
                            "PreviewInput");
                        _history.Execute(command);
                        return true;
                    }

                    return false;
                }

                case nameof(BarTElement.Range):
                {
                    if (SelectedElement is not BarTElement barT)
                        return false;

                    if (!TryParseFinite(rawValue, 100_000, out double range) || range < 0)
                    {
                        _notificationService.ShowError("Диапазон должен быть числом от 0 до 100000");
                        return false;
                    }

                    var command = new ChangeProperty<double>(
                        barT,
                        (el, v) =>
                        {
                            var target = (BarTElement)el;
                            target.Range = v;
                        },
                        barT.Range,
                        range,
                        nameof(BarTElement.Range));

                    _history.Execute(command);
                    return true;
                }

                case nameof(BarTElement.ImageWidth):
                case nameof(BarTElement.ImageHeight):
                {
                    if (SelectedElement is not BarTElement barT)
                        return false;

                    if (!TryParseFinite(rawValue, 100_000, out double sizeValue) || sizeValue <= 0)
                    {
                        _notificationService.ShowError("Размер изображения должен быть числом больше нуля");
                        return false;
                    }

                    bool isWidth = propertyName == nameof(BarTElement.ImageWidth);
                    double old = isWidth ? barT.ImageWidth : barT.ImageHeight;

                    var command = new ChangeProperty<double>(
                        barT,
                        (el, v) =>
                        {
                            var target = (BarTElement)el;
                            if (isWidth)
                                target.ImageWidth = v;
                            else
                                target.ImageHeight = v;
                        },
                        old,
                        sizeValue,
                        propertyName);

                    _history.Execute(command);
                    return true;
                }

                case nameof(BarTElement.ImageRotation):
                {
                    if (SelectedElement is not BarTElement barT)
                        return false;

                    if (!TryParseFinite(rawValue, 100_000, out double imageRotation))
                    {
                        _notificationService.ShowError("Поворот изображения должен быть числом");
                        return false;
                    }

                    imageRotation %= 360;
                    if (imageRotation < 0) imageRotation += 360;

                    var command = new ChangeProperty<double>(
                        barT,
                        (el, v) => ((BarTElement)el).ImageRotation = v,
                        barT.ImageRotation,
                        imageRotation,
                        nameof(BarTElement.ImageRotation));

                    _history.Execute(command);
                    return true;
                }

                case nameof(BarLElement.FillWidth):
                case nameof(BarLElement.FillHeight):
                {
                    if (SelectedElement is not BarLElement barL)
                        return false;

                    if (!TryParseFinite(rawValue, 100_000, out double fillSize) || fillSize <= 0)
                    {
                        _notificationService.ShowError("Размер заливки должен быть числом больше нуля");
                        return false;
                    }

                    bool isWidth = propertyName == nameof(BarLElement.FillWidth);
                    double old = isWidth ? barL.FillWidth : barL.FillHeight;

                    var command = new ChangeProperty<double>(
                        barL,
                        (el, v) =>
                        {
                            var target = (BarLElement)el;
                            if (isWidth)
                                target.FillWidth = v;
                            else
                                target.FillHeight = v;
                        },
                        old,
                        fillSize,
                        propertyName);

                    _history.Execute(command);
                    return true;
                }

                case nameof(TicksElement.FirstValue):
                case nameof(TicksElement.LastValue):
                {
                    if (SelectedElement is not TicksElement ticks)
                        return false;

                    if (!TryParseFinite(rawValue, 1_000_000, out double scaleValue))
                    {
                        _notificationService.ShowError("Значение шкалы должно быть числом от -1000000 до 1000000");
                        return false;
                    }

                    bool isFirst = propertyName == nameof(TicksElement.FirstValue);
                    double old = isFirst ? ticks.FirstValue : ticks.LastValue;

                    var command = new ChangeProperty<double>(
                        ticks,
                        (el, v) =>
                        {
                            var target = (TicksElement)el;
                            if (isFirst)
                                target.FirstValue = v;
                            else
                                target.LastValue = v;
                        },
                        old,
                        scaleValue,
                        propertyName);

                    _history.Execute(command);
                    return true;
                }

                case nameof(TicksElement.Divider):
                {
                    if (SelectedElement is not TicksElement ticks)
                        return false;

                    if (!int.TryParse(rawValue, System.Globalization.NumberStyles.Integer, culture, out int divider) ||
                        divider < 1 ||
                        divider > 10_000)
                    {
                        _notificationService.ShowError("Количество делений должно быть целым числом от 1 до 10000");
                        return false;
                    }

                    var command = new ChangeProperty<int>(
                        ticks,
                        (el, v) => ((TicksElement)el).Divider = v,
                        ticks.Divider,
                        divider,
                        nameof(TicksElement.Divider));

                    _history.Execute(command);
                    return true;
                }

                default:
                    return false;
            }
        }
    }
}
