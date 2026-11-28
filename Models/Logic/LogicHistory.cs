// ============================================================================
// LogicHistory.cs
// ============================================================================
// История отмены и повтора для редактора логики.
// Хранит независимые снимки LogicGraphDocument и не зависит от UI.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.Generic;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Стек снимков графа логики для Ctrl+Z / Ctrl+Y.
    /// </summary>
    public sealed class LogicHistory
    {
        private const int MaxDepth = 100;

        private readonly List<LogicGraphDocument> _undo = new();
        private readonly List<LogicGraphDocument> _redo = new();
        private LogicGraphDocument? _last;

        /// <summary>
        /// Есть ли что отменять.
        /// </summary>
        public bool CanUndo => _undo.Count > 0;

        /// <summary>
        /// Есть ли что повторять.
        /// </summary>
        public bool CanRedo => _redo.Count > 0;

        /// <summary>
        /// Начинает историю с текущего состояния.
        /// </summary>
        public void Reset(LogicGraphDocument current)
        {
            _undo.Clear();
            _redo.Clear();
            _last = LogicSnapshotService.Clone(current);
        }

        /// <summary>
        /// Запоминает состояние перед очередным изменением.
        /// Вызывается после изменения, когда current уже содержит новое состояние.
        /// </summary>
        public void Record(LogicGraphDocument current)
        {
            if (_last is null)
            {
                _last = LogicSnapshotService.Clone(current);
                return;
            }

            _undo.Add(_last);

            if (_undo.Count > MaxDepth)
                _undo.RemoveAt(0);

            _redo.Clear();
            _last = LogicSnapshotService.Clone(current);
        }

        /// <summary>
        /// Возвращает предыдущее состояние или null, если истории нет.
        /// </summary>
        public LogicGraphDocument? Undo(LogicGraphDocument current)
        {
            if (_undo.Count == 0)
                return null;

            _redo.Add(LogicSnapshotService.Clone(current));

            var snapshot = _undo[^1];
            _undo.RemoveAt(_undo.Count - 1);

            _last = LogicSnapshotService.Clone(snapshot);
            return snapshot;
        }

        /// <summary>
        /// Возвращает отменённое состояние или null, если повторов нет.
        /// </summary>
        public LogicGraphDocument? Redo(LogicGraphDocument current)
        {
            if (_redo.Count == 0)
                return null;

            _undo.Add(LogicSnapshotService.Clone(current));

            var snapshot = _redo[^1];
            _redo.RemoveAt(_redo.Count - 1);

            _last = LogicSnapshotService.Clone(snapshot);
            return snapshot;
        }
    }
}
