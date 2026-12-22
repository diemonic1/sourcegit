using System;
using System.Collections.Generic;
using System.IO;

using Avalonia.Media;
using Avalonia.Platform;

namespace SourceGit.Models
{
    /// <summary>
    ///     A standard emoji, which is drawn with the emoji font of the operating system.
    /// </summary>
    public record Emoji(string Text, string Group, string EnglishName, string RussianName)
    {
        public static readonly FontFamily Font = new FontFamily("Segoe UI Emoji, Apple Color Emoji, Noto Color Emoji");

        public static List<Emoji> All => _all ??= Load();

        public string Name => ViewModels.Preferences.Instance.Locale == "ru_RU" ? RussianName : EnglishName;

        /// <summary>
        ///     All words must be found, each one at the beginning of any word of the names.
        /// </summary>
        public bool IsMatch(string[] words)
        {
            foreach (var word in words)
            {
                if (!HasWord(EnglishName, word) && !HasWord(RussianName, word))
                    return false;
            }

            return true;
        }

        private static bool HasWord(string name, string word)
        {
            var idx = -1;
            while ((idx = name.IndexOf(word, idx + 1, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                if (idx == 0 || !char.IsLetterOrDigit(name[idx - 1]))
                    return true;
            }

            // `е` is usually typed instead of `ё`.
            return name.Contains('ё') && HasWord(name.Replace('ё', 'е'), word);
        }

        private static List<Emoji> Load()
        {
            var all = new List<Emoji>();
            var group = string.Empty;

            using var stream = AssetLoader.Open(new Uri("avares://SourceGit/Resources/Emojis.txt"));
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
            {
                if (line.StartsWith("# ", StringComparison.Ordinal))
                {
                    group = line.Substring(2);
                    continue;
                }

                var parts = line.Split('|');
                if (parts.Length == 3 && group.Length > 0)
                    all.Add(new Emoji(parts[0], group, parts[1], parts[2]));
            }

            return all;
        }

        private static List<Emoji> _all = null;
    }
}
