// ============================================================================
// ImageBakingService.cs
// ============================================================================
// Запекание изображений: масштабирование, поворот и обрезка по холсту.
// 
// Автор: Likus
// 29.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SkiaSharp;

namespace tdg_dash_studio.Services.Baking
{
    /// <summary>
    /// Результат запекания изображения.
    /// </summary>
    public sealed class BakedImage
    {
        /// <summary>
        /// PNG в виде байтов.
        /// </summary>
        public byte[] Data { get; }

        /// <summary>
        /// Ширина готового PNG.
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Высота готового PNG.
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// Координата X левого верхнего угла PNG на холсте.
        /// </summary>
        public int X { get; }

        /// <summary>
        /// Координата Y левого верхнего угла PNG на холсте.
        /// </summary>
        public int Y { get; }

        /// <summary>
        /// Признак того, что изображение обрезано границами холста.
        /// </summary>
        public bool IsCropped { get; }

        /// <summary>
        /// Ключ кэша, по которому получен результат.
        /// </summary>
        public string CacheKey { get; }

        public BakedImage(
            byte[] data,
            int width,
            int height,
            int x,
            int y,
            bool isCropped,
            string cacheKey)
        {
            Data = data;
            Width = width;
            Height = height;
            X = x;
            Y = y;
            IsCropped = isCropped;
            CacheKey = cacheKey;
        }
    }

    /// <summary>
    /// Результат запекания изображения вокруг точки вращения (ARROW).
    /// </summary>
    public sealed class BakedPivotImage
    {
        /// <summary>
        /// PNG в виде байтов.
        /// </summary>
        public byte[] Data { get; }

        /// <summary>
        /// Ширина готового PNG.
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Высота готового PNG.
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// Точка вращения внутри готового PNG по X.
        /// </summary>
        public int PivotX { get; }

        /// <summary>
        /// Точка вращения внутри готового PNG по Y.
        /// </summary>
        public int PivotY { get; }

        /// <summary>
        /// Ключ кэша, по которому получен результат.
        /// </summary>
        public string CacheKey { get; }

        public BakedPivotImage(
            byte[] data,
            int width,
            int height,
            int pivotX,
            int pivotY,
            string cacheKey)
        {
            Data = data;
            Width = width;
            Height = height;
            PivotX = pivotX;
            PivotY = pivotY;
            CacheKey = cacheKey;
        }
    }

    /// <summary>
    /// Запекает изображения в PNG с учётом масштаба, поворота и границ холста.
    /// </summary>
    public sealed class ImageBakingService
    {
        /// <summary>
        /// Ширина холста панели.
        /// </summary>
        public const int CanvasWidth = 1024;

        /// <summary>
        /// Высота холста панели.
        /// </summary>
        public const int CanvasHeight = 600;

        private readonly Dictionary<string, BakedImage> _cache = new();
        private readonly Dictionary<string, BakedPivotImage> _pivotCache = new();
        private readonly object _cacheLock = new();

        /// <summary>
        /// Качественная фильтрация при повороте и масштабировании.
        /// Без неё Skia использует ближайший пиксель, и края текста
        /// после поворота выглядят рваными.
        /// </summary>
        private static readonly SKSamplingOptions HighQualitySampling =
            new(SKCubicResampler.Mitchell);

        /// <summary>
        /// Запекает изображение под размеры и угол элемента.
        /// </summary>
        /// <param name="sourcePath">Путь к исходному изображению.</param>
        /// <param name="x">Координата X левого верхнего угла элемента на холсте.</param>
        /// <param name="y">Координата Y левого верхнего угла элемента на холсте.</param>
        /// <param name="width">Ширина элемента в редакторе.</param>
        /// <param name="height">Высота элемента в редакторе.</param>
        /// <param name="rotation">Угол поворота в градусах.</param>
        /// <param name="cacheId">Стабильный ID ассета для кэша.</param>
        /// <param name="cropToCanvas">
        /// Обрезать изображение границами холста. Работает только для статичных
        /// изображений: динамические элементы панель масштабирует и поворачивает
        /// сама, поэтому их PNG обрезать нельзя.
        /// </param>
        public BakedImage Bake(
            string sourcePath,
            double x,
            double y,
            double width,
            double height,
            double rotation = 0,
            string? cacheId = null,
            bool cropToCanvas = true)
        {
            if (string.IsNullOrWhiteSpace(sourcePath))
                throw new ArgumentException("Не указан путь к изображению.", nameof(sourcePath));

            using var source = SKBitmap.Decode(sourcePath)
                ?? throw new InvalidOperationException($"Не удалось прочитать изображение: {sourcePath}");

            return BakeBitmap(
                source,
                x,
                y,
                width,
                height,
                rotation,
                cacheId ?? sourcePath,
                cropToCanvas);
        }

