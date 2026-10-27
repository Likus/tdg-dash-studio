// ============================================================================
// PropertiesPanel.axaml.cs
// ============================================================================
// Панель свойств выделенного элемента.
// Отправляет изменения в ViewModel только по Enter или потере фокуса.
// Отменяет изменение по Escape (не снимая выделение).
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using tdg_dash_studio.Models;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views.Components
{
    public partial class PropertiesPanel : UserControl
    {
        private MainViewModel? _vm;

        private Element? _trackedElement;

        public PropertiesPanel()
        {
            InitializeComponent();

            // Подписываем все TextBox на обработку клавиш и потерю фокуса
            foreach (var textBox in new[] { NameBox, XBox, YBox, WidthBox, HeightBox, RotationBox })
            {
                if (textBox != null)
                {
                    textBox.KeyDown += TextBox_KeyDown;
                    textBox.LostFocus += TextBox_LostFocus;
                }
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
    
            // Отписываемся от старого ViewModel
            if (_vm != null)
                _vm.PropertyChanged -= OnViewModelPropertyChanged;
            
            _vm = DataContext as MainViewModel;
            
            // Подписываемся на новый ViewModel
            if (_vm != null)
            {
                _vm.PropertyChanged += OnViewModelPropertyChanged;
                UpdateTextBoxesFromModel();
            }
        }

        /// <summary>
        /// Реагирует на изменение SelectedElement в ViewModel.
        /// </summary>
        private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.SelectedElement))
            {
                // Отписываемся от старого элемента
                if (_trackedElement != null)
                {
                    _trackedElement.PropertyChanged -= OnTrackedElementPropertyChanged;
                    _trackedElement = null;
                }

                // Подписываемся на новый элемент
                if (_vm?.SelectedElement != null)
                {
                    _trackedElement = _vm.SelectedElement;
                    _trackedElement.PropertyChanged += OnTrackedElementPropertyChanged;
                }

                UpdateTextBoxesFromModel();
            }
        }

        /// <summary>
        /// Реагирует на изменение свойств выделенного элемента (X, Y, Width, Height, Name).
        /// Обновляет соответствующие поля в панели.
        /// </summary>
        private void OnTrackedElementPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (_vm?.SelectedElement == null) return;

            var el = _vm.SelectedElement;

            switch (e.PropertyName)
            {
                case nameof(Element.Name):
                    if (NameBox.Text != el.Name)
                        NameBox.Text = el.Name;
                    break;
                case nameof(Element.X):
                    if (XBox.Text != el.X.ToString("0.##"))
                        XBox.Text = el.X.ToString("0.##");
                    break;
                case nameof(Element.Y):
                    if (YBox.Text != el.Y.ToString("0.##"))
                        YBox.Text = el.Y.ToString("0.##");
                    break;
                case nameof(Element.Width):
                    if (WidthBox.Text != el.Width.ToString("0.##"))
                        WidthBox.Text = el.Width.ToString("0.##");
                    break;
                case nameof(Element.Height):
                    if (HeightBox.Text != el.Height.ToString("0.##"))
                        HeightBox.Text = el.Height.ToString("0.##");
                    break;
                case nameof(Element.Rotation):
                    if (RotationBox.Text != el.Rotation.ToString("0.#"))
                        RotationBox.Text = el.Rotation.ToString("0.#");
                    break;
            }
        }

        /// <summary>
        /// Обновляет текст в полях из текущей модели (используется при смене выделения или отмене).
        /// </summary>
        private void UpdateTextBoxesFromModel()
        {
            if (_vm?.SelectedElement == null)
            {
                // Скрываем поля, показываем заглушку
                FieldsPanel.IsVisible = false;
                NoSelectionMessage.IsVisible = true;
                return;
            }

            // Показываем поля, скрываем заглушку
            FieldsPanel.IsVisible = true;
            NoSelectionMessage.IsVisible = false;

            var el = _vm.SelectedElement;
            NameBox.Text = el.Name;
            XBox.Text = el.X.ToString("0.##");
            YBox.Text = el.Y.ToString("0.##");
            WidthBox.Text = el.Width.ToString("0.##");
            HeightBox.Text = el.Height.ToString("0.##");
            RotationBox.Text = el.Rotation.ToString("0.#");
        }

        private void TextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (sender is not TextBox tb) return;

            if (e.Key == Key.Enter)
            {
                CommitValue(tb);
                Focus();
                e.Handled = true; // Предотвращаем дальнейшую обработку
            }
            else if (e.Key == Key.Escape)
            {
                RevertValue(tb);
                Focus();
                e.Handled = true; // КРИТИЧНО: предотвращаем всплытие до MainWindow, чтобы не снялось выделение!
            }
        }

        private void TextBox_LostFocus(object? sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb)
            {
                CommitValue(tb);
            }
        }

        private void CommitValue(TextBox tb)
        {
            if (_vm == null) return;

            string propName = tb.Name switch
            {
                "NameBox" => "Name",
                "XBox" => "X",
                "YBox" => "Y",
                "WidthBox" => "Width",
                "HeightBox" => "Height",
                "RotationBox" => "Rotation",
                _ => throw new InvalidOperationException()
            };

            // Пытаемся обновить. Если успех - отлично. Если нет - ViewModel уже показал ошибку,
            // а мы откатываем текст в поле к актуальному значению из модели.
            if (!_vm.EditorVM.TryUpdateElementProperty(propName, tb.Text ?? ""))
            {
                RevertValue(tb);
            }
        }

        private void RevertValue(TextBox tb)
        {
            // Снимаем фокус, чтобы триггернуть обновление текста из модели, 
            // или просто вызываем UpdateTextBoxesFromModel()
            UpdateTextBoxesFromModel();
        }
    }
}