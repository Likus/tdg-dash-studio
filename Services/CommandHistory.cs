// ============================================================================
// CommandHistory.cs
// ============================================================================
// Сервис истории команд. Хранит стек выполненных и отменённых операций.
// 
// Автор: Likus
// 26.10.2026
// ============================================================================

using System;
using System.Collections.Generic;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Управляет историей отменяемых действий редактора.
    /// </summary>
    public class CommandHistory
    {
        private readonly Stack<IEditorCommand> _undoStack = new();
        private readonly Stack<IEditorCommand> _redoStack = new();
        private const int MaxHistorySize = 100;

        /// <summary>
        /// Возникает при изменении состояния стеков (появилась/исчезла возможность Undo/Redo).
        /// </summary>
        public event EventHandler? HistoryChanged;

        private void OnHistoryChanged() => HistoryChanged?.Invoke(this, EventArgs.Empty);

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
            command.Execute();
            _undoStack.Push(command);
            _redoStack.Clear(); // Новая операция делает redo невозможным

            if (_undoStack.Count > MaxHistorySize)
                _undoStack.Pop(); // Ограничиваем потребление памяти

            OnHistoryChanged();
        }

        /// <summary>
        /// Отменяет последнюю команду и переносит её в стек redo.
        /// </summary>
        public void Undo()
        {
            if (!CanUndo) return;

            var command = _undoStack.Pop();
            command.Undo();
            _redoStack.Push(command);

            OnHistoryChanged();
        }

        /// <summary>
        /// Повторяет последнюю отменённую команду.
        /// </summary>
        public void Redo()
        {
            if (!CanRedo) return;

            var command = _redoStack.Pop();
            command.Execute();
            _undoStack.Push(command);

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