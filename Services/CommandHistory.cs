// ============================================================================
// CommandHistory.cs
// ============================================================================
// Сервис истории команд. Хранит стек выполненных и отменённых операций.
// 
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Управляет историей отменяемых действий редактора.
    /// </summary>
    public class CommandHistory : ObservableObject
    {
        private readonly List<IEditorCommand> _undoStack = new();
        private readonly List<IEditorCommand> _redoStack = new();
        private const int MaxHistorySize = 500;

        /// <summary>
        /// Возникает при изменении состояния стеков (появилась/исчезла возможность Undo/Redo).
        /// </summary>
        public event EventHandler? HistoryChanged;

        private void OnHistoryChanged()
        {
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanRedo));
            HistoryChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Возвращает true, если есть что отменять.
        /// </summary>
        public bool CanUndo => _undoStack.Count > 0;

        /// <summary>
        /// Возвращает true, если есть что повторять.
        /// </summary>
        public bool CanRedo => _redoStack.Count > 0;

        /// <summary>
        /// Выполняет команду и добавляет её в стек undo. Очищает стек redo.
        /// </summary>
        public void Execute(IEditorCommand command)
        {
            if (command.IsNoOp)
                return;

            command.Execute();
            _undoStack.Add(command);
            _redoStack.Clear();

            // Удаляем самую старую команду, а не только что добавленную.
            // Иначе после переполнения новые действия перестают попадать
            // в историю, и Ctrl+Z откатывает давнее действие.
            if (_undoStack.Count > MaxHistorySize)
                _undoStack.RemoveAt(0);

            OnHistoryChanged();
        }

        /// <summary>
        /// Отменяет последнюю команду и переносит её в стек redo.
        /// </summary>
        public void Undo()
        {
            if (!CanUndo) return;

            int index = _undoStack.Count - 1;
            var command = _undoStack[index];
            _undoStack.RemoveAt(index);
            command.Undo();
            _redoStack.Add(command);

            OnHistoryChanged();
        }

        /// <summary>
        /// Повторяет последнюю отменённую команду.
        /// </summary>
        public void Redo()
        {
            if (!CanRedo) return;

            int index = _redoStack.Count - 1;
            var command = _redoStack[index];
            _redoStack.RemoveAt(index);
            command.Execute();
            _undoStack.Add(command);

            OnHistoryChanged();
        }

        /// <summary>
        /// Полностью очищает историю (вызывается при создании нового проекта).
        /// </summary>
        public void Clear()
        {
            _undoStack.Clear();
            _redoStack.Clear();

            OnHistoryChanged();
        }
    }
}