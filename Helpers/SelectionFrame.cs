using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;

namespace tdg_dash_studio.Helpers
{
    public class SelectionFrame
    {
        private Canvas _canvas;
        private Canvas _frameContainer; //контейнер для рамки и хендлеров
        private Border _frame;
        private List<Border> _handles = new();
        private Border _rotateHandle;
        
        public SelectionFrame(Canvas canvas)
        {
            _canvas = canvas;
            CreateFrame();
        }

        public IReadOnlyList<Border> Handles => _handles;
        public Border RotateHandle => _rotateHandle;
        
        public void BringToFront()
        {
            _canvas.Children.Remove(_frameContainer);
            _canvas.Children.Add(_frameContainer);
        }

        private void CreateFrame()
        {
            //Создаём контейнер для рамки
            _frameContainer = new Canvas
            {
                Width = _canvas.Width,
                Height = _canvas.Height,
                //IsHitTestVisible = false  // Контейнер не перехватывает клики
            };
            _canvas.Children.Add(_frameContainer);

            // Рамка
            _frame = new Border
            {
                BorderBrush = new SolidColorBrush(Colors.CornflowerBlue),
                BorderThickness = new Thickness(2),
                //BorderDashStyle = DashStyle.Dash,
                IsHitTestVisible = false // Не перехватывает клики
            };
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
            
            // Хендлер для поворота (сверху)
            _rotateHandle = new Border
            {
                Width = 12,
                Height = 12,
                Background = new SolidColorBrush(Colors.White),
                BorderBrush = new SolidColorBrush(Colors.CornflowerBlue),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            _frameContainer.Children.Add(_rotateHandle);
        }
        
        public void UpdatePosition(double x, double y, double width, double height, double rotation)
        {
            Canvas.SetLeft(_frameContainer, x);
            Canvas.SetTop(_frameContainer, y);
            _frameContainer.Width = width;
            _frameContainer.Height = height;

            _frameContainer.RenderTransform = new RotateTransform(rotation);
            _frameContainer.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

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
        
        public void Hide()
        {
            _frame.IsVisible = false;
            _handles.ForEach(h => h.IsVisible = false);
            _rotateHandle.IsVisible = false;
        }
        
        public void Show()
        {
            _frame.IsVisible = true;
            _handles.ForEach(h => h.IsVisible = true);
            _rotateHandle.IsVisible = true;
        }
        
        private StandardCursorType GetCursorForHandle(int index)
        {
            return index switch
            {
                0 or 4 => StandardCursorType.TopLeftCorner,
                2 or 6 => StandardCursorType.TopRightCorner,
                1 or 5 => StandardCursorType.SizeNorthSouth,
                3 or 7 => StandardCursorType.SizeWestEast,
                _ => StandardCursorType.Arrow
            };
        }
    }
}