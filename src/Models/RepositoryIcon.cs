using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

using Avalonia.Media.Imaging;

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
                    icon = new Bitmap(file);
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
                    var icon = Native.FileIcon.Extract(file, SIZE);
                    if (icon != null || ext == ".exe")
                        return icon;
                }

                using var stream = File.OpenRead(file);
                return Bitmap.DecodeToWidth(stream, SIZE);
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
            var candidates = new List<Candidate>();
            Collect(candidates, repo, Path.GetFileName(repo.TrimEnd('/', '\\')), token);
            candidates.Sort((l, r) => l.Score != r.Score ? r.Score.CompareTo(l.Score) : l.File.Length.CompareTo(r.File.Length));

            for (var i = 0; i < candidates.Count && i < MAX_ATTEMPTS; i++)
            {
                if (Extract(candidates[i].File) is { } icon)
                    return icon;
            }

            return null;
        }

        private static void Collect(List<Candidate> outs, string repo, string repoName, CancellationToken token)
        {
            var options = new EnumerationOptions()
            {
                AttributesToSkip = FileAttributes.System | FileAttributes.ReparsePoint,
                IgnoreInaccessible = true,
            };

            // Breadth-first, so files close to the root are found even if the time is over.
            var queue = new Queue<(DirectoryInfo Dir, int Depth)>();
            queue.Enqueue((new DirectoryInfo(repo), 0));

            while (queue.Count > 0 && !token.IsCancellationRequested)
            {
                var (dir, depth) = queue.Dequeue();
                try
                {
                    foreach (var entry in dir.EnumerateFileSystemInfos("*", options))
                    {
                        if (entry is DirectoryInfo sub)
                        {
                            if (depth < MAX_DEPTH && !sub.Name.StartsWith('.') && !_ignoredDirs.Contains(sub.Name))
                                queue.Enqueue((sub, depth + 1));
                        }
                        else if (GetScore(entry.Name, repoName) is var score and > 0)
                        {
                            outs.Add(new Candidate(entry.FullName, score - depth * 5));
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
                case ".png":
                    return isNamedLikeIcon || isNamedLikeRepo ? 100 + bonus : 0;
                default:
                    return 0;
            }
        }

        private static string GetStoredPath(string name)
        {
            return Path.Combine(Native.OS.BasicDirectories.ConfigDir, "repository_icons", Path.GetFileName(name));
        }

        private record Candidate(string File, int Score);

        private const int SIZE = 64;
        private const int MAX_DEPTH = 8;
        private const int MAX_ATTEMPTS = 50;

        private static readonly string[] _iconNames = ["app", "icon", "logo", "favicon", "ic_launcher"];
        private static readonly string[] _serviceExecutables = ["unins", "setup", "install", "crash", "helper", "test", "createdump", "redist"];
        private static readonly HashSet<string> _ignoredDirs = new(StringComparer.OrdinalIgnoreCase)
        {
            // Dependencies, caches and intermediate files (`Library` and `Temp` belong to Unity).
            "node_modules", "packages", "vendor", "third_party", "thirdparty", "depends", "external",
            "obj", "Library", "Temp", "venv", "site-packages", "__pycache__",
        };
        private static readonly Dictionary<string, Bitmap> _cache = [];
    }
}
