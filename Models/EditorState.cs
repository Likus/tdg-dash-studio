// ============================================================================
// EditorState.cs
// ============================================================================
// Состояние редактора: управление элементами на холсте и текущей страницей.
// Отвечает за фильтрацию, сортировку и групповые операции с элементами.
// 
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Управляет состоянием редактора: коллекцией элементов и текущей страницей.
    /// </summary>
    public class EditorState : ObservableObject
    {
        private ObservableCollection<Element> _elements = new();
        private readonly ReadOnlyObservableCollection<Element> _readOnlyElements;
        private int _currentPage = 1;

        /// <summary>
        /// Коллекция всех элементов на всех страницах.
        /// Изменения должны идти через методы AddElement() / RemoveElement().
        /// </summary>
        public ReadOnlyObservableCollection<Element> Elements => _readOnlyElements;

        /// <summary>
        /// Номер текущей страницы (1-10).
        /// </summary>
        public int CurrentPage
        {
            get => _currentPage;
            set => SetProperty(ref _currentPage, value);
        }

        /// <summary>
        /// Событие, возникающее при любом изменении коллекции элементов
        /// (добавление, удаление, очистка).
        /// </summary>
        public event NotifyCollectionChangedEventHandler? ElementsCollectionChanged;

        /// <summary>
        /// Событие изменения свойства любого элемента. EditorState сам
        /// подписывается на элементы, чтобы потребителям не приходилось
        /// слушать каждый объект.
        /// </summary>
        public event EventHandler<ElementChangedEventArgs>? ElementChanged;

        /// <summary>
        /// Возвращает элементы, принадлежащие указанной странице.
        /// </summary>
        /// <param name="pageNumber">Номер страницы (1-10).</param>
        public IEnumerable<Element> GetElementsForPage(int pageNumber)
        {
            return Elements.Where(e => e.Page == pageNumber);
        }

        /// <summary>
        /// Возвращает элементы, принадлежащие текущей странице.
        /// </summary>
        public IEnumerable<Element> GetElementsForCurrentPage()
        {
            return GetElementsForPage(CurrentPage);
        }

        /// <summary>
        /// Добавляет элемент в коллекцию.
        /// </summary>
        public void AddElement(Element element)
        {
            element.PropertyChanged += OnElementPropertyChanged;
            _elements.Add(element);
        }

        /// <summary>
        /// Удаляет элемент из коллекции.
        /// </summary>
        public void RemoveElement(Element element)
        {
            element.PropertyChanged -= OnElementPropertyChanged;
            _elements.Remove(element);
        }

        public EditorState()
        {
                _readOnlyElements = new ReadOnlyObservableCollection<Element>(_elements);
                _elements.CollectionChanged += OnElementsCollectionChanged;
        }

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            ElementsCollectionChanged?.Invoke(this, e);
        }

        private void OnElementPropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            if (sender is Element element)
                ElementChanged?.Invoke(this, new ElementChangedEventArgs(element, e.PropertyName));
        }

        /// <summary>
        /// Очищает все элементы и сбрасывает текущую страницу.
        /// </summary>
        public void Clear()
        {
            foreach (var element in _elements)
                element.PropertyChanged -= OnElementPropertyChanged;

            _elements.Clear();
            CurrentPage = 1;
        }
    
        /// <summary>
        /// Перемещает элемент выше в списке (уменьшает индекс, визуально вверх).
        /// </summary>
        public void MoveElementUp(Element element)
        {
            int index = _elements.IndexOf(element);
            if (index <= 0)
                return;

            // Список показывает только текущую страницу. Меняем порядок
            // с ближайшим элементом той же страницы, а не с чужим.
            for (int target = index - 1; target >= 0; target--)
            {
                if (_elements[target].Page != element.Page)
                    continue;

                _elements.Move(index, target);
                return;
            }
        }

        /// <summary>
        /// Перемещает элемент ниже в списке (увеличивает индекс, визуально вниз).
        /// </summary>
        public void MoveElementDown(Element element)
        {
            int index = _elements.IndexOf(element);
            if (index < 0)
                return;

            for (int target = index + 1; target < _elements.Count; target++)
            {
                if (_elements[target].Page != element.Page)
                    continue;

                _elements.Move(index, target);
                return;
            }
        }

        /// <summary>
        /// Перемещает элемент на конкретный индекс.
        /// </summary>
        public void MoveElementToIndex(Element element, int targetIndex)
        {
            var currentIndex = _elements.IndexOf(element);
            if (currentIndex >= 0 && targetIndex >= 0 && targetIndex < _elements.Count)
            {
                _elements.Move(currentIndex, targetIndex);
            }
        }
    }
}