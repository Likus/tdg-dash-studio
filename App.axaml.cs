// ============================================================================
// App.axaml.cs
// ============================================================================
// Создаёт главное окно и подключает приём запросов от второго экземпляра.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using tdg_dash_studio.Services;

namespace tdg_dash_studio;

public partial class App : Application
{
    /// <summary>
    /// Сервис единственного экземпляра, созданный в Program.Main.
    /// </summary>
    public static SingleInstanceService? SingleInstance { get; set; }

    /// <summary>
    /// Проект, переданный аргументом запуска. Забирается главным окном
    /// после загрузки последнего сеанса.
    /// </summary>
    public static string? StartupProjectPath { get; set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            UiLayoutSettings settings = UiLayoutSettingsService.Load();
            RequestedThemeVariant = string.Equals(
                settings.Theme,
                "Light",
                StringComparison.OrdinalIgnoreCase)
                ? ThemeVariant.Light
                : ThemeVariant.Dark;

            desktop.MainWindow = new MainWindow();

            if (SingleInstance is { } instance)
            {
                instance.ProjectRequested += path =>
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (desktop.MainWindow is MainWindow window)
                            _ = window.OpenProjectFromExternalAsync(path);
                    });
                };

                instance.StartListening();
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
