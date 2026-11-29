// ============================================================================
// SingleInstanceService.cs
// ============================================================================
// Один экземпляр приложения на пользователя. Второй запуск не открывает
// новое окно, а передаёт путь к проекту уже запущенному приложению
// через именованный канал.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Следит за единственным экземпляром приложения и принимает
    /// запросы на открытие проекта.
    /// </summary>
    public sealed class SingleInstanceService : IDisposable
    {
        private const string MutexName = @"Local\TDGDashStudio.SingleInstance";
        private const string PipeName = "TDGDashStudio.OpenProject";
        private const int ForwardingTimeoutMs = 2000;

        private readonly Mutex _mutex;
        private readonly CancellationTokenSource _cancellation = new();

        private NamedPipeServerStream? _server;
        private Task? _listener;

        /// <summary>
        /// Создаёт сервис и определяет, является ли процесс первым.
        /// </summary>
        public SingleInstanceService()
        {
            _mutex = new Mutex(
                initiallyOwned: true,
                name: MutexName,
                out bool createdNew);

            IsOwner = createdNew;
        }

        /// <summary>
        /// True, если это первый экземпляр приложения.
        /// </summary>
        public bool IsOwner { get; }

        /// <summary>
        /// Возникает при запросе из второго экземпляра.
        /// Передаётся путь к проекту или null, если нужна только активация.
        /// </summary>
        public event Action<string?>? ProjectRequested;

        /// <summary>
        /// Запускает приём запросов. Вызывать только у первого экземпляра.
        /// </summary>
        public void StartListening()
        {
            if (!IsOwner || _listener is not null)
                return;

            _listener = Task.Run(ListenAsync);
        }

        /// <summary>
        /// Передаёт уже запущенному приложению путь к проекту.
        /// </summary>
        /// <returns>True, если запрос доставлен.</returns>
        public static bool TryRequestActivation(
            string? projectPath,
            int timeoutMs = ForwardingTimeoutMs)
        {
            long deadline = Environment.TickCount64 + timeoutMs;

            do
            {
                try
                {
                    using var client = new NamedPipeClientStream(
                        ".",
                        PipeName,
                        PipeDirection.Out);
                    client.Connect(250);

                    using var writer = new StreamWriter(
                        client,
                        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                    writer.WriteLine(projectPath ?? "");
                    writer.Flush();

                    return true;
                }
                catch (IOException)
                {
                    // Первый экземпляр ещё поднимает канал.
                }
                catch (TimeoutException)
                {
                    // См. выше.
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }

                Thread.Sleep(100);
            }
            while (Environment.TickCount64 < deadline);

            return false;
        }

        /// <summary>
        /// Извлекает путь к проекту из аргументов командной строки.
        /// Все прочие аргументы игнорируются.
        /// </summary>
        public static string? ExtractProjectPath(string[]? args)
        {
            if (args is null)
                return null;

            foreach (string raw in args)
            {
                string value = (raw ?? "").Trim().Trim('"');
                if (value.Length == 0)
                    continue;

                // Параметры запуска (--x, /x) проектом не являются.
                if (value.StartsWith("-", StringComparison.Ordinal) ||
                    value.StartsWith("/", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(
                        Path.GetExtension(value),
                        AppInfo.ProjectFileExtension,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return Path.GetFullPath(value);
            }

            return null;
        }

        private async Task ListenAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                try
                {
                    using var server = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.In,
                        maxNumberOfServerInstances: 1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);

                    _server = server;
                    await server.WaitForConnectionAsync(_cancellation.Token);

                    using var reader = new StreamReader(server, Encoding.UTF8);
                    string? line = await reader.ReadLineAsync(_cancellation.Token);
                    ProjectRequested?.Invoke(NormalizeMessage(line));
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (IOException)
                {
                    // Клиент отключился до передачи пути: ждём следующий.
                }
                catch (Exception)
                {
                    // Сбой IPC не должен ронять приложение.
                }
            }
        }

        private static string? NormalizeMessage(string? message)
        {
            string value = (message ?? "").Trim().Trim('"');
            return value.Length == 0 ? null : value;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _cancellation.Cancel();
            _server?.Dispose();

            try
            {
                _listener?.Wait(TimeSpan.FromSeconds(1));
            }
            catch
            {
                // Завершение слушателя не должно мешать выходу.
            }

            _cancellation.Dispose();
            _mutex.Dispose();
        }
    }
}
