// ============================================================================
// ChangeProperty.cs
// ============================================================================
// Универсальная отменяемая команда для изменения любого свойства элемента.
// Хранит прямую ссылку на целевой элемент, чтобы Undo работал корректно 
// даже если SelectedElement изменился между Execute и Undo.
// 
// Автор: Likus
// 14.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Изменяет одно свойство конкретного элемента через сеттер и восстанавливает старое значение при Undo.
    /// Поддерживает любые типы значений (double, string, enum и т.д.).
    /// </summary>
    public class ChangeProperty<T> : IEditorCommand
    {
        private readonly Element _targetElement;
        private readonly Action<Element, T> _setter;
        private readonly T _oldValue;
        private readonly T _newValue;
        private readonly string _propertyName;

        public string Description => $"Изменено \"{_propertyName}\" у \"{_targetElement.Name}\"";

        /// <inheritdoc />
        public bool IsNoOp =>
            EqualityComparer<T>.Default.Equals(_oldValue, _newValue);

        /// <summary>
        /// Создаёт команду изменения свойства.
        /// </summary>
        /// <param name="element">Целевой элемент (сохраняется навсегда).</param>
        /// <param name="setter">Делегат установки значения (например, (el, v) => el.X = v).</param>
        /// <param name="oldValue">Предыдущее значение.</param>
        /// <param name="newValue">Новое значение.</param>
        /// <param name="propertyName">Имя свойства для описания действия.</param>
        public ChangeProperty(Element element, Action<Element, T> setter, T oldValue, T newValue, string propertyName)
        {
            _targetElement = element ?? throw new ArgumentNullException(nameof(element));
            _setter = setter ?? throw new ArgumentNullException(nameof(setter));
            _oldValue = oldValue;
            _newValue = newValue;
            _propertyName = propertyName ?? throw new ArgumentNullException(nameof(propertyName));
        }

        public void Execute()
        {
            _setter(_targetElement, _newValue);
        }

        public void Undo()
        {
            _setter(_targetElement, _oldValue);
        }
    }
}