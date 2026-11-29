// ============================================================================
// UiLayoutSettings.cs
// ============================================================================
// Сохраняемые размеры панелей главного окна.
// Это настройка интерфейса, а не данные проекта: она живёт отдельно
// от .tdgds и применяется ко всем проектам.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Размеры левой и правой панелей и пропорции правой панели.
    /// </summary>
    public sealed class UiLayoutSettings
    {
        /// <summary>Ширина левой панели в пикселях.</summary>
        public double LeftPanelWidth { get; set; } = 250;

        /// <summary>Ширина правой панели в пикселях.</summary>
        public double RightPanelWidth { get; set; } = 300;

        /// <summary>Вес верхней части правой панели (свойства).</summary>
        public double PropertiesWeight { get; set; } = 2;

        /// <summary>Вес нижней части правой панели (библиотека).</summary>
        public double LibraryWeight { get; set; } = 3;

        /// <summary>Высота раскрытой панели симуляции в пикселях.</summary>
        public double SimulationHeight { get; set; } = 280;

        /// <summary>Тема оформления: Dark или Light.</summary>
        public string Theme { get; set; } = "Dark";

        /// <summary>Путь к PNG-заставке по умолчанию, если у проекта нет своей.</summary>
        public string SplashImagePath { get; set; } = "";
    }
}