        /// <summary>
        /// Запекает изображение ARROW вокруг точки вращения.
        /// В отличие от статичных картинок не обрезается по холсту:
        /// панель сама вращает PNG вокруг точки.
        /// </summary>
        /// <param name="sourcePath">Путь к исходному изображению.</param>
        /// <param name="width">Ширина картинки в редакторе.</param>
        /// <param name="height">Высота картинки в редакторе.</param>
        /// <param name="pivotX">Точка вращения внутри картинки по X.</param>
        /// <param name="pivotY">Точка вращения внутри картинки по Y.</param>
        /// <param name="rotation">Базовый поворот в градусах.</param>
        /// <param name="cacheId">Стабильный ключ содержимого.</param>
        public BakedPivotImage BakeAroundPivot(
            string sourcePath,
            double width,
            double height,
            double pivotX,
            double pivotY,
            double rotation = 0,
            string? cacheId = null)
        {
            if (string.IsNullOrWhiteSpace(sourcePath))
                throw new ArgumentException("Не указан путь к изображению.", nameof(sourcePath));

            using var source = SKBitmap.Decode(sourcePath)
                ?? throw new InvalidOperationException($"Не удалось прочитать изображение: {sourcePath}");

            if (source.Width <= 0 || source.Height <= 0)
                throw new InvalidOperationException("Исходное изображение пустое.");

            int targetWidth = Math.Max(1, (int)Math.Round(width));
            int targetHeight = Math.Max(1, (int)Math.Round(height));
            double normalizedRotation = NormalizeRotation(rotation);

            var (minX, minY, outputWidth, outputHeight) = GetPivotBoundingBox(
                targetWidth,
                targetHeight,
                pivotX,
                pivotY,
                normalizedRotation);

            int pivotOutX = (int)Math.Round(pivotX - minX, MidpointRounding.AwayFromZero);
            int pivotOutY = (int)Math.Round(pivotY - minY, MidpointRounding.AwayFromZero);

            string key = BuildPivotCacheKey(
                cacheId ?? sourcePath,
                targetWidth,
                targetHeight,
                pivotX,
                pivotY,
                normalizedRotation,
                outputWidth,
                outputHeight);

            lock (_cacheLock)
            {
                if (_pivotCache.TryGetValue(key, out var cached))
                    return cached;
            }

            using var surface = SKSurface.Create(new SKImageInfo(
                outputWidth,
                outputHeight,
                SKColorType.Rgba8888,
                SKAlphaType.Premul))
                ?? throw new InvalidOperationException("Не удалось создать поверхность для стрелки.");

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Transparent);
            canvas.Translate((float)-minX, (float)-minY);
            canvas.Translate((float)pivotX, (float)pivotY);
            canvas.RotateDegrees((float)normalizedRotation);
            canvas.Translate((float)-pivotX, (float)-pivotY);
            canvas.Scale(
                targetWidth / (float)source.Width,
                targetHeight / (float)source.Height);

            using (var sourceImage = SKImage.FromBitmap(source))
            {
                canvas.DrawImage(
                    sourceImage,
                    0,
                    0,
                    HighQualitySampling,
                    null);
            }

            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            if (data is null)
                throw new InvalidOperationException("Не удалось закодировать PNG стрелки.");

            var result = new BakedPivotImage(
                data.ToArray(),
                outputWidth,
                outputHeight,
                pivotOutX,
                pivotOutY,
                key);

            lock (_cacheLock)
            {
                _pivotCache[key] = result;
            }

            return result;
        }

