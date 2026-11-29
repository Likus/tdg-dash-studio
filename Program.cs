// ============================================================================
// Program.cs
// ============================================================================
// Точка входа: разбор аргументов запуска и контроль единственного
// экземпляра приложения.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using Avalonia;
using System;
using tdg_dash_studio.Services;

namespace tdg_dash_studio;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        string? projectPath = SingleInstanceService.ExtractProjectPath(args);

        using var singleInstance = new SingleInstanceService();

        if (!singleInstance.IsOwner)
        {
            // Приложение уже запущено: активируем его и передаём проект.
            SingleInstanceService.TryRequestActivation(projectPath);
            return;
        }

        App.SingleInstance = singleInstance;
        App.StartupProjectPath = projectPath;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
