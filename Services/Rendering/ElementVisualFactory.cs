// ============================================================================
// ElementVisualFactory.cs
// ============================================================================
// Создание визуальных представлений элементов холста.
// CanvasView отвечает за выделение, перетаскивание и служебную графику,
// а внешний вид элементов собирается здесь.
//
// Автор: Likus
// 29.11.2026
// ============================================================================

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services.Fonts;
using AvaloniaTextAlignment = Avalonia.Media.TextAlignment;
using ModelTextAlignment = tdg_dash_studio.Models.TextAlignment;

namespace tdg_dash_studio.Services.Rendering
{
    /// <summary>
    /// Собирает Controls для элементов панели по их модели.
    /// </summary>
    internal sealed class ElementVisualFactory
    {
        private readonly AssetLibrary _assets;

        public ElementVisualFactory(AssetLibrary assets)
        {
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
        }

        /// <summary>
        /// Создаёт содержимое элемента. Для RECTANGLE возвращает null:
        /// заливка задаётся фоном рамки.
        /// </summary>
        public Control? CreateChild(Element element) => element switch
        {
            ImageElement image => CreateImageVisual(image),
            PictogramElement pictogram => CreatePictogramVisual(pictogram),
            TextElement text => CreateTextVisual(text),
            ArrowElement arrow => CreateArrowVisual(arrow),
            BarTElement barT => CreateBarTVisual(barT),
            BarLElement barL => CreateBarLVisual(barL),
            BarSElement barS => CreateBarSVisual(barS),
            TicksElement ticks => CreateTicksVisual(ticks),
            _ => null
        };

