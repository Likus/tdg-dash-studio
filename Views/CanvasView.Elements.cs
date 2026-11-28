// ============================================================================
// CanvasView.Elements.cs
// ============================================================================
// Часть partial-класса CanvasView: создание, синхронизация и обновление
// визуалов элементов на холсте.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Fonts;
using tdg_dash_studio.Services.Rendering;
using tdg_dash_studio.ViewModels;
using tdg_dash_studio.Views.Components;
using AvaloniaTextAlignment = Avalonia.Media.TextAlignment;
using ModelTextAlignment = tdg_dash_studio.Models.TextAlignment;

namespace tdg_dash_studio.Views
{
    public partial class CanvasView : UserControl
    {
        /// <summary>
        /// Полностью перерисовывает элементы на холсте.
        /// </summary>
        private void RedrawElements()
        {
            if (_viewModel == null) return;

            HideSnapGuides();

            ElementsCanvas.Children.Clear();
            ElementsCanvas.Children.Add(GridLayer);
            EnsureMarquee();
            _elementVisuals.Clear();
            _digitPreviewTexts.Clear();

            var currentPage = _viewModel.Editor.CurrentPage;

            foreach (var element in OrderForDisplay(
                         _viewModel.Editor.Elements.Where(
                             item => item.Page == currentPage)))
            {
                var visual = CreateElementVisual(element);
                ElementsCanvas.Children.Add(visual);
                _elementVisuals[element] = visual;
            }

            ElementsCanvas.Children.Add(_snapGuideX);
            ElementsCanvas.Children.Add(_snapGuideY);

            ElementsCanvas.Children.Remove(SelectionFrameControl);
            ElementsCanvas.Children.Add(SelectionFrameControl);
            BarTImageFrameControl.IsVisible = false;
            ElementsCanvas.Children.Remove(BarTImageFrameControl);
            ElementsCanvas.Children.Add(BarTImageFrameControl);
            BarLFillFrameControl.IsVisible = false;
            ElementsCanvas.Children.Remove(BarLFillFrameControl);
            ElementsCanvas.Children.Add(BarLFillFrameControl);
            AddArrowGuideToCanvas();

            ApplyChromeVisibility();
        }

        /// <summary>
        /// Приводит визуалы холста к текущей странице без полной
        /// перерисовки: удаляет лишние, создаёт недостающие и
        /// восстанавливает порядок z-order.
        /// </summary>
        private void SyncElementVisuals()
        {
            if (_viewModel == null) return;

            HideSnapGuides();

            var pageElements = OrderForDisplay(
                    _viewModel.Editor.Elements.Where(
                        element => element.Page == _viewModel.Editor.CurrentPage))
                .ToList();

            var pageSet = pageElements.ToHashSet();

            foreach (var element in _elementVisuals.Keys
                         .Where(element => !pageSet.Contains(element))
                         .ToList())
            {
                if (_elementVisuals.Remove(element, out var staleVisual))
                    ElementsCanvas.Children.Remove(staleVisual);

                if (element is DigitElement digit)
                    _digitPreviewTexts.Remove(digit);
            }

            // Убираем визуалы из Canvas и вставляем заново в порядке
            // коллекции: так z-order совпадает с порядком элементов.
            foreach (var visual in _elementVisuals.Values)
                ElementsCanvas.Children.Remove(visual);

            int insertIndex = ElementsCanvas.Children.IndexOf(GridLayer) + 1;

            foreach (var element in pageElements)
            {
                if (!_elementVisuals.TryGetValue(element, out var visual))
                {
                    visual = CreateElementVisual(element);
                    _elementVisuals[element] = visual;
                }

                ElementsCanvas.Children.Insert(insertIndex++, visual);
            }

            ApplyChromeVisibility();
        }

