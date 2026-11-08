// ============================================================================
// ProjectStorage.cs
// ============================================================================
// Сервис для работы с файловой системой проекта.
// Отвечает за сохранение/загрузку .tdgds (ZIP), автосейв, контрольные суммы.
// 
// Автор: Likus
// 08.11.2026
// ============================================================================

using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Security.Cryptography;
using System.Collections.Generic;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Сервис для сохранения и загрузки проектов в формате .tdgds (ZIP-архив).
    /// </summary>
    public class ProjectStorage
    {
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
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _workDir = Path.Combine(baseDir, "_work");
        }

        /// <summary>
        /// Создаёт структуру рабочей папки, если она не существует.
        /// </summary>
        public void InitializeWorkDirectory()
        {
            Directory.CreateDirectory(_workDir);
            Directory.CreateDirectory(Path.Combine(_workDir, "assets", "images"));
            Directory.CreateDirectory(Path.Combine(_workDir, "assets", "fonts"));
        }

        /// <summary>
        /// Полностью очищает рабочую папку.
        /// Используется при создании нового проекта или загрузке другого.
        /// </summary>
        public void ClearWorkDirectory()
        {
            if (Directory.Exists(_workDir))
            {
                Directory.Delete(_workDir, recursive: true);
            }
            InitializeWorkDirectory();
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
            return relativePath;
        }

        /// <summary>
        /// Сохраняет ProjectDocument в project.json внутри рабочей папки.
        /// </summary>
        /// <param name="document">Документ проекта для сохранения.</param>
        public void SaveProjectJson(ProjectDocument document)
        {
            var jsonPath = Path.Combine(_workDir, ProjectFileName);
            
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            
            var json = JsonSerializer.Serialize(document, options);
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

            var jsonPath = Path.Combine(_workDir, ProjectFileName);
            
            if (!File.Exists(jsonPath))
            {
                return null;
            }

            ProjectDocument? document;
            try
            {
                var json = File.ReadAllText(jsonPath);
                document = JsonSerializer.Deserialize<ProjectDocument>(json);
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("Файл project.json повреждён и не может быть прочитан.", ex);
            }

            if (document == null)
            {
                throw new InvalidDataException("Файл project.json пуст или повреждён.");
            }

            ValidateMetadata(document);
            return document;
        }

        /// <summary>
        /// Проверяет метаданные документа. Ошибки формата считаются критичными,
        /// расхождения версии — предупреждениями (пользователь должен иметь шанс открыть проект).
        /// </summary>
        private void ValidateMetadata(ProjectDocument document)
        {
            var metadata = document.Metadata;

            if (metadata == null)
            {
                throw new InvalidDataException("В файле отсутствуют метаданные проекта.");
            }

            if (string.IsNullOrWhiteSpace(metadata.Format))
            {
                _loadWarnings.Add("В файле не указан формат проекта.");
            }
            else if (!string.Equals(metadata.Format, AppInfo.FormatId, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Неизвестный формат проекта: \"{metadata.Format}\".");
            }

            if (string.IsNullOrWhiteSpace(metadata.Version))
            {
                _loadWarnings.Add("В файле не указана версия формата.");
                return;
            }

            if (!Version.TryParse(metadata.Version, out var fileVersion) ||
                !Version.TryParse(AppInfo.FormatVersion, out var appVersion))
            {
                _loadWarnings.Add($"Версия формата \"{metadata.Version}\" не распознана.");
                return;
            }

            if (fileVersion.Major > appVersion.Major)
            {
                _loadWarnings.Add(
                    $"Проект создан в более новой версии формата ({metadata.Version}). Возможны ошибки отображения.");
            }
            else if (fileVersion < appVersion)
            {
                _loadWarnings.Add(
                    $"Проект создан в старой версии формата ({metadata.Version}). Открыт без миграции.");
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
        /// </summary>
        public void CalculateChecksum()
        {
            var checksumPath = Path.Combine(_workDir, "checksum.sha256");
            
            using var sha256 = SHA256.Create();
            var lines = new List<string>();
            
            foreach (var file in Directory.GetFiles(_workDir, "*", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file) == "checksum.sha256")
                    continue;
                
                var relativePath = Path.GetRelativePath(_workDir, file);
                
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
        public bool VerifyChecksum()
        {
            var checksumPath = Path.Combine(_workDir, "checksum.sha256");
            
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
                var relativePath = parts[1];
                var filePath = Path.Combine(_workDir, relativePath);
                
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
        /// Распаковывает .tdgds в рабочую папку и проверяет целостность.
        /// Возвращает true, если контрольная сумма совпала; false, если нет (но файл всё равно загружен).
        /// Печать после проверки удаляется из рабочей папки.
        /// </summary>
        public bool LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Файл проекта не найден: {filePath}", filePath);
            }

            ClearWorkDirectory();

            try
            {
                ZipFile.ExtractToDirectory(filePath, _workDir);

                bool isValid = VerifyChecksum();

                return isValid;
            }
            finally
            {
                var checksumPath = Path.Combine(_workDir, ChecksumFileName);
                if (File.Exists(checksumPath))
                {
                    File.Delete(checksumPath);
                }
            }
        }
    }
}