        /// <summary>
        /// Создаёт визуал DIGT и возвращает текст предпросмотра.
        /// </summary>
        public Control CreateDigitVisual(DigitElement element, out string text)
        {
            text = DigitPreviewService.Format(element);
            var fontAsset = _assets.FindFontById(element.FontAssetId);
            var colorAsset = _assets.FindColorById(element.ColorAssetId);

            if (fontAsset is not null)
            {
                var bitmap = TextBitmapCache.Get(
                    fontAsset,
                    text,
                    element.FontSize,
                    colorAsset);

                if (bitmap is not null)
                {
                    return new Image
                    {
                        Source = bitmap,
                        // Не растягиваем глифы: при смене значения ширина
                        // элемента пересчитывается, а пропорции текста
                        // должны оставаться неизменными.
                        Stretch = Stretch.Uniform,
                        HorizontalAlignment = element.Alignment switch
                        {
                            ModelTextAlignment.Center => HorizontalAlignment.Center,
                            ModelTextAlignment.Right => HorizontalAlignment.Right,
                            _ => HorizontalAlignment.Left
                        },
                        VerticalAlignment = VerticalAlignment.Top,
                        IsHitTestVisible = false
                    };
                }
            }

            return new TextBlock
            {
                Text = text,
                FontFamily = fontAsset?.FontFamily ?? FontFamily.Default,
                FontSize = Math.Max(1, element.FontSize),
                Foreground = colorAsset?.Brush ?? Brushes.White,
                TextAlignment = element.Alignment switch
                {
                    ModelTextAlignment.Center => AvaloniaTextAlignment.Center,
                    ModelTextAlignment.Right => AvaloniaTextAlignment.Right,
                    _ => AvaloniaTextAlignment.Left
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
                TextWrapping = TextWrapping.NoWrap,
                IsHitTestVisible = false
            };
        }

        /// <summary>
        /// Заливка прямоугольника с учётом градиента.
        /// </summary>
        public IBrush CreateRectangleBackground(RectangleElement element)
        {
            var primaryBrush = GetBrushFromAssetId(element.ColorAssetId);

            if (element.FillMode == RectangleFillMode.Solid)
                return primaryBrush;

            var secondaryBrush = GetBrushFromAssetId(element.SecondaryColorAssetId);

            if (secondaryBrush is not SolidColorBrush secondarySolid)
                return primaryBrush;

            var gradient = new LinearGradientBrush();
            var color1 = ((SolidColorBrush)primaryBrush).Color;
            var color2 = secondarySolid.Color;

            gradient.GradientStops.Add(new GradientStop(color1, 0.0));
            gradient.GradientStops.Add(new GradientStop(color2, 1.0));

            if (element.FillMode == RectangleFillMode.VerticalGradient)
            {
                gradient.StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative);
                gradient.EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative);
            }
            else if (element.FillMode == RectangleFillMode.HorizontalGradient)
            {
                gradient.StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative);
                gradient.EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative);
            }

            return gradient;
        }

        /// <summary>
        /// Угол отображения с учётом сигнального предпросмотра ARROW.
        /// </summary>
        public static double GetDisplayRotation(
            Element element,
            bool showSignalPreview = false) => element switch
        {
            ArrowElement arrow => ArrowPreviewService.GetDisplayAngle(
                arrow,
                showSignalPreview),
            IRotatable rotatable => rotatable.Rotation,
            _ => 0
        };

        /// <summary>
        /// Точка вращения внутри рамки элемента.
        /// </summary>
        public static RelativePoint GetRotationOrigin(Element element)
        {
            if (element is ArrowElement arrow &&
                arrow.Width > 0 &&
                arrow.Height > 0)
            {
                return new RelativePoint(
                    arrow.Xc / arrow.Width,
                    arrow.Yc / arrow.Height,
                    RelativeUnit.Relative);
            }

            return new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        }

        private Control CreateImageVisual(ImageElement element)
        {
            var asset = _assets.FindImageById(element.ImageAssetId);

            if (asset?.PreviewImage is { } bitmap)
            {
                return new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }

            return NoImage();
        }

        private Control CreateArrowVisual(ArrowElement element)
        {
            var asset = _assets.FindImageById(element.ImageAssetId);

            if (asset?.PreviewImage is { } bitmap)
            {
                return new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }

            return NoImage();
        }

        private Control CreateBarTVisual(BarTElement element)
        {
            var asset = _assets.FindImageById(element.ImageAssetId);

            if (asset?.PreviewImage is not { } bitmap)
                return NoImage();

            var colorAsset = _assets.FindColorById(element.ColorAssetId);
            Control imageVisual;
            double imageWidth = element.ImageWidth > 0
                ? element.ImageWidth
                : bitmap.Size.Width;
            double imageHeight = element.ImageHeight > 0
                ? element.ImageHeight
                : bitmap.Size.Height;

            if (element.ReColor && colorAsset?.Brush is { } brush)
            {
                imageVisual = new Border
                {
                    Width = imageWidth,
                    Height = imageHeight,
                    Background = brush,
                    OpacityMask = new ImageBrush
                    {
                        Source = bitmap,
                        Stretch = Stretch.Fill
                    },
                    IsHitTestVisible = false
                };
            }
            else
            {
                imageVisual = new Image
                {
                    Source = bitmap,
                    Width = imageWidth,
                    Height = imageHeight,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }

            imageVisual.RenderTransform = new RotateTransform(element.ImageRotation);
            imageVisual.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

            double progress = RangePreviewService.GetProgress(element);
            var (markerLeft, markerTop) = element.GetImageTopLeft(progress);
            var bounds = ElementGeometry.GetBounds(element);

            var canvas = new Canvas
            {
                Width = bounds.Width,
                Height = bounds.Height,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(imageVisual, markerLeft - bounds.X);
            Canvas.SetTop(imageVisual, markerTop - bounds.Y);
            canvas.Children.Add(imageVisual);
            return canvas;
        }

        private Control CreateBarLVisual(BarLElement element)
        {
            var image1 = _assets.FindImageById(element.Image1AssetId)?.PreviewImage;
            var image2 = _assets.FindImageById(element.Image2AssetId)?.PreviewImage;

            if (image1 is null && image2 is null)
                return NoImage();

            var canvas = new Canvas
            {
                Width = element.Width,
                Height = element.Height,
                IsHitTestVisible = false
            };

            if (image1 is not null)
            {
                var background = new Image
                {
                    Source = image1,
                    Width = element.Width,
                    Height = element.Height,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };

                Canvas.SetLeft(background, 0);
                Canvas.SetTop(background, 0);
                canvas.Children.Add(background);
            }

            if (image2 is not null)
            {
                double progress = RangePreviewService.GetProgress(element);
                double fillWidth = element.FillWidth > 0
                    ? element.FillWidth
                    : image2.Size.Width;
                double fillHeight = element.FillHeight > 0
                    ? element.FillHeight
                    : image2.Size.Height;

                var fill = new Image
                {
                    Source = image2,
                    Width = fillWidth,
                    Height = fillHeight,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };

                fill.Clip = element.Orientation == BarOrientation.Horizontal
                    ? new RectangleGeometry(new Rect(0, 0, fillWidth * progress, fillHeight))
                    : new RectangleGeometry(
                        new Rect(0, fillHeight * (1 - progress), fillWidth, fillHeight * progress));

                Canvas.SetLeft(fill, 0);
                Canvas.SetTop(fill, 0);
                canvas.Children.Add(fill);
            }

            return canvas;
        }

        private Control CreateBarSVisual(BarSElement element)
        {
            IBrush color1 = _assets.FindColorById(element.Color1AssetId)?.Brush
                ?? new SolidColorBrush(Color.Parse("#4A90E2"));
            IBrush color2 = _assets.FindColorById(element.Color2AssetId)?.Brush
                ?? new SolidColorBrush(Color.Parse("#3A3A3A"));

            double thickness = Math.Max(1, element.Width);
            double size = Math.Max(1, element.Height);
            double progress = RangePreviewService.GetProgress(element);

            if (element.BarType == BarType.Circular)
            {
                double outerRadius = size;
                double canvasSize = outerRadius * 2.0;
                double center = outerRadius;

                var canvas = new Canvas
                {
                    Width = canvasSize,
                    Height = canvasSize,
                    IsHitTestVisible = false
                };

                if (element.LastAngle < element.FirstAngle)
                    return canvas;

                double sweep = Math.Clamp(
                    element.LastAngle - element.FirstAngle,
                    -359.999,
                    359.999);

                if (Math.Abs(sweep) >= 0.01)
                {
                    double valueSweep = sweep * progress;
                    double remainingSweep = sweep - valueSweep;
                    bool invertedInput = element.LastInput < element.FirstInput;
                    IBrush valueBrush = invertedInput ? color1 : color2;
                    IBrush remainderBrush = invertedInput ? color2 : color1;

                    double arcThickness = Math.Clamp(
                        thickness,
                        1,
                        Math.Max(1, size * 2.0 - 1.0));
                    double arcRadius = Math.Max(
                        0.5,
                        size - arcThickness / 2.0);

                    if (Math.Abs(valueSweep) >= 0.01)
                    {
                        canvas.Children.Add(CreateArcVisual(
                            center, center, arcRadius,
                            element.FirstAngle, valueSweep,
                            arcThickness, valueBrush));
                    }

                    if (Math.Abs(remainingSweep) >= 0.01)
                    {
                        canvas.Children.Add(CreateArcVisual(
                            center, center, arcRadius,
                            element.FirstAngle + valueSweep,
                            remainingSweep, arcThickness, remainderBrush));
                    }
                }

                return canvas;
            }

            if (element.BarType == BarType.Horizontal)
            {
                var canvas = new Canvas
                {
                    Width = size,
                    Height = thickness,
                    IsHitTestVisible = false
                };

                double valueWidth = size * progress;
                double remainingWidth = size - valueWidth;

                if (valueWidth > 0)
                {
                    canvas.Children.Add(new Rectangle
                    {
                        Width = valueWidth,
                        Height = thickness,
                        Fill = color1,
                        IsHitTestVisible = false
                    });
                }

                if (remainingWidth > 0)
                {
                    var remaining = new Rectangle
                    {
                        Width = remainingWidth,
                        Height = thickness,
                        Fill = color2,
                        IsHitTestVisible = false
                    };

                    Canvas.SetLeft(remaining, valueWidth);
                    canvas.Children.Add(remaining);
                }

                return canvas;
            }

            var vertical = new Canvas
            {
                Width = thickness,
                Height = size,
                IsHitTestVisible = false
            };

            double valueHeight = size * progress;
            double remainingHeight = size - valueHeight;

            if (remainingHeight > 0)
            {
                vertical.Children.Add(new Rectangle
                {
                    Width = thickness,
                    Height = remainingHeight,
                    Fill = color2,
                    IsHitTestVisible = false
                });
            }

            if (valueHeight > 0)
            {
                var fill = new Rectangle
                {
                    Width = thickness,
                    Height = valueHeight,
                    Fill = color1,
                    IsHitTestVisible = false
                };

                Canvas.SetTop(fill, remainingHeight);
                vertical.Children.Add(fill);
            }

            return vertical;
        }

        private static Path CreateArcVisual(
            double centerX,
            double centerY,
            double radius,
            double startAngle,
            double sweep,
            double thickness,
            IBrush brush)
        {
            var figure = new PathFigure
            {
                StartPoint = PointOnCircle(centerX, centerY, radius, startAngle),
                IsClosed = false,
                IsFilled = false
            };

            figure.Segments!.Add(new ArcSegment
            {
                Point = PointOnCircle(centerX, centerY, radius, startAngle + sweep),
                Size = new Size(radius, radius),
                IsLargeArc = Math.Abs(sweep) > 180.0,
                SweepDirection = sweep >= 0
                    ? SweepDirection.Clockwise
                    : SweepDirection.CounterClockwise
            });

            var geometry = new PathGeometry();
            geometry.Figures!.Add(figure);

            return new Path
            {
                Data = geometry,
                Stroke = brush,
                StrokeThickness = thickness,
                StrokeLineCap = PenLineCap.Flat,
                IsHitTestVisible = false
            };
        }

        private static Point PointOnCircle(
            double centerX,
            double centerY,
            double radius,
            double angleDegrees)
        {
            double radians = angleDegrees * Math.PI / 180.0;
            return new Point(
                centerX + Math.Sin(radians) * radius,
                centerY - Math.Cos(radians) * radius);
        }

        private Control CreateTicksVisual(TicksElement element)
        {
            var asset = _assets.FindImageById(element.ImageAssetId);
            if (asset?.PreviewImage is not { } bitmap)
                return NoImage();

            double imageWidth = element.ImageWidth > 0
                ? element.ImageWidth
                : bitmap.Size.Width;
            double imageHeight = element.ImageHeight > 0
                ? element.ImageHeight
                : bitmap.Size.Height;

            IBrush? tintBrush = element.ReColor
                ? _assets.FindColorById(element.ColorAssetId)?.Brush
                : null;

            var bounds = ElementGeometry.GetBounds(element);
            var canvas = new Canvas
            {
                Width = bounds.Width,
                Height = bounds.Height,
                IsHitTestVisible = false
            };

            int divider = element.Divider;
            if (divider < 1)
                return canvas;

            double radius = Math.Max(1, element.Yc);
            double centerX = bounds.Width / 2.0;
            double centerY = bounds.Height / 2.0;
            double firstX = element.X - bounds.X;
            double firstY = element.Y - bounds.Y;
            double span = element.LastValue - element.FirstValue;

            for (int i = 0; i <= divider; i++)
            {
                double t = i / (double)divider;
                var tick = CreateTickVisual(asset, imageWidth, imageHeight, tintBrush);

                double x;
                double y;
                double rotation;

                if (element.ScaleType == BarType.Circular)
                {
                    double angle = element.FirstValue +
                                   (element.LastValue - element.FirstValue) * t;
                    double radians = angle * Math.PI / 180.0;
                    double tickRadius = Math.Max(0, radius - imageHeight / 2.0);

                    x = centerX + Math.Sin(radians) * tickRadius;
                    y = centerY - Math.Cos(radians) * tickRadius;
                    rotation = angle;
                }
                else if (element.ScaleType == BarType.Horizontal)
                {
                    x = firstX + span * t;
                    y = imageHeight / 2.0;
                    rotation = 0;
                }
                else
                {
                    x = imageWidth / 2.0;
                    y = firstY + span * t;
                    rotation = 0;
                }

                tick.RenderTransform = new RotateTransform(rotation);
                tick.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

                Canvas.SetLeft(tick, x - imageWidth / 2.0);
                Canvas.SetTop(tick, y - imageHeight / 2.0);
                canvas.Children.Add(tick);
            }

            return canvas;
        }

        private static Control CreateTickVisual(
            ImageAsset asset,
            double width,
            double height,
            IBrush? tintBrush)
        {
            var bitmap = asset.PreviewImage!;

            if (tintBrush is not null)
            {
                return new Border
                {
                    Width = width,
                    Height = height,
                    Background = tintBrush,
                    OpacityMask = new ImageBrush
                    {
                        Source = bitmap,
                        Stretch = Stretch.Fill
                    },
                    IsHitTestVisible = false
                };
            }

            return new Image
            {
                Source = bitmap,
                Width = width,
                Height = height,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false
            };
        }

        private Control CreatePictogramVisual(PictogramElement element)
        {
            var imageAsset = _assets.FindImageById(element.ImageAssetId);

            if (imageAsset?.PreviewImage is not { } bitmap)
                return NoImage();

            var colorAsset = _assets.FindColorById(element.ColorAssetId);
            if (colorAsset?.Brush is not { } brush)
            {
                return new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }

            return new Border
            {
                Background = brush,
                OpacityMask = new ImageBrush
                {
                    Source = bitmap,
                    Stretch = Stretch.Fill
                },
                IsHitTestVisible = false
            };
        }

        private Control CreateTextVisual(TextElement element)
        {
            var fontAsset = _assets.FindFontById(element.FontAssetId);
            var colorAsset = _assets.FindColorById(element.ColorAssetId);

            if (fontAsset is not null)
            {
                var bitmap = TextBitmapCache.Get(
                    fontAsset,
                    element.Text,
                    element.FontSize,
                    colorAsset);

                if (bitmap is not null)
                {
                    return new Image
                    {
                        Source = bitmap,
                        Stretch = Stretch.Uniform,
                        HorizontalAlignment = element.Alignment switch
                        {
                            ModelTextAlignment.Center => HorizontalAlignment.Center,
                            ModelTextAlignment.Right => HorizontalAlignment.Right,
                            _ => HorizontalAlignment.Left
                        },
                        VerticalAlignment = VerticalAlignment.Top,
                        IsHitTestVisible = false
                    };
                }
            }

            return new TextBlock
            {
                Text = element.Text,
                FontFamily = fontAsset?.FontFamily ?? FontFamily.Default,
                FontSize = Math.Max(1, element.FontSize),
                Foreground = colorAsset?.Brush ?? Brushes.White,
                TextAlignment = element.Alignment switch
                {
                    ModelTextAlignment.Center => AvaloniaTextAlignment.Center,
                    ModelTextAlignment.Right => AvaloniaTextAlignment.Right,
                    _ => AvaloniaTextAlignment.Left
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
                TextWrapping = TextWrapping.NoWrap,
                IsHitTestVisible = false
            };
        }

        private static Control NoImage() => new TextBlock
        {
            Text = "Нет изображения",
            Foreground = Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        private IBrush GetBrushFromAssetId(string? assetId)
        {
            if (string.IsNullOrEmpty(assetId))
                return Brushes.Transparent;

            var colorAsset = _assets.FindColorById(assetId);
            return colorAsset?.Brush ?? Brushes.Transparent;
        }
    }
}
