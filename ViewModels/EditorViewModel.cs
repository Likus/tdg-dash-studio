// ============================================================================
// EditorViewModel.cs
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
        private readonly EditorState _editor;
        private readonly AssetLibrary _assets;
        private readonly DialogService _dialogService;
        private readonly NotificationService _notificationService;
        private readonly Action _onStateChanged;
        private readonly CommandHistory _history;
        private readonly ElementTypeRegistry _typeRegistry;

        private Element? _clipboardElement;
        private int _pasteCount;

        public EditorViewModel(
            EditorState editor,
            AssetLibrary assets,
            DialogService dialogService,
            NotificationService notificationService,
            Action onStateChanged,
            CommandHistory history,
            ElementTypeRegistry typeRegistry)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _onStateChanged = onStateChanged ?? throw new ArgumentNullException(nameof(onStateChanged));
            _history = history ?? throw new ArgumentNullException(nameof(history));
            _typeRegistry = typeRegistry ?? throw new ArgumentNullException(nameof(typeRegistry));

            _editor.PropertyChanged += OnEditorPropertyChanged;
            _editor.ElementsCollectionChanged += OnElementsCollectionChanged;

            _history.HistoryChanged += (_, _) => _onStateChanged();
        }

        private Element? _selectedElement;
        public Element? SelectedElement 
        { 
            get => _selectedElement; 
            set 
            { 
                var previous = _selectedElement;

                if (SetProperty(ref _selectedElement, value))
                {
                    if (previous != null)
                        previous.PropertyChanged -= OnSelectedElementPropertyChanged;

                    if (value != null)
                        value.PropertyChanged += OnSelectedElementPropertyChanged;

                    if (value is RectangleElement rectangle)
                    {
                        _selectedFillModeIndex = (int)rectangle.FillMode;
                        _selectedFillColor = string.IsNullOrEmpty(rectangle.ColorAssetId) ? null : _assets.FindColorById(rectangle.ColorAssetId);
                        _selectedSecondaryColor = string.IsNullOrEmpty(rectangle.SecondaryColorAssetId) ? null : _assets.FindColorById(rectangle.SecondaryColorAssetId);
                    }
                    else
                    {
                        _selectedFillModeIndex = 0;
                        _selectedFillColor = null;
                        _selectedSecondaryColor = null;
                    }

                    OnPropertyChanged(nameof(SelectedFillModeIndex));
                    OnPropertyChanged(nameof(SelectedFillColor));
                    OnPropertyChanged(nameof(SelectedSecondaryColor));
                    OnPropertyChanged(nameof(HasSelection));
                    OnPropertyChanged(nameof(IsRectangleSelected));
                    OnPropertyChanged(nameof(IsTextSelected));
                    OnPropertyChanged(nameof(IsImageSelected));
                    OnPropertyChanged(nameof(IsPictogramSelected));
                    OnPropertyChanged(nameof(IsDigitSelected));
                    OnPropertyChanged(nameof(IsArrowSelected));
                    OnPropertyChanged(nameof(SelectedArrowPreviewEnabled));
                    OnPropertyChanged(nameof(IsBarTSelected));
                    OnPropertyChanged(nameof(SelectedBarTOrientationIndex));
                    OnPropertyChanged(nameof(SelectedBarTReColor));
                    OnPropertyChanged(nameof(IsBarLSelected));
                    OnPropertyChanged(nameof(SelectedBarLOrientationIndex));
                    OnPropertyChanged(nameof(SelectedBarLImage1));
                    OnPropertyChanged(nameof(SelectedBarLImage2));
                    OnPropertyChanged(nameof(IsBarSSelected));
                    OnPropertyChanged(nameof(SelectedBarSTypeIndex));
                    OnPropertyChanged(nameof(SelectedBarSColor1));
                    OnPropertyChanged(nameof(SelectedBarSColor2));
                    OnPropertyChanged(nameof(IsTicksSelected));
                    OnPropertyChanged(nameof(SelectedTicksTypeIndex));
                    OnPropertyChanged(nameof(SelectedTicksReColor));
                    OnPropertyChanged(nameof(IsGradientMode));
                    OnPropertyChanged(nameof(SelectedElementImage));
                    OnPropertyChanged(nameof(SelectedElementColor));
                    OnPropertyChanged(nameof(SelectedElementFont));
                    OnPropertyChanged(nameof(SelectedElementTextAlignment));
                    OnPropertyChanged(nameof(SelectedDigitFormatIndex));
                }
            } 
        }

        /// <summary>
        /// Поддерживает свойства заливки в EditorViewModel в актуальном состоянии.
        /// Срабатывает при Undo/Redo и любых изменениях модели, не создавая новых команд.
        /// </summary>
        private void OnSelectedElementPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not Element element) return;

            if (e.PropertyName == nameof(IImageAssetElement.ImageAssetId))
                OnPropertyChanged(nameof(SelectedElementImage));

            if (e.PropertyName == nameof(IColorAssetElement.ColorAssetId))
                OnPropertyChanged(nameof(SelectedElementColor));

            if (e.PropertyName == nameof(IFontAssetElement.FontAssetId))
                OnPropertyChanged(nameof(SelectedElementFont));

            if (e.PropertyName == nameof(IAlignedElement.Alignment))
                OnPropertyChanged(nameof(SelectedElementTextAlignment));

            if (e.PropertyName == nameof(DigitElement.Format))
                OnPropertyChanged(nameof(SelectedDigitFormatIndex));

            if (e.PropertyName == nameof(ArrowElement.ShowSignalPreview))
                OnPropertyChanged(nameof(SelectedArrowPreviewEnabled));

            if (e.PropertyName == nameof(BarTElement.Orientation))
                OnPropertyChanged(nameof(SelectedBarTOrientationIndex));

            if (e.PropertyName == nameof(BarTElement.ReColor))
                OnPropertyChanged(nameof(SelectedBarTReColor));

            if (e.PropertyName == nameof(BarLElement.Orientation))
                OnPropertyChanged(nameof(SelectedBarLOrientationIndex));

            if (e.PropertyName == nameof(BarLElement.Image1AssetId))
                OnPropertyChanged(nameof(SelectedBarLImage1));

            if (e.PropertyName == nameof(BarLElement.Image2AssetId))
                OnPropertyChanged(nameof(SelectedBarLImage2));

            if (e.PropertyName == nameof(BarSElement.BarType))
                OnPropertyChanged(nameof(SelectedBarSTypeIndex));

            if (e.PropertyName == nameof(BarSElement.Color1AssetId))
                OnPropertyChanged(nameof(SelectedBarSColor1));

            if (e.PropertyName == nameof(BarSElement.Color2AssetId))
                OnPropertyChanged(nameof(SelectedBarSColor2));

            if (e.PropertyName == nameof(TicksElement.ScaleType))
                OnPropertyChanged(nameof(SelectedTicksTypeIndex));

            if (e.PropertyName == nameof(TicksElement.ReColor))
                OnPropertyChanged(nameof(SelectedTicksReColor));

            if (element is not RectangleElement rectangle) return;

            switch (e.PropertyName)
            {
                case nameof(RectangleElement.FillMode):
                {
                    int mode = (int)rectangle.FillMode;
                    if (_selectedFillModeIndex != mode)
                    {
                        _selectedFillModeIndex = mode;
                        OnPropertyChanged(nameof(SelectedFillModeIndex));
                        OnPropertyChanged(nameof(IsGradientMode));
                    }
                    break;
                }

                case nameof(RectangleElement.ColorAssetId):
                {
                    var color = string.IsNullOrEmpty(rectangle.ColorAssetId) ? null : _assets.FindColorById(rectangle.ColorAssetId);
                    if (!ReferenceEquals(_selectedFillColor, color))
                    {
                        _selectedFillColor = color;
                        OnPropertyChanged(nameof(SelectedFillColor));
                    }
                    break;
                }

                case nameof(RectangleElement.SecondaryColorAssetId):
                {
                    var color = string.IsNullOrEmpty(rectangle.SecondaryColorAssetId) ? null : _assets.FindColorById(rectangle.SecondaryColorAssetId);
                    if (!ReferenceEquals(_selectedSecondaryColor, color))
                    {
                        _selectedSecondaryColor = color;
                        OnPropertyChanged(nameof(SelectedSecondaryColor));
                    }
                    break;
                }
            }
        }

        public bool HasSelection => _selectedElement is not null;
        public bool IsRectangleSelected => SelectedElement?.Type == ElementType.Rectangle;
        public bool IsTextSelected => SelectedElement?.Type == ElementType.Text;
        public bool IsImageSelected => SelectedElement?.Type == ElementType.Image;
        public bool IsPictogramSelected => SelectedElement?.Type == ElementType.Pictogram;
        public bool IsDigitSelected => SelectedElement?.Type == ElementType.Digit;
        public bool IsArrowSelected => SelectedElement?.Type == ElementType.Arrow;
        public bool IsBarTSelected => SelectedElement?.Type == ElementType.BarT;
        public bool IsBarLSelected => SelectedElement?.Type == ElementType.BarL;
        public bool IsBarSSelected => SelectedElement?.Type == ElementType.BarS;
        public bool IsTicksSelected => SelectedElement?.Type == ElementType.Ticks;

        /// <summary>
        /// Варианты ориентации BAR_T.
        /// </summary>
        public string[] BarTOrientationOptions { get; } =
        {
            "Горизонтально",
            "Вертикально"
        };

        /// <summary>
        /// Выбранная ориентация BAR_T.
        /// </summary>
        public int SelectedBarTOrientationIndex
        {
            get => SelectedElement is BarTElement bar
                ? (int)bar.Orientation
                : 0;
            set
            {
                if (SelectedElement is not BarTElement bar ||
                    value < 0 ||
                    value >= BarTOrientationOptions.Length)
                {
                    return;
                }

                var newOrientation = (BarOrientation)value;
                if (bar.Orientation == newOrientation)
                    return;

                var command = new ChangeProperty<BarOrientation>(
                    bar,
                    (el, v) =>
                    {
                        var target = (BarTElement)el;
                        target.Orientation = v;
                    },
                    bar.Orientation,
                    newOrientation,
                    nameof(BarTElement.Orientation));

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedBarTOrientationIndex));
            }
        }

        /// <summary>
        /// Применять ли перекраску BAR_T.
        /// </summary>
        public bool SelectedBarTReColor
        {
            get => SelectedElement is BarTElement bar && bar.ReColor;
            set
            {
                if (SelectedElement is not BarTElement bar ||
                    bar.ReColor == value)
                {
                    return;
                }

                var command = new ChangeProperty<bool>(
                    bar,
                    (el, v) => ((BarTElement)el).ReColor = v,
                    bar.ReColor,
                    value,
                    nameof(BarTElement.ReColor));

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedBarTReColor));
            }
        }

        /// <summary>
        /// Варианты ориентации BAR_L.
        /// </summary>
        public string[] BarLOrientationOptions { get; } =
        {
            "Горизонтально",
            "Вертикально"
        };

        /// <summary>
        /// Выбранная ориентация BAR_L.
        /// </summary>
        public int SelectedBarLOrientationIndex
        {
            get => SelectedElement is BarLElement bar
                ? (int)bar.Orientation
                : 0;
            set
            {
                if (SelectedElement is not BarLElement bar ||
                    value < 0 ||
                    value >= BarLOrientationOptions.Length)
                {
                    return;
                }

                var newOrientation = (BarOrientation)value;
                if (bar.Orientation == newOrientation)
                    return;

                var command = new ChangeProperty<BarOrientation>(
                    bar,
                    (el, v) => ((BarLElement)el).Orientation = v,
                    bar.Orientation,
                    newOrientation,
                    nameof(BarLElement.Orientation));

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedBarLOrientationIndex));
            }
        }

        /// <summary>
        /// Фоновое изображение BAR_L.
        /// </summary>
        public ImageAsset? SelectedBarLImage1
        {
            get => SelectedElement is BarLElement bar &&
                   !string.IsNullOrEmpty(bar.Image1AssetId)
                ? _assets.FindImageById(bar.Image1AssetId)
                : null;
            set => AssignImageToBarL(isFirst: true, value);
        }

        /// <summary>
        /// Изображение заливки BAR_L.
        /// </summary>
        public ImageAsset? SelectedBarLImage2
        {
            get => SelectedElement is BarLElement bar &&
                   !string.IsNullOrEmpty(bar.Image2AssetId)
                ? _assets.FindImageById(bar.Image2AssetId)
                : null;
            set => AssignImageToBarL(isFirst: false, value);
        }

        /// <summary>
        /// Назначает одно из изображений BAR_L и пересчитывает габариты.
        /// </summary>
        private void AssignImageToBarL(bool isFirst, ImageAsset? asset)
        {
            if (SelectedElement is not BarLElement bar)
                return;

            string oldId = isFirst ? bar.Image1AssetId : bar.Image2AssetId;
            string newId = asset?.Id ?? "";

            if (oldId == newId)
                return;

            bool wasEmpty = string.IsNullOrEmpty(oldId);
            bool nowEmpty = string.IsNullOrEmpty(newId);

            double width = bar.Width;
            double height = bar.Height;
            double fillWidth = bar.FillWidth;
            double fillHeight = bar.FillHeight;

            var size = asset?.PreviewImage?.Size;

            if (isFirst)
            {
                if (size is { } backgroundSize &&
                    (wasEmpty || width <= 0 || height <= 0))
                {
                    width = backgroundSize.Width;
                    height = backgroundSize.Height;
                }
            }
            else
            {
                if (nowEmpty)
                {
                    fillWidth = 0;
                    fillHeight = 0;
                }
                else if (size is { } fillSize &&
                         (wasEmpty || fillWidth <= 0 || fillHeight <= 0))
                {
                    fillWidth = fillSize.Width;
                    fillHeight = fillSize.Height;
                }
            }

            var command = new ChangeBarLImage(
                bar,
                isFirst,
                oldId,
                newId,
                width,
                height,
                fillWidth,
                fillHeight);

            _history.Execute(command);
            OnPropertyChanged(nameof(SelectedBarLImage1));
            OnPropertyChanged(nameof(SelectedBarLImage2));
        }

        /// <summary>
        /// Варианты типа BAR_S.
        /// </summary>
        public string[] BarSTypeOptions { get; } =
        {
            "Горизонтально",
            "Вертикально",
            "Круговой"
        };

        /// <summary>
        /// Выбранный тип BAR_S.
        /// </summary>
        public int SelectedBarSTypeIndex
        {
            get => SelectedElement is BarSElement bar
                ? (int)bar.BarType
                : 0;
            set
            {
                if (SelectedElement is not BarSElement bar ||
                    value < 0 ||
                    value >= BarSTypeOptions.Length)
                {
                    return;
                }

                var newType = (BarType)value;
                if (bar.BarType == newType)
                    return;

                var command = new ChangeProperty<BarType>(
                    bar,
                    (el, v) => ((BarSElement)el).BarType = v,
                    bar.BarType,
                    newType,
                    nameof(BarSElement.BarType));

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedBarSTypeIndex));
            }
        }

        /// <summary>
        /// Первый цвет BAR_S. Для H/V — часть до значения, для C — остаток.
        /// </summary>
        public ColorAsset? SelectedBarSColor1
        {
            get => SelectedElement is BarSElement bar &&
                   !string.IsNullOrEmpty(bar.Color1AssetId)
                ? _assets.FindColorById(bar.Color1AssetId)
                : null;
            set => AssignColorToBarS(isFirst: true, value);
        }

        /// <summary>
        /// Второй цвет BAR_S. Для H/V — остаток, для C — часть до значения.
        /// </summary>
        public ColorAsset? SelectedBarSColor2
        {
            get => SelectedElement is BarSElement bar &&
                   !string.IsNullOrEmpty(bar.Color2AssetId)
                ? _assets.FindColorById(bar.Color2AssetId)
                : null;
            set => AssignColorToBarS(isFirst: false, value);
        }

        /// <summary>
        /// Назначает один из двух цветов BAR_S.
        /// </summary>
        private void AssignColorToBarS(bool isFirst, ColorAsset? asset)
        {
            if (SelectedElement is not BarSElement bar)
                return;

            string oldId = isFirst ? bar.Color1AssetId : bar.Color2AssetId;
            string newId = asset?.Id ?? "";

            if (oldId == newId)
                return;

            var command = new ChangeProperty<string>(
                bar,
                (el, value) =>
                {
                    var target = (BarSElement)el;
                    if (isFirst)
                        target.Color1AssetId = value;
                    else
                        target.Color2AssetId = value;
                },
                oldId,
                newId,
                isFirst
                    ? nameof(BarSElement.Color1AssetId)
                    : nameof(BarSElement.Color2AssetId));

            _history.Execute(command);
            OnPropertyChanged(nameof(SelectedBarSColor1));
            OnPropertyChanged(nameof(SelectedBarSColor2));
        }

        /// <summary>
        /// Варианты типа шкалы TICKS.
        /// </summary>
        public string[] TicksTypeOptions { get; } =
        {
            "Горизонтально",
            "Вертикально",
            "Круговой"
        };

        /// <summary>
        /// Выбранный тип шкалы TICKS.
        /// </summary>
        public int SelectedTicksTypeIndex
        {
            get => SelectedElement is TicksElement ticks
                ? (int)ticks.ScaleType
                : 0;
            set
            {
                if (SelectedElement is not TicksElement ticks ||
                    value < 0 ||
                    value >= TicksTypeOptions.Length)
                {
                    return;
                }

                var newType = (BarType)value;
                if (ticks.ScaleType == newType)
                    return;

                var command = new ChangeProperty<BarType>(
                    ticks,
                    (el, v) => ((TicksElement)el).ScaleType = v,
                    ticks.ScaleType,
                    newType,
                    nameof(TicksElement.ScaleType));

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedTicksTypeIndex));
            }
        }

        /// <summary>
        /// Применять ли перекраску изображения деления TICKS.
        /// </summary>
        public bool SelectedTicksReColor
        {
            get => SelectedElement is TicksElement ticks && ticks.ReColor;
            set
            {
                if (SelectedElement is not TicksElement ticks ||
                    ticks.ReColor == value)
                {
                    return;
                }

                var command = new ChangeProperty<bool>(
                    ticks,
                    (el, v) => ((TicksElement)el).ReColor = v,
                    ticks.ReColor,
                    value,
                    nameof(TicksElement.ReColor));

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedTicksReColor));
            }
        }

        /// <summary>
        /// Добавлять ли сигнальный поворот к предпросмотру стрелки.
        /// </summary>
        public bool SelectedArrowPreviewEnabled
        {
            get => SelectedElement is ArrowElement arrow && arrow.ShowSignalPreview;
            set
            {
                if (SelectedElement is not ArrowElement arrow ||
                    arrow.ShowSignalPreview == value)
                {
                    return;
                }

                var command = new ChangeProperty<bool>(
                    arrow,
                    (el, v) => ((ArrowElement)el).ShowSignalPreview = v,
                    arrow.ShowSignalPreview,
                    value,
                    nameof(ArrowElement.ShowSignalPreview));

                _history.Execute(command);
                OnPropertyChanged(nameof(SelectedArrowPreviewEnabled));
            }
        }

        /// <summary>
        /// Выбранное изображение текущего элемента.
        /// </summary>
        public ImageAsset? SelectedElementImage
        {
            get => SelectedElement is IImageAssetElement imageElement &&
                   !string.IsNullOrEmpty(imageElement.ImageAssetId)
                ? _assets.FindImageById(imageElement.ImageAssetId)
                : null;
            set => AssignImageToSelectedElement(value);
        }

        /// <summary>
        /// Назначает или заменяет изображение у выделенного элемента.
        /// </summary>
        private void AssignImageToSelectedElement(ImageAsset? asset)
        {
            if (SelectedElement is not IImageAssetElement imageElement)
                return;

            var oldId = imageElement.ImageAssetId;
            var newId = asset?.Id ?? "";

            if (oldId == newId)
                return;

            var size = asset?.PreviewImage?.Size;

            if (SelectedElement is TicksElement ticks)
            {
                var ticksCommand = new ChangeTicksImage(
                    ticks,
                    oldId,
                    newId,
                    size?.Width ?? 0,
                    size?.Height ?? 0);

                _history.Execute(ticksCommand);
                OnPropertyChanged(nameof(SelectedElementImage));
                return;
            }

            if (SelectedElement is BarTElement barT)
            {
                var barTCommand = new ChangeBarTImage(
                    barT,
                    oldId,
                    newId,
                    size?.Width ?? 0,
                    size?.Height ?? 0);

                _history.Execute(barTCommand);
                OnPropertyChanged(nameof(SelectedElementImage));
                return;
            }

            double? naturalWidth = null;
            double? naturalHeight = null;
            double? naturalPivotX = null;
            double? naturalPivotY = null;

            if (size is { } bitmapSize &&
                !string.IsNullOrEmpty(newId) &&
                string.IsNullOrEmpty(oldId))
            {
                naturalWidth = bitmapSize.Width;
                naturalHeight = bitmapSize.Height;

                if (SelectedElement is ArrowElement)
                {
                    naturalPivotX = bitmapSize.Width / 2.0;
                    naturalPivotY = bitmapSize.Height / 2.0;
                }
            }

            var command = new ChangeImageAsset(
                SelectedElement,
                oldId,
                newId,
                naturalWidth,
                naturalHeight,
                naturalPivotX,
                naturalPivotY);

            _history.Execute(command);
            OnPropertyChanged(nameof(SelectedElementImage));
        }

        /// <summary>
        /// Выставляет размер выделенного элемента по натуральному размеру изображения.
        /// </summary>
        public void FitImageSizeToAsset()
        {
            if (SelectedElement is not IImageAssetElement imageElement)
                return;

            var asset = _assets.FindImageById(imageElement.ImageAssetId);
            var size = asset?.PreviewImage?.Size;
            if (size is not { } bitmapSize)
                return;

            var element = SelectedElement;
            if (Math.Abs(element.Width - bitmapSize.Width) < 0.01 &&
                Math.Abs(element.Height - bitmapSize.Height) < 0.01)
            {
                return;
            }

            double? oldXc = null;
            double? oldYc = null;
            double? newXc = null;
            double? newYc = null;

            if (element is ArrowElement arrow)
            {
                double fractionX = element.Width > 0 ? arrow.Xc / element.Width : 0.5;
                double fractionY = element.Height > 0 ? arrow.Yc / element.Height : 0.5;

                oldXc = arrow.Xc;
                oldYc = arrow.Yc;
                newXc = fractionX * bitmapSize.Width;
                newYc = fractionY * bitmapSize.Height;
            }

            var command = new ResizeElement(
                element,
                element.X, element.Y, element.Width, element.Height,
                element.X, element.Y, bitmapSize.Width, bitmapSize.Height,
                oldXc, oldYc, newXc, newYc);

            _history.Execute(command);
        }

        /// <summary>
        /// Выставляет размер BAR_L по натуральному размеру фонового изображения.
        /// </summary>
        public void FitBarLBackgroundToImage()
        {
            if (SelectedElement is not BarLElement barL)
                return;

            var size = _assets.FindImageById(barL.Image1AssetId)?.PreviewImage?.Size;
            if (size is not { } bitmapSize)
                return;

            if (Math.Abs(barL.Width - bitmapSize.Width) < 0.01 &&
                Math.Abs(barL.Height - bitmapSize.Height) < 0.01)
            {
                return;
            }

            var command = new ResizeElement(
                barL,
                barL.X, barL.Y, barL.Width, barL.Height,
                barL.X, barL.Y, bitmapSize.Width, bitmapSize.Height);

            _history.Execute(command);
        }

        /// <summary>
        /// Выставляет размер заливки BAR_L по натуральному размеру изображения.
        /// </summary>
        public void FitBarLFillToImage()
        {
            if (SelectedElement is not BarLElement barL)
                return;

            var size = _assets.FindImageById(barL.Image2AssetId)?.PreviewImage?.Size;
            if (size is not { } bitmapSize)
                return;

            if (Math.Abs(barL.FillWidth - bitmapSize.Width) < 0.01 &&
                Math.Abs(barL.FillHeight - bitmapSize.Height) < 0.01)
            {
                return;
            }

            var command = new ResizeBarLFill(
                barL,
                barL.FillWidth,
                barL.FillHeight,
                bitmapSize.Width,
                bitmapSize.Height);

            _history.Execute(command);
        }

        /// <summary>
        /// Выбранный цвет текущего элемента.
        /// </summary>
        public ColorAsset? SelectedElementColor
        {
            get => SelectedElement is IColorAssetElement colorElement &&
                   !string.IsNullOrEmpty(colorElement.ColorAssetId)
                ? _assets.FindColorById(colorElement.ColorAssetId)
                : null;
            set => AssignColorToSelectedElement(value);
        }

        /// <summary>
        /// Назначает или заменяет цвет у выделенного элемента.
        /// </summary>
        private void AssignColorToSelectedElement(ColorAsset? asset)
        {
            if (SelectedElement is not IColorAssetElement colorElement)
                return;

            var oldId = colorElement.ColorAssetId;
            var newId = asset?.Id ?? "";

            if (oldId == newId)
                return;

            var command = new ChangeProperty<string>(
                SelectedElement,
                (el, value) => ((IColorAssetElement)el).ColorAssetId = value,
                oldId,
                newId,
                "ColorAssetId");

            _history.Execute(command);
            OnPropertyChanged(nameof(SelectedElementColor));
        }

        /// <summary>
        /// Выбранный шрифт текущего элемента.
        /// </summary>
        public FontAsset? SelectedElementFont
        {
            get => SelectedElement is IFontAssetElement fontElement &&
                   !string.IsNullOrEmpty(fontElement.FontAssetId)
                ? _assets.FindFontById(fontElement.FontAssetId)
                : null;
            set => AssignFontToSelectedElement(value);
        }

        /// <summary>
        /// Назначает или заменяет шрифт у выделенного элемента.
        /// </summary>
        private void AssignFontToSelectedElement(FontAsset? asset)
        {
            if (SelectedElement is not IFontAssetElement fontElement)
                return;

            var oldId = fontElement.FontAssetId;
            var newId = asset?.Id ?? "";

            if (oldId == newId)
                return;

            var command = new ChangeProperty<string>(
                SelectedElement,
                (el, value) =>
                {
                    ((IFontAssetElement)el).FontAssetId = value;
                    FitAutoSizedElement(el);
                },
                oldId,
                newId,
                "FontAssetId");

            _history.Execute(command);
            OnPropertyChanged(nameof(SelectedElementFont));
        }
    }
}
