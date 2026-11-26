// ============================================================================
// SelectionFrame.axaml.cs
// ============================================================================
// Компонент визуального выделения элемента на холсте (UserControl).
// Отображает рамку с 8 маркерами ресайза и 1 маркером поворота.
// 
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Компонент визуального выделения элемента на холсте.
    /// </summary>
    public partial class SelectionFrame : UserControl
    {
        public List<Border> Handles { get; } = new();
        public Border RotateHandle { get; private set;} = null!;

        private double _handleInset;
        private double _zoom = 1.0;

        /// <summary>
        /// Конструктор без параметров, требуемый для использования в XAML.
        /// </summary>
        public SelectionFrame()
        {
            InitializeComponent();
            CreateHandles();
        }

        /// <summary>
        /// Задаёт масштаб холста: размер маркеров на экране остаётся
        /// постоянным, поэтому в координатах холста он делится на zoom.
        /// </summary>
        public void SetZoom(double zoom)
        {
            if (zoom <= 0)
                return;

            _zoom = zoom;
        }

        /// <summary>
        /// Показывает или скрывает маркеры изменения размера и поворота.
        /// </summary>
        public void UpdateCapabilities(bool canResize, bool canRotate)
        {
            foreach (var handle in Handles)
            {
                handle.IsVisible = canResize;
                handle.IsHitTestVisible = canResize;
            }

            RotateHandle.IsVisible = canRotate;
            RotateHandle.IsHitTestVisible = canRotate;
        }

        /// <summary>
        /// Сдвигает маркеры относительно края рамки.
        /// Положительное значение — внутрь, отрицательное — наружу.
        /// </summary>
        public void SetHandleInset(double inset)
        {
            _handleInset = inset;
        }

        /// <summary>
        /// Меняет цвет рамки и маркеров.
        /// </summary>
        public void SetAccent(Color color)
        {
            var brush = new SolidColorBrush(color);
            FrameBorder.BorderBrush = brush;

            foreach (var handle in Handles)
                handle.BorderBrush = brush;

            RotateHandle.BorderBrush = brush;
        }

        /// <summary>
        /// Обновляет размер и поворот рамки выделения.
        /// Позиция (X, Y) задаётся извне через Canvas.SetLeft / Canvas.SetTop для самого UserControl.
        /// </summary>
        /// <param name="pivotLocal">
        /// Точка вращения внутри рамки (например, XC/YC у ARROW).
        /// Если не задана, вращение идёт вокруг центра рамки.
        /// </param>
        public void UpdatePosition(
            double width,
            double height,
            double rotation,
            Point? pivotLocal = null)
        {
            this.Width = width;
            this.Height = height;

            this.RenderTransform = new RotateTransform(rotation);

            if (pivotLocal is { } pivot && width > 0 && height > 0)
            {
                this.RenderTransformOrigin = new RelativePoint(
                    pivot.X / width,
                    pivot.Y / height,
                    RelativeUnit.Relative);
            }
            else
            {
                this.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            }

            FrameBorder.Width = width;
            FrameBorder.Height = height;

            double hw = 10.0 / _zoom;
            double hh = hw;
            double rotateSize = 12.0 / _zoom;
            double insetX = Math.Min(_handleInset / _zoom, width / 3.0);
            double insetY = Math.Min(_handleInset / _zoom, height / 3.0);

            for (int i = 0; i < 8; i++)
            {
                Handles[i].Width = hw;
                Handles[i].Height = hh;
            }

            var positions = new[]
            {
                new Point(-hw/2 + insetX, -hh/2 + insetY),
                new Point(width/2 - hw/2, -hh/2 + insetY),
                new Point(width - hw/2 - insetX, -hh/2 + insetY),
                new Point(width - hw/2 - insetX, height/2 - hh/2),
                new Point(width - hw/2 - insetX, height - hh/2 - insetY),
                new Point(width/2 - hw/2, height - hh/2 - insetY),
                new Point(-hw/2 + insetX, height - hh/2 - insetY),
                new Point(-hw/2 + insetX, height/2 - hh/2)
            };

            for (int i = 0; i < 8; i++)
            {
                Canvas.SetLeft(Handles[i], positions[i].X);
                Canvas.SetTop(Handles[i], positions[i].Y);
            }

            RotateHandle.Width = rotateSize;
            RotateHandle.Height = rotateSize;
            RotateHandle.CornerRadius = new CornerRadius(rotateSize / 2.0);
            Canvas.SetLeft(RotateHandle, width / 2 - rotateSize / 2.0);
            Canvas.SetTop(RotateHandle, -(rotateSize + 8.0 / _zoom));
        }

        private void CreateHandles()
        {
            for (int i = 0; i < 8; i++)
            {
                var handle = new Border
                {
                    Width = 10,
                    Height = 10,
                    Background = Brushes.White,
                    BorderBrush = Brushes.CornflowerBlue,
                    BorderThickness = new Thickness(1),
                    Cursor = new Cursor(GetCursorForHandle(i)),
                    Tag = i,
                    IsHitTestVisible = true
                };
                Handles.Add(handle);
                RootCanvas.Children.Add(handle);
            }

            RotateHandle = new Border
            {
                Width = 12,
                Height = 12,
                Background = Brushes.White,
                BorderBrush = Brushes.CornflowerBlue,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Cursor = new Cursor(StandardCursorType.Hand),
                IsHitTestVisible = true
            };
            RootCanvas.Children.Add(RotateHandle);
        }

        private StandardCursorType GetCursorForHandle(int index)
        {
            return index switch
            {
                0 => StandardCursorType.TopLeftCorner,
                1 => StandardCursorType.SizeNorthSouth,
                2 => StandardCursorType.TopRightCorner,
                3 => StandardCursorType.SizeWestEast,
                4 => StandardCursorType.BottomRightCorner,
                5 => StandardCursorType.SizeNorthSouth,
                6 => StandardCursorType.BottomLeftCorner,
                7 => StandardCursorType.SizeWestEast,
                _ => StandardCursorType.Arrow
            };
        }
    }
}