// ============================================================================
// ElementGroupService.cs
// ============================================================================
// Группы элементов по полю GROUP: поиск участников и имя новой группы.
// Поле GROUP уже есть в формате scr.txt, поэтому редактор использует его
// без расширения формата проекта.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Работа с логическими группами элементов.
    /// </summary>
    public static class ElementGroupService
    {
        /// <summary>
        /// Возвращает всех участников группы элемента на той же странице.
        /// Для элемента без группы — только он сам.
        /// </summary>
        public static IReadOnlyList<Element> GetGroupMembers(
            IEnumerable<Element> elements,
            Element member)
        {
            if (string.IsNullOrWhiteSpace(member.Group))
                return new[] { member };

            string group = member.Group.Trim();

            return elements
                .Where(element =>
                    element.Page == member.Page &&
                    string.Equals(
                        (element.Group ?? "").Trim(),
                        group,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// Подбирает имя группы для выделения: если все уже в одной
        /// группе — её имя, иначе первое свободное «Группа N».
        /// </summary>
        public static string ResolveGroupName(
            IReadOnlyList<Element> selection,
            IEnumerable<Element> pageElements)
        {
            string? common = null;

            foreach (var element in selection)
            {
                string group = (element.Group ?? "").Trim();

                if (group.Length == 0)
                {
                    common = null;
                    break;
                }

                if (common is null)
                {
                    common = group;
                }
                else if (!string.Equals(common, group, StringComparison.OrdinalIgnoreCase))
                {
                    common = null;
                    break;
                }
            }

            if (!string.IsNullOrEmpty(common))
                return common;

            var used = pageElements
                .Select(element => (element.Group ?? "").Trim())
                .Where(group => group.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            for (int number = 1; ; number++)
            {
                string candidate = $"Группа {number}";

                if (!used.Contains(candidate))
                    return candidate;
            }
        }
    }
}
