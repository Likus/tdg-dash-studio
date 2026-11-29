// ============================================================================
// ProjectFileAssociation.cs
// ============================================================================
// Связывает расширение .tdgds с портативной сборкой в текущем профиле
// Windows (HKCU): двойной клик по проекту открывает приложение.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Регистрирует .tdgds в HKEY_CURRENT_USER\Software\Classes.
    /// </summary>
    public static class ProjectFileAssociation
    {
        private const string ProgId = "TDGDashStudio.Project";
        private const string Extension = ".tdgds";
        private const string Description = "Проект TDG Dash Studio";

        private const int ShcneAssocChanged = 0x08000000;
        private const uint ShcnfIdList = 0x0000;

        /// <summary>
        /// Проверяет, что .tdgds уже открывается указанным exe.
        /// </summary>
        public static bool IsRegistered(string executablePath)
        {
            if (!OperatingSystem.IsWindows() ||
                string.IsNullOrWhiteSpace(executablePath))
            {
                return false;
            }

            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    $@"Software\Classes\{ProgId}\shell\open\command");

                string? command = key?.GetValue(null) as string;
                return string.Equals(
                    command,
                    BuildCommand(executablePath),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Регистрирует текущий exe как обработчик .tdgds.
        /// </summary>
        public static bool TryRegister(string executablePath, out string error)
        {
            error = "";

            if (!OperatingSystem.IsWindows())
            {
                error = "Ассоциация файлов поддерживается только в Windows.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(executablePath) ||
                !File.Exists(executablePath))
            {
                error = "Исполняемый файл приложения не найден.";
                return false;
            }

            try
            {
                string exe = Path.GetFullPath(executablePath);

                using var classes = Registry.CurrentUser.CreateSubKey(
                    @"Software\Classes",
                    writable: true);

                if (classes is null)
                {
                    error = "Нет доступа к HKEY_CURRENT_USER\\Software\\Classes.";
                    return false;
                }

                using (var progId = classes.CreateSubKey(ProgId, writable: true))
                {
                    progId.SetValue(null, Description);

                    using (var icon = progId.CreateSubKey("DefaultIcon", writable: true))
                        icon.SetValue(null, $"\"{exe}\",0");

                    using (var command = progId.CreateSubKey(
                               @"shell\open\command",
                               writable: true))
                    {
                        command.SetValue(null, BuildCommand(exe));
                    }
                }

                using (var extension = classes.CreateSubKey(
                           Extension,
                           writable: true))
                {
                    extension.SetValue(null, ProgId);

                    using var openWith = extension.CreateSubKey(
                        "OpenWithProgids",
                        writable: true);

                    openWith.SetValue(ProgId, Array.Empty<byte>());
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            NotifyShell();
            return true;
        }

        /// <summary>
        /// Убирает связь расширения с приложением.
        /// </summary>
        public static bool TryUnregister(out string error)
        {
            error = "";

            if (!OperatingSystem.IsWindows())
            {
                error = "Ассоциация файлов поддерживается только в Windows.";
                return false;
            }

            try
            {
                using var classes = Registry.CurrentUser.OpenSubKey(
                    @"Software\Classes",
                    writable: true);

                if (classes is null)
                {
                    error = "Нет доступа к HKEY_CURRENT_USER\\Software\\Classes.";
                    return false;
                }

                classes.DeleteSubKeyTree(ProgId, throwOnMissingSubKey: false);

                using var extension = classes.OpenSubKey(
                    Extension,
                    writable: true);

                if (extension is not null)
                {
                    if (string.Equals(
                            extension.GetValue(null) as string,
                            ProgId,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        extension.DeleteValue("", throwOnMissingValue: false);
                    }

                    using var openWith = extension.OpenSubKey(
                        "OpenWithProgids",
                        writable: true);

                    openWith?.DeleteValue(ProgId, throwOnMissingValue: false);
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            NotifyShell();
            return true;
        }

        private static string BuildCommand(string executablePath) =>
            $"\"{Path.GetFullPath(executablePath)}\" \"%1\"";

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(
            int eventId,
            uint flags,
            IntPtr item1,
            IntPtr item2);

        private static void NotifyShell()
        {
            try
            {
                SHChangeNotify(ShcneAssocChanged, ShcnfIdList, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
                // Проводник обновится сам; уведомление не критично.
            }
        }
    }
}
