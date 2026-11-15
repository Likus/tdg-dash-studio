// ============================================================================
// EditorViewModel.cs
// ============================================================================
// Управляет выделением элементов, их свойствами и манипуляциями на холсте.
// 
// Автор: Likus
// 14.11.2026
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
    /// <summary>
    /// Управляет состоянием редактора: выделение, свойства элементов, добавление/удаление.
    /// </summary>
    public class EditorViewModel : ObservableObject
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
                SelectedElement = null;
        }

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {

            if (e.Action == NotifyCollectionChangedAction.Remove && SelectedElement is not null && e.OldItems != null && e.OldItems.Contains(SelectedElement))
                SelectedElement = null;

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

        /// <summary>
        /// Разбирает число и проверяет, что оно конечное и не выходит за лимит.
        /// </summary>
        private static bool TryParseFinite(string rawValue, double limit, out double value)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            return double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out value) &&
                   !double.IsNaN(value) &&
                   !double.IsInfinity(value) &&
                   Math.Abs(value) <= limit;
        }

        public void MoveElementUp()
        {
            if (SelectedElement == null) return;
            
            int currentIndex = _editor.Elements.IndexOf(SelectedElement);
            if (currentIndex <= 0) return;

            var command = new ReorderElement(
                _editor, 
                SelectedElement, 
                currentIndex, 
                moveUp: true
            );
            
            _history.Execute(command);
        }

        public void MoveElementDown()
        {
            if (SelectedElement == null) return;
            
            int currentIndex = _editor.Elements.IndexOf(SelectedElement);
            if (currentIndex >= _editor.Elements.Count - 1) return;

            var command = new ReorderElement(
                _editor, 
                SelectedElement, 
                currentIndex, 
                moveUp: false
            );
            
            _history.Execute(command);
        }

        public async Task RemoveElementAsync()
        {
            if (SelectedElement == null) return;
            if (await _dialogService.ShowConfirmAsync("Удалить элемент", $"Вы уверены, что хотите удалить \"{SelectedElement.Name}\"?"))
            {
                var command = new DeleteElement(_editor, SelectedElement);
                _history.Execute(command);
                SelectedElement = null;
            }
        }

        /// <summary>
        /// Копирует выделенный элемент в буфер обмена редактора.
        /// </summary>
        public void CopySelectedElement()
        {
            if (SelectedElement == null)
                return;

            _clipboardElement = ElementCloner.Clone(SelectedElement);
            _pasteCount = 0;

            _notificationService.ShowInfo($"\"{SelectedElement.Name}\" скопирован");
        }

        /// <summary>
        /// Вставляет элемент из буфера со смещением от оригинала.
        /// </summary>
        public void PasteElement()
        {
            if (_clipboardElement == null)
            {
                _notificationService.ShowInfo("Буфер обмена пуст");
                return;
            }

            var copy = ElementCloner.Clone(_clipboardElement);
            _pasteCount++;

            copy.Name = $"{_clipboardElement.Name} копия";
            copy.Page = _editor.CurrentPage;
            copy.X += 10 * _pasteCount;
            copy.Y += 10 * _pasteCount;

            _history.Execute(new AddElement(_editor, copy));
            SelectedElement = copy;
        }

        /// <summary>
        /// Создаёт дубликат выделенного элемента со смещением.
        /// </summary>
        public void DuplicateSelectedElement()
        {
            if (SelectedElement == null)
                return;

            var original = SelectedElement;
            var copy = ElementCloner.Clone(original);

            copy.Name = $"{original.Name} копия";
            copy.X += 10;
            copy.Y += 10;

            _history.Execute(new AddElement(_editor, copy));
            SelectedElement = copy;
        }

        public void AddElementOfType(ElementType type)
        {
            var descriptor = _typeRegistry.GetDescriptor(type);

            if (!descriptor.IsImplemented)
            {
                _notificationService.ShowInfo($"{descriptor.DisplayName}: в разработке");
                return;
            }

            Element newElement = type switch
            {
                ElementType.Rectangle => new RectangleElement(),
                ElementType.Image => new ImageElement(),
                ElementType.Pictogram => new PictogramElement(),
                ElementType.Text => new TextElement(),
                ElementType.Digit => new DigitElement(),
                ElementType.Arrow => new ArrowElement(),
                ElementType.BarT => new BarTElement(),
                ElementType.BarL => new BarLElement(),
                ElementType.BarS => new BarSElement(),
                ElementType.Ticks => new TicksElement(),
                _ => throw new InvalidOperationException($"Тип {type} ещё не реализован.")
            };

            int offset = (_editor.Elements.Count % 10) * 20;

            newElement.Name = $"{descriptor.DisplayName} {_editor.Elements.Count + 1}";
            newElement.X = 100 + offset;
            newElement.Y = 100 + offset;
            newElement.Width = descriptor.DefaultWidth;
            newElement.Height = descriptor.DefaultHeight;
            newElement.Page = _editor.CurrentPage;

            if (newElement is RectangleElement rectangle)
            {
                rectangle.FillMode = RectangleFillMode.Solid;
                rectangle.ColorAssetId = "";
            }

            if (newElement is ArrowElement arrow)
            {
                arrow.Xc = arrow.Width / 2.0;
                arrow.Yc = arrow.Height / 2.0;
            }

            var command = new AddElement(_editor, newElement);
            _history.Execute(command);
            SelectedElement = newElement;
        }

        public void AddRectangle() => AddElementOfType(ElementType.Rectangle);
    }
}