// ============================================================================
// SelectionFrame.axaml.cs
// ============================================================================
// Компонент визуального выделения элемента на холсте (UserControl).
// Отображает рамку с 8 маркерами ресайза и 1 маркером поворота.
// 
// Автор: Likus
// 10.2026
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

        /// <summary>
        /// Конструктор без параметров, требуемый для использования в XAML.
        /// </summary>
        public SelectionFrame()
        {
            InitializeComponent();
            CreateHandles();
        }

        /// <summary>
        /// Обновляет размер и поворот рамки выделения.
        /// Позиция (X, Y) задаётся извне через Canvas.SetLeft / Canvas.SetTop для самого UserControl.
        /// </summary>
        public void UpdatePosition(double width, double height, double rotation)
        {
            // Задаём размер самому UserControl
            this.Width = width;
            this.Height = height;

            // Поворачиваем весь UserControl вместе с маркерами
            this.RenderTransform = new RotateTransform(rotation);
            this.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

            // Размер внутренней рамки
            FrameBorder.Width = width;
            FrameBorder.Height = height;

            // Позиции маркеров относительно (0,0) внутри этого UserControl
            double hw = 10, hh = 10;
            var positions = new[]
            {
                new Point(-hw/2, -hh/2),                      // 0: верхний левый
                new Point(width/2 - hw/2, -hh/2),             // 1: верхний центр
                new Point(width - hw/2, -hh/2),               // 2: верхний правый
                new Point(width - hw/2, height/2 - hh/2),     // 3: правый центр
                new Point(width - hw/2, height - hh/2),       // 4: нижний правый
                new Point(width/2 - hw/2, height - hh/2),     // 5: нижний центр
                new Point(-hw/2, height - hh/2),              // 6: нижний левый
                new Point(-hw/2, height/2 - hh/2)             // 7: левый центр
            };

            for (int i = 0; i < 8; i++)
            {
                Canvas.SetLeft(Handles[i], positions[i].X);
                Canvas.SetTop(Handles[i], positions[i].Y);
            }

            // Маркер поворота (сверху по центру, чуть выше рамки)
            Canvas.SetLeft(RotateHandle, width / 2 - 6);
            Canvas.SetTop(RotateHandle, -25);
        }

        private void CreateHandles()
        {
            // 8 маркеров для изменения размера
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
                    IsHitTestVisible = true // Маркеры должны реагировать на мышь!
                };
                Handles.Add(handle);
                RootCanvas.Children.Add(handle);
            }

            // Маркер для поворота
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