// ============================================================================
// SelectionFrame.cs
// ============================================================================
// Компонент визуального выделения элемента на холсте.
// 
// Назначение:
//   Отображает рамку выделения вокруг выбранного элемента с 8 маркерами
//   изменения размера (по углам и сторонам) и 1 маркером поворота.
// 
// Использование:
//   var frame = new SelectionFrame(canvas);
//   frame.UpdatePosition(x, y, width, height, rotation);
//   frame.Show();
//   frame.Hide();
//   frame.BringToFront();
// 
// Индексы маркеров (по часовой стрелке от верхнего левого):
//   0: верхний левый    1: верхний центр    2: верхний правый
//   7: левый центр                           3: правый центр
//   6: нижний левый     5: нижний центр     4: нижний правый
// 
// Автор: Likus
// 20.10.2026
// ============================================================================

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Компонент визуального выделения элемента на холсте.
    /// Отображает рамку с 8 маркерами ресайза и 1 маркером поворота.
    /// </summary>
    public class SelectionFrame
    {
        private readonly Canvas _canvas;
        private readonly Canvas _frameContainer = new Canvas();
        private readonly Border _frame = new Border();
        private readonly List<Border> _handles = new();
        private readonly Border _rotateHandle = new Border();

        public IReadOnlyList<Border> Handles => _handles;
        public Border RotateHandle => _rotateHandle;
        
        public SelectionFrame(Canvas canvas)
        {
            _canvas = canvas;
            CreateFrame();
        }
        /// <summary>
        /// Перемещает рамку на передний план холста.
        /// </summary>
        public void BringToFront()
        {
            _canvas.Children.Remove(_frameContainer);
            _canvas.Children.Add(_frameContainer);
        }
        /// <summary>
        /// Обновляет позицию, размер и поворот рамки выделения.
        /// </summary>
        /// <param name="x">Координата X верхнего левого угла</param>
        /// <param name="y">Координата Y верхнего левого угла</param>
        /// <param name="width">Ширина элемента</param>
        /// <param name="height">Высота элемента</param>
        /// <param name="rotation">Угол поворота в градусах</param>
        public void UpdatePosition(double x, double y, double width, double height, double rotation)
        {
            Canvas.SetLeft(_frameContainer, x);
            Canvas.SetTop(_frameContainer, y);
            _frameContainer.Width = width;
            _frameContainer.Height = height;

            _frameContainer.RenderTransform = new RotateTransform(rotation);

            // Позиция рамки
            Canvas.SetLeft(_frame, 0);
            Canvas.SetTop(_frame, 0);
            _frame.Width = width;
            _frame.Height = height;
            
            // Позиция хендлеров
            double hw = 10, hh = 10;
            var positions = new[]
            {
                new Point(-hw/2, -hh/2), // 0: верхний левый
                new Point(width/2 - hw/2, -hh/2), // 1: верхний центр
                new Point(width - hw/2, -hh/2), // 2: верхний правый
                new Point(width - hw/2, height/2 - hh/2), // 3: правый центр
                new Point(width - hw/2, height - hh/2), // 4: нижний правый
                new Point(width/2 - hw/2, height - hh/2), // 5: нижний центр
                new Point(-hw/2, height - hh/2), // 6: нижний левый
                new Point(-hw/2, height/2 - hh/2) // 7: левый центр
            };
            
            for (int i = 0; i < 8; i++)
            {
                Canvas.SetLeft(_handles[i], positions[i].X);
                Canvas.SetTop(_handles[i], positions[i].Y);
            }
            
            // Хендлер поворота (сверху по центру)
            Canvas.SetLeft(_rotateHandle, width/2 - 6);
            Canvas.SetTop(_rotateHandle, -25);
        }
        /// <summary>
        /// Скрывает рамку выделения и все маркеры.
        /// </summary>
        public void Hide()
        {
            _frame.IsVisible = false;
            _handles.ForEach(h => h.IsVisible = false);
            _rotateHandle.IsVisible = false;
        }
        /// <summary>
        /// Показывает рамку выделения и все маркеры.
        /// </summary>
        public void Show()
        {
            _frame.IsVisible = true;
            _handles.ForEach(h => h.IsVisible = true);
            _rotateHandle.IsVisible = true;
        }
        
        private void CreateFrame()
        {
            // Настраиваем контейнер для рамки
            _frameContainer.Width = _canvas.Width;
            _frameContainer.Height = _canvas.Height;
            _canvas.Children.Add(_frameContainer);
            _frameContainer.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

            // Настраиваем рамку
            _frame.BorderBrush = new SolidColorBrush(Colors.CornflowerBlue);
            _frame.BorderThickness = new Thickness(2);
            _frame.IsHitTestVisible = false;
            _frameContainer.Children.Add(_frame);
            
            // 8 хендлеров для изменения размера
            for (int i = 0; i < 8; i++)
            {
                var handle = new Border
                {
                    Width = 10,
                    Height = 10,
                    Background = new SolidColorBrush(Colors.White),
                    BorderBrush = new SolidColorBrush(Colors.CornflowerBlue),
                    BorderThickness = new Thickness(1),
                    Cursor = new Cursor(GetCursorForHandle(i)),
                    Tag = i // Индекс хендлера
                };
                _handles.Add(handle);
                _frameContainer.Children.Add(handle);
            }
            
            // Настраиваем хендлер для поворота
            _rotateHandle.Width = 12;
            _rotateHandle.Height = 12;
            _rotateHandle.Background = new SolidColorBrush(Colors.White);
            _rotateHandle.BorderBrush = new SolidColorBrush(Colors.CornflowerBlue);
            _rotateHandle.BorderThickness = new Thickness(1);
            _rotateHandle.CornerRadius = new CornerRadius(6);
            _rotateHandle.Cursor = new Cursor(StandardCursorType.Hand);
            _frameContainer.Children.Add(_rotateHandle);
        }
        private StandardCursorType GetCursorForHandle(int index)
        {
            return index switch
            {
                0 => StandardCursorType.TopLeftCorner,      // Верхний левый
                1 => StandardCursorType.SizeNorthSouth,     // Верхний центр
                2 => StandardCursorType.TopRightCorner,     // Верхний правый
                3 => StandardCursorType.SizeWestEast,       // Правый центр
                4 => StandardCursorType.BottomRightCorner,  // Нижний правый (было TopLeftCorner)
                5 => StandardCursorType.SizeNorthSouth,     // Нижний центр
                6 => StandardCursorType.BottomLeftCorner,   // Нижний левый (было TopRightCorner)
                7 => StandardCursorType.SizeWestEast,       // Левый центр
                _ => StandardCursorType.Arrow
            };
        }
    }
}