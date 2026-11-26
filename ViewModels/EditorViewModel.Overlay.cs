// ============================================================================
// EditorViewModel.Overlay.cs
// ============================================================================
// Подложка-макет текущей страницы: выбор изображения, слой и скрытие.
// Подложка хранится как служебный ImageElement и не попадает
// в список элементов и в экспорт.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.ObjectModel;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services.Commands;

namespace tdg_dash_studio.ViewModels
{
    public partial class EditorViewModel
    {
        /// <summary>
        /// Изображения библиотеки для выбора подложки.
        /// </summary>
        public ReadOnlyObservableCollection<ImageAsset> Images => _assets.Images;

        /// <summary>
        /// Варианты отображения подложки.
        /// </summary>
        public string[] OverlayModeOptions { get; } =
            { "Под всеми элементами", "Поверх всех элементов" };

        /// <summary>
        /// Есть ли подложка на текущей странице.
        /// </summary>
        public bool HasOverlay => FindOverlay() is not null;

        /// <summary>
        /// Скрыта ли подложка на текущей странице.
        /// </summary>
        public bool IsOverlayHidden => FindOverlay()?.OverlayHidden == true;

        /// <summary>
        /// Символ кнопки скрытия/показа подложки.
        /// </summary>
        public string OverlayVisibilityGlyph => IsOverlayHidden ? "🚫" : "👁";

        /// <summary>
        /// Выбранное изображение подложки.
        /// </summary>
        public ImageAsset? OverlayImage
        {
            get
            {
                var overlay = FindOverlay();

                return overlay is null || string.IsNullOrEmpty(overlay.ImageAssetId)
                    ? null
                    : _assets.FindImageById(overlay.ImageAssetId);
            }
            set
            {
                if (value is null)
                    return;

                var overlay = FindOverlay();

                if (overlay is null)
                {
                    var created = new ImageElement
                    {
                        Name = "Подложка",
                        Page = _editor.CurrentPage,
                        X = 0,
                        Y = 0,
                        Width = 1024,
                        Height = 600,
                        ImageAssetId = value.Id,
                        IsTemplateOverlay = true,
                        OverlayAboveAll = SelectedOverlayModeIndex == 1,
                        OverlayHidden = false
                    };

                    _history.Execute(new AddElement(_editor, created));
                }
                else if (!string.Equals(
                             overlay.ImageAssetId,
                             value.Id,
                             StringComparison.Ordinal))
                {
                    _history.Execute(new ChangeProperty<string>(
                        overlay,
                        (element, id) => ((ImageElement)element).ImageAssetId = id,
                        overlay.ImageAssetId,
                        value.Id,
                        nameof(ImageElement.ImageAssetId)));
                }

                NotifyOverlayProperties();
            }
        }

        /// <summary>
        /// Слой подложки: 0 — под всеми, 1 — поверх всех.
        /// </summary>
        public int SelectedOverlayModeIndex
        {
            get => FindOverlay()?.OverlayAboveAll == true ? 1 : 0;
            set
            {
                var overlay = FindOverlay();

                if (overlay is null)
                {
                    OnPropertyChanged();
                    return;
                }

                bool above = value == 1;

                if (overlay.OverlayAboveAll != above)
                {
                    _history.Execute(new ChangeProperty<bool>(
                        overlay,
                        (element, flag) => ((ImageElement)element).OverlayAboveAll = flag,
                        overlay.OverlayAboveAll,
                        above,
                        nameof(ImageElement.OverlayAboveAll)));
                }

                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Скрывает или показывает подложку текущей страницы.
        /// </summary>
        public void ToggleOverlayVisibility()
        {
            var overlay = FindOverlay();

            if (overlay is null)
                return;

            bool hidden = !overlay.OverlayHidden;

            _history.Execute(new ChangeProperty<bool>(
                overlay,
                (element, flag) => ((ImageElement)element).OverlayHidden = flag,
                overlay.OverlayHidden,
                hidden,
                nameof(ImageElement.OverlayHidden)));

            NotifyOverlayProperties();
        }

        private ImageElement? FindOverlay() =>
            _editor.Elements
                .OfType<ImageElement>()
                .FirstOrDefault(element =>
                    element.IsTemplateOverlay &&
                    element.Page == _editor.CurrentPage);

        private void NotifyOverlayProperties()
        {
            OnPropertyChanged(nameof(HasOverlay));
            OnPropertyChanged(nameof(IsOverlayHidden));
            OnPropertyChanged(nameof(OverlayVisibilityGlyph));
            OnPropertyChanged(nameof(OverlayImage));
            OnPropertyChanged(nameof(SelectedOverlayModeIndex));
        }
    }
}