        /// <summary>
        /// Считает границы картинки после поворота вокруг точки вращения.
        /// </summary>
        private static (double MinX, double MinY, int Width, int Height) GetPivotBoundingBox(
            int width,
            int height,
            double pivotX,
            double pivotY,
            double rotation)
        {
            if (Math.Abs(rotation) < 0.0001)
                return (0, 0, width, height);

            double radians = rotation * Math.PI / 180.0;
            double cos = Math.Cos(radians);
            double sin = Math.Sin(radians);

            double[] corners =
            {
                0, 0,
                width, 0,
                width, height,
                0, height
            };

            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double maxX = double.MinValue;
            double maxY = double.MinValue;

            for (int i = 0; i < 4; i++)
            {
                double x = corners[i * 2];
                double y = corners[i * 2 + 1];

                double rotatedX = pivotX + (x - pivotX) * cos - (y - pivotY) * sin;
                double rotatedY = pivotY + (x - pivotX) * sin + (y - pivotY) * cos;

                minX = Math.Min(minX, rotatedX);
                minY = Math.Min(minY, rotatedY);
                maxX = Math.Max(maxX, rotatedX);
                maxY = Math.Max(maxY, rotatedY);
            }

            int outputWidth = Math.Max(1, (int)Math.Ceiling(maxX - minX - 1e-6));
            int outputHeight = Math.Max(1, (int)Math.Ceiling(maxY - minY - 1e-6));

            return (minX, minY, outputWidth, outputHeight);
        }

        private static string BuildPivotCacheKey(
            string source,
            int width,
            int height,
            double pivotX,
            double pivotY,
            double rotation,
            int outputWidth,
            int outputHeight)
        {
            string raw =
                $"pivot|{source}|{width}x{height}|{pivotX:0.###},{pivotY:0.###}|" +
                $"{rotation:0.###}|{outputWidth}x{outputHeight}";
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// Запекает уже подготовленный растр под размеры и угол элемента.
        /// Используется для прямоугольников и текста, которые рисуются в памяти.
        /// </summary>
        /// <param name="source">Исходный растр.</param>
        /// <param name="x">Координата X левого верхнего угла элемента на холсте.</param>
        /// <param name="y">Координата Y левого верхнего угла элемента на холсте.</param>
        /// <param name="width">Ширина элемента в редакторе.</param>
        /// <param name="height">Высота элемента в редакторе.</param>
        /// <param name="rotation">Угол поворота в градусах.</param>
        /// <param name="cacheId">Стабильный ключ содержимого. Если null — кэш не используется.</param>
        /// <param name="cropToCanvas">Обрезать изображение границами холста.</param>
        public BakedImage BakeBitmap(
            SKBitmap source,
            double x,
            double y,
            double width,
            double height,
            double rotation = 0,
            string? cacheId = null,
            bool cropToCanvas = true,
            int supersample = 1)
        {
            if (source is null)
                throw new ArgumentNullException(nameof(source));

            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Размеры должны быть больше нуля.");

            int targetWidth = Math.Max(1, (int)Math.Round(width));
            int targetHeight = Math.Max(1, (int)Math.Round(height));
            double normalizedRotation = NormalizeRotation(rotation);
            supersample = Math.Clamp(supersample, 1, 4);

            var (boundsWidth, boundsHeight) = GetBoundingBox(
                targetWidth,
                targetHeight,
                normalizedRotation);

            var (positionX, positionY) = GetBakedPosition(
                x,
                y,
                width,
                height,
                boundsWidth,
                boundsHeight);

            int bakedX = (int)Math.Round(positionX);
            int bakedY = (int)Math.Round(positionY);
            int cropOffsetX = 0;
            int cropOffsetY = 0;
            int outputWidth = boundsWidth;
            int outputHeight = boundsHeight;

            if (cropToCanvas)
            {
                int left = Math.Max(bakedX, 0);
                int top = Math.Max(bakedY, 0);
                int right = Math.Min(bakedX + boundsWidth, CanvasWidth);
                int bottom = Math.Min(bakedY + boundsHeight, CanvasHeight);

                if (right <= left || bottom <= top)
                {
                    throw new InvalidOperationException(
                        "Элемент полностью находится за пределами холста.");
                }

                cropOffsetX = left - bakedX;
                cropOffsetY = top - bakedY;
                outputWidth = right - left;
                outputHeight = bottom - top;
                bakedX = left;
                bakedY = top;
            }
            else if (boundsWidth > CanvasWidth || boundsHeight > CanvasHeight)
            {
                throw new InvalidOperationException(
                    $"Запечённый PNG {boundsWidth}×{boundsHeight} превышает лимит " +
                    $"{CanvasWidth}×{CanvasHeight}.");
            }

            bool isCropped = outputWidth != boundsWidth || outputHeight != boundsHeight;
            string? key = string.IsNullOrWhiteSpace(cacheId)
                ? null
                : BuildCacheKey(
                    cacheId!,
                    targetWidth,
                    targetHeight,
                    normalizedRotation,
                    bakedX,
                    bakedY,
                    outputWidth,
                    outputHeight,
                    supersample);

            if (key is not null)
            {
                lock (_cacheLock)
                {
                    if (_cache.TryGetValue(key, out var cached))
                        return cached;
                }
            }

            int renderWidth = outputWidth * supersample;
            int renderHeight = outputHeight * supersample;

            using var surface = SKSurface.Create(new SKImageInfo(
                renderWidth,
                renderHeight,
                SKColorType.Rgba8888,
                SKAlphaType.Premul));

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Transparent);
            canvas.Scale(supersample);

            canvas.Translate(-cropOffsetX, -cropOffsetY);
            canvas.Translate(boundsWidth / 2f, boundsHeight / 2f);
            canvas.RotateDegrees((float)normalizedRotation);
            canvas.Scale(targetWidth / (float)source.Width, targetHeight / (float)source.Height);
            canvas.Translate(-source.Width / 2f, -source.Height / 2f);

            using (var sourceImage = SKImage.FromBitmap(source))
            {
                canvas.DrawImage(
                    sourceImage,
                    0,
                    0,
                    HighQualitySampling,
                    null);
            }

            using var image = surface.Snapshot();
            byte[] pngData;

            if (supersample == 1)
            {
                using var data = image.Encode(SKEncodedImageFormat.Png, 100)
                    ?? throw new InvalidOperationException("Не удалось закодировать PNG.");
                pngData = data.ToArray();
            }
            else
            {
                using var fullBitmap = SKBitmap.FromImage(image)
                    ?? throw new InvalidOperationException("Не удалось создать растр для сглаживания.");
                using var resized = fullBitmap.Resize(
                        new SKImageInfo(
                            outputWidth,
                            outputHeight,
                            SKColorType.Rgba8888,
                            SKAlphaType.Premul),
                        HighQualitySampling)
                    ?? throw new InvalidOperationException("Не удалось уменьшить сглаженный растр.");

                using var resizedImage = SKImage.FromBitmap(resized);
                using var data = resizedImage.Encode(SKEncodedImageFormat.Png, 100)
                    ?? throw new InvalidOperationException("Не удалось закодировать PNG.");
                pngData = data.ToArray();
            }

            var result = new BakedImage(
                pngData,
                outputWidth,
                outputHeight,
                bakedX,
                bakedY,
                isCropped,
                key ?? "");

            if (key is not null)
            {
                lock (_cacheLock)
                {
                    _cache[key] = result;
                }
            }

            return result;
        }

