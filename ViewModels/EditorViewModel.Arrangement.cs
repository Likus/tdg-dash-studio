// ============================================================================
// EditorViewModel.Arrangement.cs
// ============================================================================
// Выравнивание и распределение выделенной группы элементов.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Commands;

namespace tdg_dash_studio.ViewModels
{
    public partial class EditorViewModel
    {
        /// <summary>
        /// Выравнивает выделенные элементы на текущей странице.
        /// </summary>
        public void AlignSelection(ElementAlignment alignment)
        {
            var elements = GetPageSelection();

            if (elements.Count < 2)
            {
                _notificationService.ShowInfo(
                    "Для выравнивания выделите минимум два элемента.");
                return;
            }

            ApplyPlacements(ElementArrangementService.Align(elements, alignment));
        }

        /// <summary>
        /// Распределяет выделенные элементы с равным шагом между крайними.
        /// </summary>
        public void DistributeSelection(bool horizontal)
        {
            var elements = GetPageSelection();

            if (elements.Count < 3)
            {
                _notificationService.ShowInfo(
                    "Для распределения выделите минимум три элемента.");
                return;
            }

            ApplyPlacements(ElementArrangementService.Distribute(elements, horizontal));
        }

        private List<Element> GetPageSelection() =>
            SelectedElements
                .Where(element => element.Page == _editor.CurrentPage)
                .ToList();

        private void ApplyPlacements(IReadOnlyList<ElementPlacement> placements)
        {
            if (placements.Count == 0)
                return;

            var moves = placements
                .Select(placement => (
                    placement.Element,
                    placement.OldX,
                    placement.OldY,
                    placement.NewX,
                    placement.NewY))
                .ToList();

            _history.Execute(new MoveElements(moves));
        }
    }
}
