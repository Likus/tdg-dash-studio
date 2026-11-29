// ============================================================================
// ProjectStorage.cs
// ============================================================================
// Сервис для работы с файловой системой проекта.
// Отвечает за сохранение/загрузку .tdgds (ZIP), автосейв, контрольные суммы.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Threading;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Serialization;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Сервис для сохранения и загрузки проектов в формате .tdgds (ZIP-архив).
    /// </summary>
    public class ProjectStorage
    {
        private const string WorkDirectoryName = "_work";

        private readonly string _baseDirectory;
        private readonly string _workDir;
        private const string ProjectFileName = "project.json";
        private const string ChecksumFileName = "checksum.sha256";

        private readonly List<string> _loadWarnings = new();

        /// <summary>
        /// Некритичные замечания, возникшие при последней загрузке project.json
        /// (например, более новая версия формата). Очищаются при каждом чтении.
        /// </summary>
        public IReadOnlyList<string> LoadWarnings => _loadWarnings;

        /// <summary>
        /// Создаёт экземпляр ProjectStorage.
        /// Рабочая папка _work/ будет создана рядом с исполняемым файлом приложения.
        /// </summary>
        public ProjectStorage()
            : this(AppDomain.CurrentDomain.BaseDirectory)
        {
        }

        /// <summary>
        /// Создаёт экземпляр ProjectStorage с явной базовой папкой.
        /// Нужен тестам и сценариям, где _work/ лежит не рядом с exe.
        /// </summary>
        public ProjectStorage(string baseDirectory)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory))
                throw new ArgumentException(
                    "Базовая папка не задана.",
                    nameof(baseDirectory));

            _baseDirectory = Path.GetFullPath(baseDirectory);
            _workDir = Path.Combine(_baseDirectory, WorkDirectoryName);
        }

        /// <summary>
        /// Создаёт структуру рабочей папки, если она не существует.
        /// </summary>
        public void InitializeWorkDirectory()
        {
            CleanupOldWorkDirectories();

            Directory.CreateDirectory(_workDir);
            Directory.CreateDirectory(Path.Combine(_workDir, "assets", "images"));
            Directory.CreateDirectory(Path.Combine(_workDir, "assets", "fonts"));
            Directory.CreateDirectory(Path.Combine(_workDir, "assets", "splash"));
        }

        /// <summary>
        /// Полностью очищает рабочую папку.
        /// Если файлы ещё заняты открытым проектом, папка сначала
        /// переименовывается в резервную, а работа продолжается в новой.
        /// Это не даёт одному занятому шрифту уронить создание/открытие проекта.
        /// </summary>
        public void ClearWorkDirectory()
        {
            if (!Directory.Exists(_workDir))
            {
                InitializeWorkDirectory();
                return;
            }

            ClearReadOnlyAttributes(_workDir);

            if (TryDeleteDirectory(_workDir))
            {
                InitializeWorkDirectory();
                return;
            }

            string parent = Path.GetDirectoryName(_workDir)
                            ?? throw new IOException(
                                "Не удалось определить папку для _work.");
            string oldPath = Path.Combine(
                parent,
                $"{Path.GetFileName(_workDir)}.old-{DateTime.Now:yyyyMMddHHmmssfff}");

            try
            {
                Directory.Move(_workDir, oldPath);
            }
            catch (Exception ex)
            {
                throw new IOException(
                    "Не удалось очистить рабочую папку: файлы проекта " +
                    "остаются занятыми.", ex);
            }

            InitializeWorkDirectory();
            TryDeleteDirectory(oldPath);
        }

        /// <summary>
        /// Удаляет старые рабочие папки, оставшиеся после аварийной замены.
        /// Занятые файлы будут удалены при следующем запуске.
        /// </summary>
        private void CleanupOldWorkDirectories()
        {
            string? parent = Path.GetDirectoryName(_workDir);
            if (string.IsNullOrEmpty(parent) || !Directory.Exists(parent))
                return;

            string prefix = Path.GetFileName(_workDir) + ".old-";

            try
            {
                foreach (string directory in Directory.GetDirectories(
                             parent,
                             prefix + "*"))
                {
                    TryDeleteDirectory(directory);
                }
            }
            catch
            {
                // Уборка не должна мешать открытию проекта.
            }
        }

        /// <summary>
        /// Снимает атрибут ReadOnly с файлов и папок перед удалением.
        /// File.Copy сохраняет атрибуты источника, а Directory.Delete
        /// в .NET не удаляет папку, если внутри есть read-only файлы.
        /// </summary>
        private static void ClearReadOnlyAttributes(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                    return;

                foreach (string file in Directory.EnumerateFiles(
                             path,
                             "*",
                             SearchOption.AllDirectories))
                {
                    try
                    {
                        var attributes = File.GetAttributes(file);
                        if ((attributes & FileAttributes.ReadOnly) != 0)
                            File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);
                    }
                    catch
                    {
                        // Файл может быть занят: попытка удаления ниже
                        // сама сообщит об этом.
                    }
                }

                foreach (string directory in Directory.EnumerateDirectories(
                             path,
                             "*",
                             SearchOption.AllDirectories))
                {
                    try
                    {
                        var attributes = File.GetAttributes(directory);
                        if ((attributes & FileAttributes.ReadOnly) != 0)
                            File.SetAttributes(directory, attributes & ~FileAttributes.ReadOnly);
                    }
                    catch
                    {
                        // См. выше.
                    }
                }

                var rootAttributes = File.GetAttributes(path);
                if ((rootAttributes & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(path, rootAttributes & ~FileAttributes.ReadOnly);
            }
            catch
            {
                // Уборка атрибутов не должна скрывать исходную ошибку удаления.
            }
        }

        /// <summary>
        /// Переносит папку, повторяя попытку при кратковременной блокировке
        /// файлов (антивирус, индексатор, только что закрытый поток).
        /// </summary>
        private static void MoveDirectoryWithRetry(
            string source,
            string destination)
        {
            const int attempts = 4;

            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    Directory.Move(source, destination);
                    return;
                }
                catch (IOException) when (attempt < attempts)
                {
                    Thread.Sleep(50 * attempt);
                }
                catch (UnauthorizedAccessException) when (attempt < attempts)
                {
                    Thread.Sleep(50 * attempt);
                }
            }
        }

        /// <summary>
        /// Пытается удалить папку несколько раз: файлы могут освободиться
        /// с небольшой задержкой после закрытия вьюх и шрифтов.
        /// </summary>
        private static bool TryDeleteDirectory(string path)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    if (!Directory.Exists(path))
                        return true;

                    ClearReadOnlyAttributes(path);
                    Directory.Delete(path, recursive: true);
                    return true;
                }
                catch (IOException) when (attempt < 2)
                {
                    Thread.Sleep(100);
                }
                catch (UnauthorizedAccessException) when (attempt < 2)
                {
                    Thread.Sleep(100);
                }
                catch
                {
                    return false;
                }
            }

            return !Directory.Exists(path);
        }

        /// <summary>
        /// Копирует файл изображения в рабочую папку.
        /// </summary>
        /// <param name="sourcePath">Путь к исходному файлу.</param>
        /// <param name="fileName">Имя файла (например, "logo.png").</param>
        /// <returns>Относительный путь внутри _work/ (например, "assets/images/logo.png").</returns>
        public string CopyImageToWork(string sourcePath, string fileName)
        {
            var relativePath = Path.Combine("assets", "images", fileName);
            var destPath = Path.Combine(_workDir, relativePath);
            
            if (File.Exists(destPath))
            {
                var ext = Path.GetExtension(fileName);
                var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                var uniqueName = $"{nameWithoutExt}_{Guid.NewGuid():N}{ext}";
                relativePath = Path.Combine("assets", "images", uniqueName);
                destPath = Path.Combine(_workDir, relativePath);
            }
            
            File.Copy(sourcePath, destPath, overwrite: false);
            File.SetAttributes(destPath, FileAttributes.Normal);
            return relativePath;
        }

        /// <summary>
        /// Копирует файл шрифта в рабочую папку.
        /// </summary>
        /// <param name="sourcePath">Путь к исходному файлу.</param>
        /// <param name="fileName">Имя файла (например, "Magistral.fon").</param>
        /// <returns>Относительный путь внутри _work/ (например, "assets/fonts/Magistral.fon").</returns>
        public string CopyFontToWork(string sourcePath, string fileName)
        {
            var relativePath = Path.Combine("assets", "fonts", fileName);
            var destPath = Path.Combine(_workDir, relativePath);
            
            if (File.Exists(destPath))
            {
                var ext = Path.GetExtension(fileName);
                var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                var uniqueName = $"{nameWithoutExt}_{Guid.NewGuid():N}{ext}";
                relativePath = Path.Combine("assets", "fonts", uniqueName);
                destPath = Path.Combine(_workDir, relativePath);
            }
            
            File.Copy(sourcePath, destPath, overwrite: false);
            File.SetAttributes(destPath, FileAttributes.Normal);
            return relativePath;
        }

        /// <summary>
        /// Копирует заставку проекта в отдельную папку рабочего каталога.
        /// Файл не попадает в библиотеку ресурсов.
        /// </summary>
        /// <param name="sourcePath">Путь к PNG-файлу.</param>
        /// <returns>Относительный путь внутри _work/.</returns>
        public string CopySplashToWork(string sourcePath)
        {
            if (string.IsNullOrWhiteSpace(sourcePath))
                throw new ArgumentException(
                    "Путь к заставке не задан.",
                    nameof(sourcePath));

            string source = Path.GetFullPath(sourcePath);
            string relativePath = Path.Combine(
                "assets",
                "splash",
                "logo.png");
            string destPath = Path.Combine(_workDir, relativePath);

            Directory.CreateDirectory(
                Path.GetDirectoryName(destPath)!);

            if (!string.Equals(
                    source,
                    Path.GetFullPath(destPath),
                    StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(source, destPath, overwrite: true);
                File.SetAttributes(destPath, FileAttributes.Normal);
            }

            return relativePath;
        }

        /// <summary>
        /// Преобразует путь внутри _work/ в полный путь.
        /// </summary>
        public string GetWorkPath(string relativePath) =>
            Path.Combine(
                _workDir,
                relativePath.Replace('/', Path.DirectorySeparatorChar));

        /// <summary>
        /// Сохраняет ProjectDocument в project.json внутри рабочей папки.
        /// </summary>
        /// <param name="document">Документ проекта для сохранения.</param>
        public void SaveProjectJson(ProjectDocument document)
        {
            var jsonPath = Path.Combine(_workDir, ProjectFileName);
            var json = ProjectJsonSerializer.Serialize(document);
            WriteAtomic(jsonPath, tempPath => File.WriteAllText(tempPath, json));
        }

        /// <summary>
        /// Атомарно записывает файл: сначала во временный .tmp, затем заменяет основной.
        /// Временный файл удаляется в любом случае, чтобы не оставлять мусор.
        /// </summary>
        private static void WriteAtomic(string path, Action<string> write)
        {
            string tempPath = path + ".tmp";

            try
            {
                write(tempPath);
                File.Move(tempPath, path, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }

        /// <summary>
        /// Загружает ProjectDocument из project.json внутри рабочей папки.
        /// Проверяет формат и версию: несовместимый файл отклоняется с понятной ошибкой,
        /// а некритичные расхождения (например, более новая версия) попадают в LoadWarnings.
        /// </summary>
        /// <returns>Документ проекта или null, если файл не существует.</returns>
        /// <exception cref="InvalidDataException">Файл повреждён или создан другим приложением.</exception>
        public ProjectDocument? LoadProjectJson()
        {
            _loadWarnings.Clear();
            return ReadProjectJson(_workDir, _loadWarnings);
        }

        /// <summary>
        /// Читает и валидирует project.json из указанной папки.
        /// Битые элементы пропускаются, их причины добавляются в <paramref name="warnings"/>.
        /// </summary>
        private static ProjectDocument? ReadProjectJson(
            string directory,
            List<string> warnings)
        {
            var jsonPath = Path.Combine(directory, ProjectFileName);

            if (!File.Exists(jsonPath))
                return null;

            string json;

            try
            {
                json = File.ReadAllText(jsonPath);
            }
            catch (IOException ex)
            {
                throw new InvalidDataException(
                    "Не удалось прочитать project.json.",
                    ex);
            }

            ProjectDocument? document;

            try
            {
                document = ProjectJsonSerializer.Deserialize(json, warnings);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                throw new InvalidDataException(
                    "Файл project.json повреждён и не может быть прочитан.",
                    ex);
            }

            if (document == null)
            {
                throw new InvalidDataException("Файл project.json пуст или повреждён.");
            }

            ValidateMetadata(document, warnings);
            return document;
        }

        /// <summary>
        /// Проверяет метаданные документа. Ошибки формата считаются критичными,
        /// расхождения версии — предупреждениями (пользователь должен иметь шанс открыть проект).
        /// </summary>
        private static void ValidateMetadata(
            ProjectDocument document,
            List<string> warnings)
        {
            var metadata = document.Metadata;

            if (metadata == null)
            {
                throw new InvalidDataException("В файле отсутствуют метаданные проекта.");
            }

            if (string.IsNullOrWhiteSpace(metadata.Format))
            {
                warnings.Add("В файле не указан формат проекта.");
            }
            else if (!string.Equals(metadata.Format, AppInfo.FormatId, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Неизвестный формат проекта: \"{metadata.Format}\".");
            }

            if (string.IsNullOrWhiteSpace(metadata.Version))
            {
                warnings.Add("В файле не указана версия формата.");
                return;
            }

            if (!Version.TryParse(metadata.Version, out var fileVersion) ||
                !Version.TryParse(AppInfo.FormatVersion, out var appVersion))
            {
                warnings.Add($"Версия формата \"{metadata.Version}\" не распознана.");
                return;
            }

            if (fileVersion.Major > appVersion.Major)
            {
                warnings.Add(
                    $"Проект создан в более новой версии формата ({metadata.Version}). Возможны ошибки отображения.");
            }
            else if (fileVersion > appVersion)
            {
                warnings.Add(
                    $"Проект создан в более новой минорной версии формата ({metadata.Version}). Неизвестные поля будут проигнорированы.");
            }
            else if (fileVersion.Major < appVersion.Major)
            {
                ProjectMigrations.Apply(document, fileVersion, warnings);
            }
        }

        /// <summary>
        /// Убирает повреждённый project.json из рабочей папки, чтобы автосейв не затёр его.
        /// </summary>
        /// <returns>Путь к сохранённой копии или null, если файла нет.</returns>
        public string? QuarantineProjectJson()
        {
            var jsonPath = Path.Combine(_workDir, ProjectFileName);
            if (!File.Exists(jsonPath))
            {
                return null;
            }

            var quarantinePath = Path.Combine(
                _workDir,
                $"project.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json");

            File.Move(jsonPath, quarantinePath, overwrite: true);
            return quarantinePath;
        }

        /// <summary>
        /// Вычисляет SHA256 для всех файлов в рабочей папке и сохраняет в checksum.sha256.
        /// Пути внутри контрольной суммы всегда разделены "/" — так архив
        /// остаётся корректным и на другой платформе.
        /// </summary>
        public void CalculateChecksum() => CalculateChecksum(_workDir);

        private static void CalculateChecksum(string directory)
        {
            var checksumPath = Path.Combine(directory, ChecksumFileName);
            var lines = new List<string>();

            foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file) == ChecksumFileName)
                    continue;

                string relativePath = NormalizeRelativePath(
                    Path.GetRelativePath(directory, file));

                using var sha256 = SHA256.Create();
                using var stream = File.OpenRead(file);
                var hash = sha256.ComputeHash(stream);
                var hashString = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();

                lines.Add($"{hashString}  {relativePath}");
            }

            lines.Sort();

            WriteAtomic(checksumPath, tempPath => File.WriteAllLines(tempPath, lines));
        }

        /// <summary>
        /// Проверяет целостность файлов по контрольной сумме.
        /// </summary>
        /// <returns>True, если все хеши совпадают; иначе False.</returns>
        public bool VerifyChecksum() => VerifyChecksum(_workDir);

        private static bool VerifyChecksum(string directory)
        {
            var checksumPath = Path.Combine(directory, ChecksumFileName);

            if (!File.Exists(checksumPath))
            {
                return false;
            }

            var storedLines = File.ReadAllLines(checksumPath);

            using var sha256 = SHA256.Create();

            foreach (var line in storedLines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split("  ", 2);
                if (parts.Length != 2)
                    continue;

                var expectedHash = parts[0];
                string relativePath = parts[1];

                // Старые контрольные суммы могли быть записаны с "\"
                // или содержать путь за пределами архива.
                if (relativePath.Contains("..", StringComparison.Ordinal) ||
                    Path.IsPathRooted(relativePath))
                {
                    return false;
                }

                var filePath = Path.Combine(
                    directory,
                    relativePath.Replace('/', Path.DirectorySeparatorChar));

                if (!File.Exists(filePath))
                {
                    return false;
                }

                using var stream = File.OpenRead(filePath);
                var actualHash = sha256.ComputeHash(stream);
                var actualHashString = BitConverter.ToString(actualHash).Replace("-", "").ToLowerInvariant();

                if (actualHashString != expectedHash)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Приводит относительный путь к виду, не зависящему от платформы.
        /// </summary>
        private static string NormalizeRelativePath(string relativePath) =>
            relativePath
                .Replace('\\', '/')
                .TrimStart('.', '/');

        /// <summary>
        /// Упаковывает рабочую папку в .tdgds.
        /// Архив сначала создаётся во временном .tmp и только потом заменяет основной файл.
        /// Если файл уже существует, создаёт резервную копию (.bak) перед перезаписью.
        /// При ошибке записи автоматически восстанавливает бэкап.
        /// Контрольная сумма вычисляется внутри метода и удаляется из рабочей папки после упаковки.
        /// </summary>
        public void SaveToFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Путь к файлу проекта не задан.", nameof(filePath));

            InitializeWorkDirectory();

            var backupPath = filePath + ".bak";
            var tempPath = filePath + ".tmp";
            bool backupCreated = false;

            try
            {
                CalculateChecksum();

                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }

                ZipFile.CreateFromDirectory(_workDir, tempPath);

                if (File.Exists(filePath))
                {
                    if (File.Exists(backupPath))
                    {
                        File.Delete(backupPath);
                    }
                    
                    File.Move(filePath, backupPath);
                    backupCreated = true;
                }

                File.Move(tempPath, filePath);
            }
            catch
            {
                if (backupCreated && File.Exists(backupPath) && !File.Exists(filePath))
                {
                    File.Move(backupPath, filePath);
                }
                throw;
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }

                var checksumPath = Path.Combine(_workDir, ChecksumFileName);
                if (File.Exists(checksumPath))
                {
                    File.Delete(checksumPath);
                }
            }
        }

        /// <summary>
        /// Распаковывает .tdgds в отдельную временную папку, проверяет
        /// контрольную сумму и project.json, и только после успешной
        /// проверки заменяет рабочую папку _work/.
        /// Неудачное открытие не уничтожает текущий проект.
        /// </summary>
        public ProjectLoadResult LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Путь к файлу проекта не задан.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Файл проекта не найден: {filePath}", filePath);

            string stagingDir = Path.Combine(
                _baseDirectory,
                $"{WorkDirectoryName}.loading-{Guid.NewGuid():N}");

            try
            {
                Directory.CreateDirectory(stagingDir);

                try
                {
                    ZipFile.ExtractToDirectory(filePath, stagingDir);
                }
                catch (InvalidDataException ex)
                {
                    throw new InvalidDataException(
                        "Файл не является корректным архивом проекта.",
                        ex);
                }

                ClearReadOnlyAttributes(stagingDir);

                bool isChecksumValid = VerifyChecksum(stagingDir);

                var warnings = new List<string>();
                var document = ReadProjectJson(stagingDir, warnings);

                if (document is null)
                {
                    throw new InvalidDataException(
                        "В архиве отсутствует project.json.");
                }

                var checksumPath = Path.Combine(stagingDir, ChecksumFileName);
                if (File.Exists(checksumPath))
                    File.Delete(checksumPath);

                ReplaceWorkDirectory(stagingDir);

                _loadWarnings.Clear();
                _loadWarnings.AddRange(warnings);

                return new ProjectLoadResult(document, isChecksumValid, warnings);
            }
            catch
            {
                TryDeleteDirectory(stagingDir);
                throw;
            }
        }

        /// <summary>
        /// Заменяет _work/ подготовленной папкой. Если старую папку нельзя
        /// удалить (файлы заняты), она сначала переименовывается.
        /// </summary>
        private void ReplaceWorkDirectory(string stagingDir)
        {
            Directory.CreateDirectory(_baseDirectory);

            if (Directory.Exists(_workDir) && !TryDeleteDirectory(_workDir))
            {
                string oldPath = Path.Combine(
                    _baseDirectory,
                    $"{WorkDirectoryName}.old-{DateTime.Now:yyyyMMddHHmmssfff}");

                try
                {
                    MoveDirectoryWithRetry(_workDir, oldPath);
                }
                catch (Exception ex)
                {
                    throw new IOException(
                        "Не удалось освободить рабочую папку: файлы проекта " +
                        "остаются занятыми.",
                        ex);
                }

                try
                {
                    MoveDirectoryWithRetry(stagingDir, _workDir);
                }
                catch
                {
                    // Возвращаем прежнюю папку, чтобы не оставить проект
                    // без рабочего каталога.
                    try
                    {
                        MoveDirectoryWithRetry(oldPath, _workDir);
                    }
                    catch
                    {
                        // Ошибка восстановления не должна скрывать исходную.
                    }

                    throw;
                }

                TryDeleteDirectory(oldPath);
            }
            else
            {
                MoveDirectoryWithRetry(stagingDir, _workDir);
            }

            // Проект может не содержать изображений или шрифтов,
            // но следующие добавления ассетов должны куда-то попасть.
            Directory.CreateDirectory(Path.Combine(_workDir, "assets", "images"));
            Directory.CreateDirectory(Path.Combine(_workDir, "assets", "fonts"));
        }
    }
}