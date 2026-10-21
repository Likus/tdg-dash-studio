// ============================================================================
// CanvasView.axaml.cs
// ============================================================================
// UserControl для отрисовки элементов на холсте.
// Подписывается на изменения EditorState и обновляет визуальное представление.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using tdg_dash_studio.Models;
using tdg_dash_studio.ViewModels;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.Views
{
    public partial class CanvasView : UserControl
    {
        private readonly Dictionary<Element, Border> _elementVisuals = new();
        private MainViewModel? _viewModel;

        public CanvasView()
        {
            InitializeComponent();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            
            // Отписываемся от старого ViewModel
            if (_viewModel != null)
            {
                _viewModel.Editor.ElementsCollectionChanged -= OnElementsCollectionChanged;
                _viewModel.Editor.PropertyChanged -= OnEditorPropertyChanged;
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            // Подписываемся на новый ViewModel
            _viewModel = DataContext as MainViewModel;
            if (_viewModel != null)
            {
                _viewModel.Editor.ElementsCollectionChanged += OnElementsCollectionChanged;
                _viewModel.Editor.PropertyChanged += OnEditorPropertyChanged;
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;

                // Перерисовываем элементы при первой привязке
                RedrawElements();
            }
        }

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            RedrawElements();
        }

        private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EditorState.CurrentPage))
            {
                RedrawElements();
            }
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.SelectedElement))
            {
                UpdateSelectionFrame();
            }
        }

        /// <summary>
        /// Полностью перерисовывает элементы на холсте.
        /// </summary>
        private void RedrawElements()
        {
            if (_viewModel == null) return;

            // Очищаем холст
            ElementsCanvas.Children.Clear();
            _elementVisuals.Clear();

            var currentPage = _viewModel.Editor.CurrentPage;

            // Создаём визуальные представления для элементов текущей страницы
            foreach (var element in _viewModel.Editor.Elements)
            {
                if (element.Page != currentPage) continue;

                var visual = CreateElementVisual(element);
                ElementsCanvas.Children.Add(visual);
                _elementVisuals[element] = visual;
            }

            // Перемещаем рамку выделения в конец, чтобы она была поверх элементов
            ElementsCanvas.Children.Remove(SelectionFrameControl);
            ElementsCanvas.Children.Add(SelectionFrameControl);

            UpdateSelectionFrame();
        }

        /// <summary>
        /// Создаёт визуальное представление элемента (пока прямоугольник с текстом).
        /// </summary>
        private Border CreateElementVisual(Element element)
        {
            var border = new Border
            {
                Width = element.Width,
                Height = element.Height,
                Background = new SolidColorBrush(Color.Parse("#4A90E2")),
                BorderBrush = new SolidColorBrush(Color.Parse("#2E5C8A")),
                BorderThickness = new Thickness(2),
                Child = new TextBlock
                {
                    Text = element.Name,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                }
            };

            // Позиционирование на Canvas
            Canvas.SetLeft(border, element.X);
            Canvas.SetTop(border, element.Y);

            // Обработчик клика для выделения
            border.PointerPressed += (sender, e) => OnElementClicked(element, e);

            return border;
        }

        /// <summary>
        /// Обработчик клика по элементу.
        /// </summary>
        private void OnElementClicked(Element element, PointerPressedEventArgs e)
        {
            if (_viewModel == null) return;

            _viewModel.SelectedElement = element;
            e.Handled = true; // Предотвращаем всплытие события
        }

        /// <summary>
        /// Обновляет позицию и видимость рамки выделения.
        /// </summary>
        private void UpdateSelectionFrame()
        {
            if (_viewModel?.SelectedElement == null)
            {
                SelectionFrameControl.IsVisible = false;
                return;
            }

            var selected = _viewModel.SelectedElement;

            // Проверяем, что выделенный элемент на текущей странице
            if (selected.Page != _viewModel.Editor.CurrentPage)
            {
                SelectionFrameControl.IsVisible = false;
                return;
            }

            // Позиционируем сам UserControl на главном Canvas
            SelectionFrameControl.IsVisible = true;
            Canvas.SetLeft(SelectionFrameControl, selected.X);
            Canvas.SetTop(SelectionFrameControl, selected.Y);
            
            // Передаём размеры и поворот внутрь UserControl
            // Если в твоей модели Element есть свойство Rotation, передай selected.Rotation вместо 0
            SelectionFrameControl.UpdatePosition(selected.Width, selected.Height, 0);
        }
    }
}