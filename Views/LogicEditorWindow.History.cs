// ============================================================================
// LogicEditorWindow.History.cs
// ============================================================================
// Множественное выделение нод и история отмены/повтора в редакторе логики.
// Снимки графа хранятся отдельно от UI и переживают перерисовку холста.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow
    {
        private readonly HashSet<string> _selectedNodeIds = new();
        private readonly List<(LogicNode Node, Canvas Group, double X, double Y)>
            _draggedNodes = new();
        private readonly LogicHistory _history = new();

        private bool _restoringHistory;
        private int _pendingOwnRefresh;

        /// <summary>
        /// Выделяет одну ноду и сбрасывает остальные.
        /// </summary>
        private void SelectSingleNode(LogicNode? node)
        {
            _selectedNodeIds.Clear();

            if (node is not null)
                _selectedNodeIds.Add(node.Id);

            _selectedNode = node;
        }

        /// <summary>
        /// Добавляет ноду к выделению или убирает её (Ctrl+клик).
        /// </summary>
        private void ToggleNodeSelection(LogicNode node)
        {
            if (_selectedNodeIds.Remove(node.Id))
            {
                if (_selectedNode?.Id == node.Id)
                {
                    _selectedNode = _vm.Logic.Nodes.FirstOrDefault(
                        item => _selectedNodeIds.Contains(item.Id));
                }

                return;
            }

            _selectedNodeIds.Add(node.Id);
            _selectedNode = node;
        }

        /// <summary>
        /// Входит ли нода в текущее выделение.
        /// </summary>
        private bool IsNodeSelected(LogicNode node) =>
            _selectedNodeIds.Contains(node.Id);

        /// <summary>
        /// Убирает из выделения исчезнувшие ноды.
        /// </summary>
        private void PruneSelection()
        {
            _selectedNodeIds.RemoveWhere(id => _vm.Logic.FindNode(id) is null);
            _selectedNode = _vm.Logic.Nodes.FirstOrDefault(
                node => _selectedNodeIds.Contains(node.Id));
        }

        /// <summary>
        /// Запоминает состояние перед очередным изменением графа.
        /// </summary>
        private void OnLogicChangedForHistory(object? sender, EventArgs e)
        {
            if (_restoringHistory)
                return;

            _history.Record(_vm.Logic.ToDocument());
            _pendingOwnRefresh++;
        }

        /// <summary>
        /// Перерисовка после изменения графа. Внешние изменения
        /// (загрузка проекта, реконсиляция) сбрасывают историю.
        /// </summary>
        private void HandleLogicRefreshed()
        {
            if (_pendingOwnRefresh > 0)
            {
                _pendingOwnRefresh--;
                Rebuild();
                return;
            }

            if (!_restoringHistory)
            {
                _history.Reset(_vm.Logic.ToDocument());
                _selectedNodeIds.Clear();
                _selectedNode = null;
            }

            Rebuild();
        }

        /// <summary>
        /// Сбрасывает историю после загрузки другого проекта.
        /// </summary>
        private void OnProjectLoadedForHistory(object? sender, EventArgs e)
        {
            _history.Reset(_vm.Logic.ToDocument());
            _selectedNodeIds.Clear();
            _selectedNode = null;
            _pendingOwnRefresh = 0;
            Rebuild();
        }

        /// <summary>
        /// Отменяет последнее изменение графа.
        /// </summary>
        private void UndoLogic()
        {
            var snapshot = _history.Undo(_vm.Logic.ToDocument());

            if (snapshot is null)
                return;

            RestoreLogicSnapshot(snapshot);
        }

        /// <summary>
        /// Повторяет отменённое изменение графа.
        /// </summary>
        private void RedoLogic()
        {
            var snapshot = _history.Redo(_vm.Logic.ToDocument());

            if (snapshot is null)
                return;

            RestoreLogicSnapshot(snapshot);
        }

        /// <summary>
        /// Восстанавливает граф из снимка, не добавляя его в историю.
        /// </summary>
        private void RestoreLogicSnapshot(LogicGraphDocument snapshot)
        {
            _restoringHistory = true;

            try
            {
                _vm.Logic.LoadFromDocument(
                    LogicSnapshotService.Clone(snapshot),
                    _vm.Editor.Elements);
                _vm.Logic.NotifyChanged();
            }
            finally
            {
                _restoringHistory = false;
            }

            _selectedNodeIds.Clear();
            _selectedNode = null;
            _pendingOwnRefresh = 0;
            Rebuild();
        }
    }
}