        /// <summary>
        /// Очищает кэш запекания.
        /// </summary>
        public void ClearCache()
        {
            lock (_cacheLock)
            {
                _cache.Clear();
                _pivotCache.Clear();
            }
        }

        /// <summary>
        /// Считает bounding box повёрнутого прямоугольника.
        /// </summary>
        public static (int Width, int Height) GetBoundingBox(
            int width,
            int height,
            double rotation)
        {
            double radians = NormalizeRotation(rotation) * Math.PI / 180.0;
            double cos = Math.Abs(Math.Cos(radians));
            double sin = Math.Abs(Math.Sin(radians));

            if (cos < 1e-9) cos = 0;
            else if (cos > 1 - 1e-9) cos = 1;

            if (sin < 1e-9) sin = 0;
            else if (sin > 1 - 1e-9) sin = 1;

            int outputWidth = Math.Max(1, (int)Math.Ceiling(width * cos + height * sin));
            int outputHeight = Math.Max(1, (int)Math.Ceiling(width * sin + height * cos));

            return (outputWidth, outputHeight);
        }

        /// <summary>
        /// Компенсирует X/Y при замене элемента запечённым PNG:
        /// центр элемента должен остаться на месте.
        /// </summary>
        public static (double X, double Y) GetBakedPosition(
            double x,
            double y,
            double width,
            double height,
            int bakedWidth,
            int bakedHeight)
        {
            double centerX = x + width / 2.0;
            double centerY = y + height / 2.0;

            return (
                centerX - bakedWidth / 2.0,
                centerY - bakedHeight / 2.0);
        }

        private static string BuildCacheKey(
            string source,
            int width,
            int height,
            double rotation,
            int x,
            int y,
            int outputWidth,
            int outputHeight,
            int supersample)
        {
            string raw =
                $"{source}|{width}x{height}|{rotation:0.###}|{x},{y}|" +
                $"{outputWidth}x{outputHeight}|ss{supersample}";
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private static double NormalizeRotation(double rotation)
        {
            double result = rotation % 360.0;
            if (result < 0) result += 360.0;
            return Math.Round(result, 3);
        }
    }
}
