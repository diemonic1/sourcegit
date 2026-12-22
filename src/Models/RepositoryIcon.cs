using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SourceGit.Models
{
    /// <summary>
    ///     Custom icons of repositories. An icon is copied from a file and stored as PNG next to preferences,
    ///     so it stays even if the original file is removed.
    /// </summary>
    public static class RepositoryIcon
    {
        public static readonly string[] SupportedPatterns =
            Native.FileIcon.IsSupported ?
                ["*.ico", "*.exe", "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp"] :
                ["*.ico", "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp"];

        /// <summary>
        ///     Gets a stored icon. Must be called from the UI thread. Returns null if it does not exist.
        /// </summary>
        public static Bitmap Load(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            if (_cache.TryGetValue(name, out var cached))
                return cached;

            Bitmap icon = null;
            try
            {
                var file = GetStoredPath(name);
                if (File.Exists(file))
                    icon = Normalize(new Bitmap(file));
            }
            catch
            {
                // Ignore broken files.
            }

            _cache[name] = icon;
            return icon;
        }

        /// <summary>
        ///     Stores the icon and returns its name for `Load`.
        /// </summary>
        public static string Save(Bitmap icon)
        {
            var name = $"{Guid.NewGuid():N}.png";
            var file = GetStoredPath(name);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            icon.Save(file);
            _cache[name] = icon;
            return name;
        }

        public static void Delete(string name)
        {
            if (string.IsNullOrEmpty(name))
                return;

            try
            {
                File.Delete(GetStoredPath(name));
            }
            catch
            {
                // Ignore. An unused file does no harm.
            }
        }

        /// <summary>
        ///     Reads an icon from an image, or from resources of an executable file. Returns null on failure.
        /// </summary>
        public static Bitmap Extract(string file)
        {
            try
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (Native.FileIcon.IsSupported && ext is (".exe" or ".ico"))
                {
                    var icon = Native.FileIcon.Extract(file, SOURCE_SIZE);
                    if (icon != null)
                        return Normalize(icon);
                    if (ext == ".exe")
                        return null;
                }

                using var stream = File.OpenRead(file);
                return Normalize(Bitmap.DecodeToWidth(stream, SOURCE_SIZE));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        ///     Looks for the most suitable icon inside the repository: `.ico` files first, then `.exe` files,
        ///     then images that are named like icons. Takes a while, so call it in background.
        /// </summary>
        public static Bitmap Find(string repo, CancellationToken token)
        {
            var candidates = GetCandidates(repo, token);
            for (var i = 0; i < candidates.Count && i < MAX_ATTEMPTS; i++)
            {
                if (!candidates[i].IsAutomatic)
                    continue;

                if (Extract(candidates[i].File) is { } icon)
                    return icon;
            }

            return null;
        }

        /// <summary>
        ///     Gets all images and executable files of the repository, the most suitable ones go first.
        /// </summary>
        public static List<string> FindAll(string repo, CancellationToken token)
        {
            return GetCandidates(repo, token).ConvertAll(x => x.File);
        }

        private static List<Candidate> GetCandidates(string repo, CancellationToken token)
        {
            var candidates = new List<Candidate>();
            Collect(candidates, repo, Path.GetFileName(repo.TrimEnd('/', '\\')), token);
            candidates.Sort((l, r) =>
            {
                if (l.Score != r.Score)
                    return r.Score.CompareTo(l.Score);
                if (l.File.Length != r.File.Length)
                    return l.File.Length.CompareTo(r.File.Length);
                return string.CompareOrdinal(l.File, r.File);
            });
            return candidates;
        }

        /// <summary>
        ///     Cuts transparent margins and scales the rest, so all icons look equally large.
        /// </summary>
        private static Bitmap Normalize(Bitmap icon)
        {
            var width = icon.PixelSize.Width;
            var height = icon.PixelSize.Height;
            if (icon.Format != PixelFormat.Bgra8888 && icon.Format != PixelFormat.Rgba8888)
                return icon;

            var stride = width * 4;
            var pixels = new byte[stride * height];
            var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try
            {
                icon.CopyPixels(new PixelRect(icon.PixelSize), handle.AddrOfPinnedObject(), pixels.Length, stride);

                int left = width, top = height, right = -1, bottom = -1;
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        if (pixels[y * stride + x * 4 + 3] <= MIN_VISIBLE_ALPHA)
                            continue;

                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                        top = Math.Min(top, y);
                        bottom = Math.Max(bottom, y);
                    }
                }

                // Fully transparent.
                if (right < 0)
                    return icon;

                var size = new PixelSize(right - left + 1, bottom - top + 1);
                var scale = (double)SIZE / Math.Max(size.Width, size.Height);
                if (size == icon.PixelSize && scale == 1.0)
                    return icon;

                using var cropped = new Bitmap(
                    icon.Format.Value,
                    icon.AlphaFormat ?? AlphaFormat.Premul,
                    handle.AddrOfPinnedObject() + top * stride + left * 4,
                    size,
                    new Vector(96, 96),
                    stride);

                var scaled = new PixelSize(
                    Math.Max(1, (int)Math.Round(size.Width * scale)),
                    Math.Max(1, (int)Math.Round(size.Height * scale)));
                return cropped.CreateScaledBitmap(scaled, BitmapInterpolationMode.MediumQuality);
            }
            finally
            {
                handle.Free();
            }
        }

        private static void Collect(List<Candidate> outs, string repo, string repoName, CancellationToken token)
        {
            var options = new EnumerationOptions()
            {
                AttributesToSkip = FileAttributes.System | FileAttributes.ReparsePoint,
                IgnoreInaccessible = true,
            };

            // Breadth-first, so files close to the root are found even if the time is over.
            var queue = new Queue<(DirectoryInfo Dir, int Depth, bool IsGenerated)>();
            queue.Enqueue((new DirectoryInfo(repo), 0, false));

            while (queue.Count > 0 && !token.IsCancellationRequested)
            {
                var (dir, depth, isGenerated) = queue.Dequeue();
                try
                {
                    foreach (var entry in dir.EnumerateFileSystemInfos("*", options))
                    {
                        if (entry is DirectoryInfo sub)
                        {
                            if (depth < MAX_DEPTH && !sub.Name.StartsWith('.') && !_ignoredDirs.Contains(sub.Name))
                                queue.Enqueue((sub, depth + 1, isGenerated || _generatedDirs.Contains(sub.Name)));
                        }
                        else if (GetScore(entry.Name, repoName) is var score and > 0)
                        {
                            var isAutomatic = score >= MIN_AUTOMATIC_SCORE;
                            var penalty = isGenerated && !isAutomatic ? 100 : 0;
                            outs.Add(new Candidate(entry.FullName, score - depth * 5 - penalty, isAutomatic));
                        }
                    }
                }
                catch
                {
                    // The directory may be removed while searching.
                }
            }
        }

        private static int GetScore(string file, string repoName)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var isNamedLikeIcon = false;
            foreach (var word in _iconNames)
                isNamedLikeIcon |= name.StartsWith(word, StringComparison.OrdinalIgnoreCase);

            var isNamedLikeRepo = name.Equals(repoName, StringComparison.OrdinalIgnoreCase);
            var bonus = isNamedLikeRepo ? 60 : 0;

            switch (Path.GetExtension(file).ToLowerInvariant())
            {
                case ".ico":
                    return 500 + bonus + (isNamedLikeIcon ? 40 : 0);
                case ".exe" when Native.FileIcon.IsSupported:
                    foreach (var word in _serviceExecutables)
                    {
                        if (name.Contains(word, StringComparison.OrdinalIgnoreCase))
                            return 200;
                    }
                    return 350 + bonus;
                case ".png" when isNamedLikeIcon || isNamedLikeRepo:
                    return MIN_AUTOMATIC_SCORE + bonus;
                case ".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp":
                    // Such images are only offered for manual selection.
                    return name.Contains("icon", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("logo", StringComparison.OrdinalIgnoreCase) ? 60 : 20;
                default:
                    return 0;
            }
        }

        private static string GetStoredPath(string name)
        {
            return Path.Combine(Native.OS.BasicDirectories.ConfigDir, "repository_icons", Path.GetFileName(name));
        }

        private record Candidate(string File, int Score, bool IsAutomatic);

        private const int SIZE = 64;
        private const int SOURCE_SIZE = 192;
        private const int MIN_VISIBLE_ALPHA = 24;
        private const int MAX_DEPTH = 8;
        private const int MAX_ATTEMPTS = 50;
        private const int MIN_AUTOMATIC_SCORE = 100;

        private static readonly string[] _iconNames = ["app", "icon", "logo", "favicon", "ic_launcher"];
        private static readonly string[] _serviceExecutables = ["unins", "setup", "install", "crash", "helper", "test", "createdump", "redist"];
        private static readonly HashSet<string> _ignoredDirs = new(StringComparer.OrdinalIgnoreCase)
        {
            // Dependencies, caches and intermediate files (`Library` and `Temp` belong to Unity).
            "node_modules", "packages", "vendor", "third_party", "thirdparty", "depends", "external",
            "obj", "Library", "Temp", "venv", "site-packages", "__pycache__",
        };
        private static readonly HashSet<string> _generatedDirs = new(StringComparer.OrdinalIgnoreCase)
        {
            "LunaTemp", "Builds", "build", "bin", "dist", "out", "Screenshots",
        };
        private static readonly Dictionary<string, Bitmap> _cache = [];
    }
}