        /// <summary>
        /// Обновляет визуальное представление элемента при изменении его свойств.
        /// Вызывается при правках из панели свойств, а позже — при перетаскивании.
        /// </summary>
        private void OnElementChanged(object? sender, ElementChangedEventArgs e)
        {
            var element = e.Element;
            if (!_elementVisuals.TryGetValue(element, out var visual)) return;

            if (element is ImageElement &&
                e.PropertyName is nameof(ImageElement.IsTemplateOverlay)
                    or nameof(ImageElement.OverlayAboveAll)
                    or nameof(ImageElement.OverlayHidden))
            {
                visual.Opacity = GetElementOpacity(element);
                SyncElementVisuals();
                return;
            }

            bool allProperties = string.IsNullOrEmpty(e.PropertyName);

            // Сигнальный поворот ARROW меняет общий угол картинки,
            // хотя сами поля не являются геометрией.
            bool arrowAngleChanged = element is ArrowElement &&
                e.PropertyName is nameof(ArrowElement.ShowSignalPreview)
                    or nameof(ArrowElement.FirstAngle)
                    or nameof(ArrowElement.LastAngle)
                    or nameof(ArrowElement.FirstInput)
                    or nameof(ArrowElement.LastInput)
                    or nameof(ArrowElement.PreviewInput);

            bool geometryChanged = allProperties ||
                IsGeometryProperty(e.PropertyName) ||
                arrowAngleChanged;
            bool stateChanged = allProperties ||
                e.PropertyName is nameof(Element.EnableExpression)
                    or nameof(Element.IsEnabledByExpression);
            bool nameChanged = allProperties ||
                e.PropertyName == nameof(Element.Name);

            // Свойства, не влияющие на внешний вид, не должны
            // пересобирать визуал (например, служебный HasBrokenAssets).
            if (!geometryChanged && !stateChanged && !nameChanged &&
                !AffectsChildVisual(element, e.PropertyName))
            {
                return;
            }

            if (geometryChanged)
            {
                var bounds = ElementGeometry.GetBounds(element);
                visual.Width = bounds.Width;
                visual.Height = bounds.Height;
                Canvas.SetLeft(visual, bounds.X);
                Canvas.SetTop(visual, bounds.Y);

                visual.RenderTransform = new RotateTransform(
                    ElementVisualFactory.GetDisplayRotation(
                        element,
                        _isPreviewMode));
                visual.RenderTransformOrigin = ElementVisualFactory.GetRotationOrigin(element);
            }

            if (nameChanged &&
                visual.Child is TextBlock text &&
                element is not ImageElement &&
                element is not PictogramElement &&
                element is not TextElement &&
                element is not DigitElement &&
                element is not ArrowElement)
            {
                text.Text = element.Name;
            }

            if (element is ImageElement imageElement &&
                e.PropertyName == nameof(ImageElement.ImageAssetId))
            {
                visual.Child = _visualFactory?.CreateChild(imageElement);
            }

            if (element is ArrowElement arrowElement &&
                e.PropertyName == nameof(ArrowElement.ImageAssetId))
            {
                visual.Child = _visualFactory?.CreateChild(arrowElement);
            }

            if (element is BarTElement barTElement &&
                (e.PropertyName == nameof(BarTElement.ImageAssetId) ||
                 e.PropertyName == nameof(BarTElement.ColorAssetId) ||
                 e.PropertyName == nameof(BarTElement.ReColor) ||
                 e.PropertyName == nameof(BarTElement.Orientation) ||
                 e.PropertyName == nameof(BarTElement.Range) ||
                 e.PropertyName == nameof(BarTElement.ImageWidth) ||
                 e.PropertyName == nameof(BarTElement.ImageHeight) ||
                 e.PropertyName == nameof(BarTElement.ImageRotation) ||
                 e.PropertyName == nameof(BarTElement.PreviewInput) ||
                 e.PropertyName == nameof(BarTElement.FirstInput) ||
                 e.PropertyName == nameof(BarTElement.LastInput) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = _visualFactory?.CreateChild(barTElement);
            }

            if (element is BarLElement barLElement &&
                (e.PropertyName == nameof(BarLElement.Image1AssetId) ||
                 e.PropertyName == nameof(BarLElement.Image2AssetId) ||
                 e.PropertyName == nameof(BarLElement.Orientation) ||
                 e.PropertyName == nameof(BarLElement.PreviewInput) ||
                 e.PropertyName == nameof(BarLElement.FirstInput) ||
                 e.PropertyName == nameof(BarLElement.LastInput) ||
                 e.PropertyName == nameof(BarLElement.FillWidth) ||
                 e.PropertyName == nameof(BarLElement.FillHeight) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = _visualFactory?.CreateChild(barLElement);
            }

            if (element is BarSElement barSElement &&
                (e.PropertyName == nameof(BarSElement.BarType) ||
                 e.PropertyName == nameof(BarSElement.FirstAngle) ||
                 e.PropertyName == nameof(BarSElement.LastAngle) ||
                 e.PropertyName == nameof(BarSElement.Color1AssetId) ||
                 e.PropertyName == nameof(BarSElement.Color2AssetId) ||
                 e.PropertyName == nameof(BarSElement.PreviewInput) ||
                 e.PropertyName == nameof(BarSElement.FirstInput) ||
                 e.PropertyName == nameof(BarSElement.LastInput) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = _visualFactory?.CreateChild(barSElement);
            }

            if (element is TicksElement ticksElement &&
                (e.PropertyName == nameof(TicksElement.ScaleType) ||
                 e.PropertyName == nameof(TicksElement.Yc) ||
                 e.PropertyName == nameof(TicksElement.FirstValue) ||
                 e.PropertyName == nameof(TicksElement.LastValue) ||
                 e.PropertyName == nameof(TicksElement.Divider) ||
                 e.PropertyName == nameof(TicksElement.ImageAssetId) ||
                 e.PropertyName == nameof(TicksElement.ImageWidth) ||
                 e.PropertyName == nameof(TicksElement.ImageHeight) ||
                 e.PropertyName == nameof(TicksElement.ColorAssetId) ||
                 e.PropertyName == nameof(TicksElement.ReColor)))
            {
                visual.Child = _visualFactory?.CreateChild(ticksElement);
            }

            if (element is PictogramElement pictogram &&
                (e.PropertyName == nameof(PictogramElement.ImageAssetId) ||
                 e.PropertyName == nameof(PictogramElement.ColorAssetId)))
            {
                visual.Child = _visualFactory?.CreateChild(pictogram);
            }

            if (element is TextElement textElement &&
                (e.PropertyName == nameof(TextElement.Text) ||
                 e.PropertyName == nameof(TextElement.FontAssetId) ||
                 e.PropertyName == nameof(TextElement.ColorAssetId) ||
                 e.PropertyName == nameof(TextElement.FontSize) ||
                 e.PropertyName == nameof(TextElement.Alignment) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                visual.Child = _visualFactory?.CreateChild(textElement);
            }

            if (element is DigitElement digitElement &&
                (e.PropertyName == nameof(DigitElement.FontAssetId) ||
                 e.PropertyName == nameof(DigitElement.ColorAssetId) ||
                 e.PropertyName == nameof(DigitElement.FontSize) ||
                 e.PropertyName == nameof(DigitElement.Alignment) ||
                 e.PropertyName == nameof(DigitElement.Dps) ||
                 e.PropertyName == nameof(DigitElement.Format) ||
                 e.PropertyName == nameof(DigitElement.Input) ||
                 e.PropertyName == nameof(DigitElement.PreviewValue) ||
                 e.PropertyName == nameof(Element.Width) ||
                 e.PropertyName == nameof(Element.Height)))
            {
                if (_visualFactory?.CreateDigitVisual(digitElement, out string digitText) is { } digitVisual)
                {
                    _digitPreviewTexts[digitElement] = digitText;
                    visual.Child = digitVisual;
                }
            }

            if (e.PropertyName == nameof(RectangleElement.ColorAssetId) ||
                e.PropertyName == nameof(RectangleElement.SecondaryColorAssetId) ||
                e.PropertyName == nameof(RectangleElement.FillMode))
            {
                if (element is RectangleElement rectangle)
                {
                    visual.Background = _visualFactory?.CreateRectangleBackground(rectangle) ?? Brushes.Transparent;
                }
            }

            ApplyElementVisualState(element, visual);

            if (_viewModel?.EditorVM.SelectedElement == element)
                UpdateSelectionFrame();
        }

        private static bool IsGeometryProperty(string? propertyName) =>
            propertyName is nameof(Element.X)
                or nameof(Element.Y)
                or nameof(Element.Width)
                or nameof(Element.Height)
                or nameof(IRotatable.Rotation)
                or nameof(ArrowElement.Xc)
                or nameof(ArrowElement.Yc);

        /// <summary>
        /// Свойства, из-за которых нужно пересобрать содержимое визуала,
        /// а не только его рамку.
        /// </summary>
        private static bool AffectsChildVisual(
            Element element,
            string? propertyName) => element switch
        {
            ImageElement => propertyName == nameof(ImageElement.ImageAssetId),
            ArrowElement => propertyName == nameof(ArrowElement.ImageAssetId),
            PictogramElement => propertyName is nameof(PictogramElement.ImageAssetId)
                or nameof(PictogramElement.ColorAssetId),
            TextElement => propertyName is nameof(TextElement.Text)
                or nameof(TextElement.FontAssetId)
                or nameof(TextElement.ColorAssetId)
                or nameof(TextElement.FontSize)
                or nameof(TextElement.Alignment)
                or nameof(Element.Width)
                or nameof(Element.Height),
            DigitElement => propertyName is nameof(DigitElement.FontAssetId)
                or nameof(DigitElement.ColorAssetId)
                or nameof(DigitElement.FontSize)
                or nameof(DigitElement.Alignment)
                or nameof(DigitElement.Dps)
                or nameof(DigitElement.Format)
                or nameof(DigitElement.Input)
                or nameof(DigitElement.PreviewValue)
                or nameof(Element.Width)
                or nameof(Element.Height),
            BarTElement => propertyName is nameof(BarTElement.ImageAssetId)
                or nameof(BarTElement.ColorAssetId)
                or nameof(BarTElement.ReColor)
                or nameof(BarTElement.Orientation)
                or nameof(BarTElement.Range)
                or nameof(BarTElement.ImageWidth)
                or nameof(BarTElement.ImageHeight)
                or nameof(BarTElement.ImageRotation)
                or nameof(BarTElement.PreviewInput)
                or nameof(BarTElement.FirstInput)
                or nameof(BarTElement.LastInput)
                or nameof(Element.Width)
                or nameof(Element.Height),
            BarLElement => propertyName is nameof(BarLElement.Image1AssetId)
                or nameof(BarLElement.Image2AssetId)
                or nameof(BarLElement.Orientation)
                or nameof(BarLElement.PreviewInput)
                or nameof(BarLElement.FirstInput)
                or nameof(BarLElement.LastInput)
                or nameof(BarLElement.FillWidth)
                or nameof(BarLElement.FillHeight)
                or nameof(Element.Width)
                or nameof(Element.Height),
            BarSElement => propertyName is nameof(BarSElement.BarType)
                or nameof(BarSElement.FirstAngle)
                or nameof(BarSElement.LastAngle)
                or nameof(BarSElement.Color1AssetId)
                or nameof(BarSElement.Color2AssetId)
                or nameof(BarSElement.PreviewInput)
                or nameof(BarSElement.FirstInput)
                or nameof(BarSElement.LastInput)
                or nameof(Element.Width)
                or nameof(Element.Height),
            TicksElement => propertyName is nameof(TicksElement.ScaleType)
                or nameof(TicksElement.Yc)
                or nameof(TicksElement.FirstValue)
                or nameof(TicksElement.LastValue)
                or nameof(TicksElement.Divider)
                or nameof(TicksElement.ImageAssetId)
                or nameof(TicksElement.ImageWidth)
                or nameof(TicksElement.ImageHeight)
                or nameof(TicksElement.ColorAssetId)
                or nameof(TicksElement.ReColor),
            RectangleElement => propertyName is nameof(RectangleElement.ColorAssetId)
                or nameof(RectangleElement.SecondaryColorAssetId)
                or nameof(RectangleElement.FillMode),
            _ => false
        };
    }
}
