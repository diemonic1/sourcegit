using System;
using System.IO;
using System.IO.Enumeration;
using System.Text.Json.Serialization;
using System.Threading;

namespace SourceGit.Models
{
    /// <summary>
    ///     Disk space used by the folder of a repository.
    /// </summary>
    public class RepositorySize
    {
        // Everything except the `.git` folder.
        public long WorkingCopy { get; set; } = 0;
        public int WorkingCopyFiles { get; set; } = 0;

        // The `.git` folder without LFS objects.
        public long History { get; set; } = 0;
        public long LFS { get; set; } = 0;

        [JsonIgnore]
        public long Total => WorkingCopy + History + LFS;

        /// <summary>
        ///     Reads sizes of all files. Takes a while, so call it in background.
        /// </summary>
        public static RepositorySize Measure(string repo, CancellationToken token)
        {
            var root = Path.GetFullPath(repo);
            var size = new RepositorySize();

            // `.git` is a file in worktrees and submodules, their history is stored in another folder.
            var gitDir = Path.Combine(root, ".git");
            var isBare = !Path.Exists(gitDir) && File.Exists(Path.Combine(root, "HEAD")) && Directory.Exists(Path.Combine(root, "objects"));
            if (isBare)
                gitDir = root;
            else
                (size.WorkingCopy, size.WorkingCopyFiles) = Sum(root, ".git", token);

            if (Directory.Exists(gitDir))
            {
                (size.History, _) = Sum(gitDir, "lfs", token);

                var lfs = Path.Combine(gitDir, "lfs");
                if (Directory.Exists(lfs))
                    (size.LFS, _) = Sum(lfs, null, token);
            }

            return size;
        }

        /// <param name="root">The folder to read.</param>
        /// <param name="excluded">Name of the folder directly inside of the root that should be skipped.</param>
        /// <param name="token">Stops reading.</param>
        private static (long, int) Sum(string root, string excluded, CancellationToken token)
        {
            var options = new EnumerationOptions()
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = 0,
            };

            var files = new FileSystemEnumerable<long>(root, (ref FileSystemEntry entry) => entry.Length, options)
            {
                ShouldIncludePredicate = (ref FileSystemEntry entry) => !entry.IsDirectory,

                // Links lead to files that are stored in other places, or even back to the parent folder.
                ShouldRecursePredicate = (ref FileSystemEntry entry) =>
                    (entry.Attributes & FileAttributes.ReparsePoint) == 0 &&
                    (excluded == null ||
                        !entry.FileName.Equals(excluded, StringComparison.OrdinalIgnoreCase) ||
                        !entry.Directory.Equals(entry.RootDirectory, StringComparison.Ordinal)),
            };

            var bytes = 0L;
            var count = 0;
            foreach (var length in files)
            {
                token.ThrowIfCancellationRequested();
                bytes += length;
                count++;
            }

            return (bytes, count);
        }
    }
}
