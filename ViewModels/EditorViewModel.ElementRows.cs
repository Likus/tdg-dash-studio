// ============================================================================
// EditorViewModel.ElementRows.cs
// ============================================================================
// Строки списка элементов: группы, сворачивание и выбор строки.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.ViewModels
{
    public partial class EditorViewModel
    {
        private readonly HashSet<string> _expandedGroups =
            new(StringComparer.OrdinalIgnoreCase);

        private bool _isChangingGroupSelection;

        /// <summary>
        /// Строки списка элементов: участники и заголовки групп.
        /// </summary>
        public ObservableCollection<ElementListRow> ElementRows { get; } = new();

        /// <summary>
        /// Выбранная строка списка. Заголовок группы выбирает всех
        /// её участников, строка элемента — только этот элемент.
        /// </summary>
        public ElementListRow? SelectedRow
        {
            get
            {
                if (HasSelectedGroup)
                {
                    var header = ElementRows.FirstOrDefault(item =>
                        item.IsGroupHeader &&
                        string.Equals(
                            item.GroupName,
                            SelectedGroupName,
                            StringComparison.OrdinalIgnoreCase));

                    if (header is not null)
                        return header;
                }

                if (SelectedElement is not { } primary)
                    return null;

                return ElementRows.FirstOrDefault(item =>
                    ReferenceEquals(item.Element, primary));
            }
            set
            {
                if (value is null || _isChangingGroupSelection)
                    return;

                if (value.Element is { } element)
                {
                    SetSelectedGroup(null);
                    SelectedElement = element;
                }
                else if (!string.IsNullOrWhiteSpace(value.GroupName))
                {
                    var members = _editor.Elements
                        .Where(element =>
                            element.Page == _editor.CurrentPage &&
                            string.Equals(
                                (element.Group ?? "").Trim(),
                                value.GroupName,
                                StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    _isChangingGroupSelection = true;

                    try
                    {
                        if (members.Count > 0)
                            SelectElements(members);

                        SetSelectedGroup(value.GroupName);
                    }
                    finally
                    {
                        _isChangingGroupSelection = false;
                    }
                }

                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Сворачивает или разворачивает группу в списке.
        /// </summary>
        public void ToggleGroupExpansion(string group)
        {
            if (string.IsNullOrWhiteSpace(group))
                return;

            string key = group.Trim();

            if (!_expandedGroups.Add(key))
                _expandedGroups.Remove(key);

            RebuildElementRows();
            OnPropertyChanged(nameof(SelectedRow));
        }

        /// <summary>
        /// Сворачивает все группы. Вызывается при загрузке проекта,
        /// чтобы список всегда открывался в предсказуемом виде.
        /// </summary>
        public void CollapseAllGroups()
        {
            _expandedGroups.Clear();
            RebuildElementRows();
            OnPropertyChanged(nameof(SelectedRow));
        }

        /// <summary>
        /// Пересобирает строки списка: группы и элементы в порядке страницы.
        /// </summary>
        public void RebuildElementRows()
        {
            var pageElements = _editor.Elements
                .Where(element =>
                    element.Page == _editor.CurrentPage &&
                    element is not ImageElement { IsTemplateOverlay: true })
                .ToList();

            var handledGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rows = new List<ElementListRow>(pageElements.Count);

            foreach (var element in pageElements)
            {
                string group = (element.Group ?? "").Trim();

                if (group.Length == 0)
                {
                    rows.Add(ElementListRow.ForElement(element));
                    continue;
                }

                if (!handledGroups.Add(group))
                    continue;

                var members = pageElements
                    .Where(item => string.Equals(
                        (item.Group ?? "").Trim(),
                        group,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();

                bool expanded = _expandedGroups.Contains(group);
                rows.Add(ElementListRow.ForGroup(group, members.Count, expanded));

                if (expanded)
                {
                    foreach (var member in members)
                        rows.Add(ElementListRow.ForElement(member, inGroup: true));
                }
            }

            ElementRows.Clear();

            foreach (var row in rows)
                ElementRows.Add(row);
        }

        private void OnElementChangedForRows(
            object? sender,
            ElementChangedEventArgs e)
        {
            if (e.PropertyName is nameof(Element.Name)
                or nameof(Element.Group)
                or nameof(Element.Page)
                or nameof(Element.HasBrokenAssets))
            {
                if (HasSelectedGroup && GetSelectedGroupMembers().Count == 0)
                    SetSelectedGroup(null);

                RebuildElementRows();
                OnPropertyChanged(nameof(SelectedRow));
            }

            if (HasSelectedGroup &&
                e.PropertyName is nameof(Element.X) or nameof(Element.Y))
            {
                OnPropertyChanged(nameof(SelectedGroupOrigin));
            }

            if (HasSelectedGroup && e.PropertyName == nameof(Element.Group))
                OnPropertyChanged(nameof(SelectedGroupSize));

            if (e.Element is ImageElement { IsTemplateOverlay: true } &&
                e.PropertyName is nameof(ImageElement.IsTemplateOverlay)
                    or nameof(ImageElement.OverlayAboveAll)
                    or nameof(ImageElement.OverlayHidden)
                    or nameof(ImageElement.ImageAssetId))
            {
                NotifyOverlayProperties();
            }
        }
    }
}
