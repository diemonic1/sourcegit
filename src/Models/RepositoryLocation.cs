using System;
using System.IO;

namespace SourceGit.Models
{
    /// <summary>
    ///     Checks repositories on the disk without starting git, so it can be done often.
    /// </summary>
    public static class RepositoryLocation
    {
        public static bool Exists(string path)
        {
            var git = Path.Combine(path, ".git");

            // `.git` is a file in worktrees and submodules. There is no `.git` in bare repositories.
            return File.Exists(Path.Combine(git, "HEAD")) ||
                File.Exists(git) ||
                (File.Exists(Path.Combine(path, "HEAD")) && Directory.Exists(Path.Combine(path, "objects")));
        }

        public static string FindConfig(string path)
        {
            try
            {
                var git = Path.Combine(path, ".git");
                var dir = path;
                if (Directory.Exists(git))
                {
                    dir = git;
                }
                else if (File.Exists(git))
                {
                    var redirect = File.ReadAllText(git).Trim();
                    if (!redirect.StartsWith("gitdir: ", StringComparison.Ordinal))
                        return null;

                    dir = Path.GetFullPath(Path.Combine(path, redirect.Substring(8)));

                    // Worktrees use config of the main repository.
                    var common = Path.Combine(dir, "commondir");
                    if (File.Exists(common))
                        dir = Path.GetFullPath(Path.Combine(dir, File.ReadAllText(common).Trim()));
                }

                var config = Path.Combine(dir, "config");
                return File.Exists(config) ? config : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        ///     Reads url of `origin`, or of the first remote if there is no `origin`. Passwords are removed from the url.
        /// </summary>
        public static string ReadRemoteURL(string config)
        {
            var first = string.Empty;
            var remote = string.Empty;
            foreach (var raw in File.ReadLines(config))
            {
                var line = raw.Trim();
                if (line.StartsWith('['))
                {
                    remote = line.StartsWith("[remote \"", StringComparison.Ordinal) && line.EndsWith("\"]", StringComparison.Ordinal)
                        ? line.Substring(9, Math.Max(0, line.Length - 11))
                        : string.Empty;
                    continue;
                }

                var idx = line.IndexOf('=');
                if (remote.Length == 0 || idx < 0 || !line.AsSpan(0, idx).Trim().Equals("url", StringComparison.OrdinalIgnoreCase))
                    continue;

                var url = RemovePassword(line.Substring(idx + 1).Trim().Trim('"'));
                if (remote.Equals("origin", StringComparison.Ordinal))
                    return url;
                if (first.Length == 0)
                    first = url;
            }

            return first;
        }

        private static string RemovePassword(string url)
        {
            var scheme = url.IndexOf("://", StringComparison.Ordinal);
            if (scheme < 0)
                return url;

            var start = scheme + 3;
            var slash = url.IndexOf('/', start);
            var end = slash < 0 ? url.Length : slash;
            var at = url.LastIndexOf('@', end - 1, end - start);
            if (at < 0)
                return url;

            var colon = url.IndexOf(':', start, at - start);
            return colon < 0 ? url : url.Remove(colon, at - colon);
        }
    }
}
