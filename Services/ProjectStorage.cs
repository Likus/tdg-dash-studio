// ============================================================================
// ProjectStorage.cs
// ============================================================================
// Сервис для работы с файловой системой проекта.
// Отвечает за сохранение/загрузку .tdgds (ZIP), автосейв, контрольные суммы.
// 
// Автор: Likus
// 10.2026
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
            
            // Если файл с таким именем уже есть, добавляем GUID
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
            
            // Если файл с таким именем уже есть, добавляем GUID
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
                WriteIndented = true  // Для читаемости (можно убрать в production)
            };
            
            var json = JsonSerializer.Serialize(document, options);
            File.WriteAllText(jsonPath, json);
        }

        /// <summary>
        /// Загружает ProjectDocument из project.json внутри рабочей папки.
        /// </summary>
        /// <returns>Документ проекта или null, если файл не существует.</returns>
        public ProjectDocument? LoadProjectJson()
        {
            var jsonPath = Path.Combine(_workDir, ProjectFileName);
            
            if (!File.Exists(jsonPath))
            {
                return null;
            }
            
            var json = File.ReadAllText(jsonPath);
            return JsonSerializer.Deserialize<ProjectDocument>(json);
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
            
            File.WriteAllLines(checksumPath, lines);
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
            bool backupCreated = false;

            try
            {
                // Создаём контрольную сумму для актуального состояния
                CalculateChecksum();

                // Если файл уже существует, создаём резервную копию
                if (File.Exists(filePath))
                {
                    // Удаляем старый бэкап, если он есть
                    if (File.Exists(backupPath))
                    {
                        File.Delete(backupPath);
                    }
                    
                    // Переименовываем текущий файл в .bak
                    File.Move(filePath, backupPath);
                    backupCreated = true;
                }

                // Создаём новый файл
                ZipFile.CreateFromDirectory(_workDir, filePath);
            }
            catch
            {
                // Если создание нового файла упало, восстанавливаем бэкап
                if (backupCreated && File.Exists(backupPath) && !File.Exists(filePath))
                {
                    File.Move(backupPath, filePath);
                }
                throw;
            }
            finally
            {
                // Убираем контрольную сумму из рабочей папки (в том числе при ошибке)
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

                // Мы НЕ выбрасываем исключение, чтобы дать пользователю шанс открыть повреждённый файл.
                // Возвращаем статус проверки, чтобы ViewModel мог показать предупреждение.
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