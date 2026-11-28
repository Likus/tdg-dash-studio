// ============================================================================
// CanvasView.Preview.cs
// ============================================================================
// Снимок текущей страницы для миниатюры в списке недавних проектов.
// Служебная графика, сетка и выделение на снимок не попадают.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;
using Avalonia;
using Avalonia.Media.Imaging;

namespace tdg_dash_studio.Views
{
    public partial class CanvasView
    {
        private const int PreviewWidth = 320;
        private const int PreviewHeight = 188;

        /// <summary>
        /// Сохраняет PNG-миниатюру текущей страницы.
        /// </summary>
        public bool TrySavePreview(string path)
        {
            if (_viewModel is null || string.IsNullOrWhiteSpace(path))
                return false;

            bool oldTech = _techGraphicsVisible;
            bool oldGrid = GridLayer.IsVisible;
            bool oldMarquee = _marquee?.IsVisible == true;

            try
            {
                _techGraphicsVisible = false;
                GridLayer.IsVisible = false;
                SelectionFrameControl.IsVisible = false;
                BarTImageFrameControl.IsVisible = false;
                BarLFillFrameControl.IsVisible = false;
                SetArrowGuideVisibility(false);
                HideSnapGuides();

                if (_marquee is not null)
                    _marquee.IsVisible = false;

                SyncElementVisuals();
                ElementsCanvas.UpdateLayout();

                var full = new RenderTargetBitmap(
                    new PixelSize(1024, 600));
                full.Render(ElementsCanvas);

                var thumbnail = new RenderTargetBitmap(
                    new PixelSize(PreviewWidth, PreviewHeight));

                using (var context = thumbnail.CreateDrawingContext())
                {
                    context.DrawImage(
                        full,
                        new Rect(0, 0, PreviewWidth, PreviewHeight));
                }

                string? directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                thumbnail.Save(path, new PngBitmapEncoderOptions());
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                _techGraphicsVisible = oldTech;
                GridLayer.IsVisible = oldGrid;

                if (_marquee is not null)
                    _marquee.IsVisible = oldMarquee;

                SyncElementVisuals();
                UpdateSelectionFrame();
                UpdateArrowGuide();
            }
        }
    }
}
