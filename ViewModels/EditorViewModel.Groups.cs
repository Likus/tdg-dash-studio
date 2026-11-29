// ============================================================================
// EditorViewModel.Groups.cs
// ============================================================================
// Группировка выделенных элементов по полю GROUP.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Commands;

namespace tdg_dash_studio.ViewModels
{
    public partial class EditorViewModel
    {
        private string? _selectedGroup;

        /// <summary>
        /// True, если в списке элементов выбрана группа.
        /// </summary>
        public bool HasSelectedGroup => !string.IsNullOrWhiteSpace(_selectedGroup);

        /// <summary>
        /// Имя выбранной группы.
        /// </summary>
        public string SelectedGroupName => _selectedGroup ?? "";

        /// <summary>
        /// Количество элементов в выбранной группе.
        /// </summary>
        public int SelectedGroupSize => GetSelectedGroupMembers().Count;

        /// <summary>
        /// Координаты группы — X/Y первого элемента, как в оригинале.
        /// </summary>
        public (double X, double Y) SelectedGroupOrigin
        {
            get
            {
                var first = GetSelectedGroupMembers().FirstOrDefault();

                return first is null
                    ? (0, 0)
                    : (first.X, first.Y);
            }
        }

        /// <summary>
        /// Переключает панель свойств в режим группы.
        /// </summary>
        private void SetSelectedGroup(string? group)
        {
            string value = (group ?? "").Trim();
            string? normalized = value.Length == 0 ? null : value;

            if (string.Equals(
                    _selectedGroup,
                    normalized,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _selectedGroup = normalized;

            OnPropertyChanged(nameof(HasSelectedGroup));
            OnPropertyChanged(nameof(SelectedGroupName));
            OnPropertyChanged(nameof(SelectedGroupSize));
            OnPropertyChanged(nameof(SelectedGroupOrigin));
        }

        /// <summary>
        /// Переименовывает группу у всех её элементов.
        /// </summary>
        public bool TryRenameSelectedGroup(string name)
        {
            string value = (name ?? "").Trim();
            string oldName = SelectedGroupName;

            if (value.Length == 0 || !HasSelectedGroup)
                return false;

            var members = GetSelectedGroupMembers();

            if (members.Count == 0)
                return false;

            bool wasExpanded = _expandedGroups.Contains(oldName);

            var changes = members
                .Where(element => !string.Equals(
                    element.Group,
                    value,
                    StringComparison.Ordinal))
                .Select(element => (element, element.Group, value))
                .ToList();

            if (changes.Count > 0)
                _history.Execute(new SetElementGroup(changes));

            if (wasExpanded)
            {
                _expandedGroups.Remove(oldName);
                _expandedGroups.Add(value);
            }

            SetSelectedGroup(value);
            RebuildElementRows();
            OnPropertyChanged(nameof(SelectedRow));
            return true;
        }

        /// <summary>
        /// Выделяет все элементы группы и включает режим свойств группы.
        /// Используется при выборе группы на холсте.
        /// </summary>
        public void SelectGroupElements(
            string group,
            IEnumerable<Element> elements)
        {
            SelectElements(elements);
            SetSelectedGroup(group);
        }

        /// <summary>
        /// Перемещает всю группу так, чтобы её левый верхний угол
        /// оказался в указанной точке.
        /// </summary>
        public bool TryMoveSelectedGroup(double x, double y)
        {
            var members = GetSelectedGroupMembers();

            if (members.Count == 0)
                return false;

            var origin = SelectedGroupOrigin;
            double offsetX = x - origin.X;
            double offsetY = y - origin.Y;

            if (Math.Abs(offsetX) < 0.001 && Math.Abs(offsetY) < 0.001)
                return true;

            var moves = members
                .Select(element => (
                    element,
                    element.X,
                    element.Y,
                    element.X + offsetX,
                    element.Y + offsetY))
                .ToList();

            _history.Execute(new MoveElements(moves));
            return true;
        }

        private List<Element> GetSelectedGroupMembers()
        {
            if (!HasSelectedGroup)
                return new List<Element>();

            string group = _selectedGroup!;

            return _editor.Elements
                .Where(element =>
                    element.Page == _editor.CurrentPage &&
                    string.Equals(
                        (element.Group ?? "").Trim(),
                        group,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        /// <summary>
        /// Объединяет выделенные элементы в одну группу.
        /// </summary>
        public void GroupSelection()
        {
            var elements = GetPageSelection();

            if (elements.Count == 0)
            {
                _notificationService.ShowInfo(
                    "Выделите элементы для группировки.");
                return;
            }

            string group = ElementGroupService.ResolveGroupName(
                elements,
                _editor.Elements.Where(element =>
                    element.Page == _editor.CurrentPage));

            var changes = elements
                .Where(element => !string.Equals(
                    element.Group,
                    group,
                    System.StringComparison.Ordinal))
                .Select(element => (element, element.Group, group))
                .ToList();

            if (changes.Count == 0)
                return;

            _history.Execute(new SetElementGroup(changes));

            // Новая группа сразу раскрыта, чтобы были видны участники.
            _expandedGroups.Add(group);
            RebuildElementRows();
            OnPropertyChanged(nameof(SelectedRow));
        }

        /// <summary>
        /// Убирает выделенные элементы из групп.
        /// </summary>
        public void UngroupSelection()
        {
            var elements = GetPageSelection()
                .Where(element => !string.IsNullOrWhiteSpace(element.Group))
                .ToList();

            if (elements.Count == 0)
            {
                _notificationService.ShowInfo(
                    "Среди выделенных элементов нет группированных.");
                return;
            }

            var changes = elements
                .Select(element => (element, element.Group, ""))
                .ToList();

            _history.Execute(new SetElementGroup(changes));
        }
    }
}
