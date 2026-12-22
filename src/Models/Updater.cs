using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.Models
{
    /// <summary>
    ///     Updates the app from GitHub releases of this fork. A running exe can not be overwritten on Windows, but it
    ///     can be renamed. So old files are renamed, new ones are put in place, and the app is restarted.
    /// </summary>
    public static class Updater
    {
        public const string RepositoryUrl = "https://github.com/diemonic1/sourcegit";
        public const string ReleasesUrl = RepositoryUrl + "/releases";
        public const string IssuesUrl = RepositoryUrl + "/issues";

        public static bool CanInstall => OperatingSystem.IsWindows();

        /// <summary>
        ///     Returns null if there are no releases yet.
        /// </summary>
        public static async Task<Version> QueryLatestAsync()
        {
            using var client = CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            using var rsp = await client.GetAsync(GetApiUrl()).ConfigureAwait(false);
            if (rsp.StatusCode == HttpStatusCode.NotFound)
                return null;

            rsp.EnsureSuccessStatusCode();
            var data = await rsp.Content.ReadAsStringAsync().ConfigureAwait(false);
            return JsonSerializer.Deserialize(data, JsonCodeGen.Default.Version);
        }

        /// <summary>
        ///     Returns null if this version is not released or GitHub is not available.
        /// </summary>
        public static async Task<DateTime?> QueryReleaseDateAsync(System.Version ver)
        {
            try
            {
                using var client = CreateClient();
                client.Timeout = TimeSpan.FromSeconds(10);

                var releases = GetApiUrl();
                releases = releases.Substring(0, releases.LastIndexOf('/'));
                foreach (var tag in new[] { $"v{ver}", ver.ToString() })
                {
                    using var rsp = await client.GetAsync($"{releases}/tags/{tag}").ConfigureAwait(false);
                    if (rsp.StatusCode == HttpStatusCode.NotFound)
                        continue;

                    rsp.EnsureSuccessStatusCode();
                    var data = await rsp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    return JsonSerializer.Deserialize(data, JsonCodeGen.Default.Version)?.PublishedAt;
                }
            }
            catch
            {
                // Ignore. The build date is shown instead.
            }

            return null;
        }

        public static async Task<string> DownloadAsync(VersionAsset asset, string appDir, Action<double> onProgress, CancellationToken token)
        {
            // Created near the exe: it shows at once if files there can be changed.
            var workDir = Path.Combine(appDir, WORK_DIR);
            DeleteDirectory(workDir);
            Directory.CreateDirectory(workDir);

            var file = Path.Combine(workDir, "package.zip");
            using var client = CreateClient();
            client.Timeout = Timeout.InfiniteTimeSpan;

            using var rsp = await client
                .GetAsync(asset.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, token)
                .WaitAsync(s_stallTimeout, token)
                .ConfigureAwait(false);
            rsp.EnsureSuccessStatusCode();

            var total = rsp.Content.Headers.ContentLength ?? asset.Size;
            await using (var input = await rsp.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
            await using (var output = File.Create(file))
            {
                var buffer = new byte[81920];
                long done = 0;
                while (true)
                {
                    var read = await input.ReadAsync(buffer, token).AsTask().WaitAsync(s_stallTimeout, token).ConfigureAwait(false);
                    if (read == 0)
                        break;

                    await output.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                    done += read;
                    if (total > 0)
                        onProgress?.Invoke(Math.Min(100.0, done * 100.0 / total));
                }
            }

            const string prefix = "sha256:";
            if (asset.Digest != null && asset.Digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                await using var stream = File.OpenRead(file);
                var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token).ConfigureAwait(false));
                if (!hash.Equals(asset.Digest.Substring(prefix.Length), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(App.Text("SelfUpdate.BadPackage"));
            }

            return file;
        }

        /// <summary>
        ///     Replaces files of the app with files from the package. Everything is put back if something goes wrong.
        /// </summary>
        public static void Install(string package, string execFile, System.Version currentVersion, Action onReplaced = null)
        {
            var appDir = Path.GetDirectoryName(execFile)!;
            var unpacked = Path.Combine(appDir, WORK_DIR, "files");
            DeleteDirectory(unpacked);
            ZipFile.ExtractToDirectory(package, unpacked);

            var newExec = FindExecutable(unpacked);
            if (newExec == null ||
                !System.Version.TryParse(FileVersionInfo.GetVersionInfo(newExec).FileVersion, out var newVersion) ||
                Version.Normalize(newVersion).CompareTo(Version.Normalize(currentVersion)) <= 0)
                throw new InvalidDataException(App.Text("SelfUpdate.BadPackage"));

            // The exe goes last. Its name may have been changed by the user.
            var root = Path.GetDirectoryName(newExec)!;
            var files = new List<(string From, string To)>();
            foreach (var from in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, from);
                var isUserData = relative.StartsWith("data" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
                if (!isUserData && !from.Equals(newExec, StringComparison.Ordinal))
                    files.Add((from, Path.Combine(appDir, relative)));
            }
            files.Add((newExec, execFile));

            var suffix = $".{DateTime.Now.Ticks}{OLD_SUFFIX}";
            var renamed = new List<string>();
            var added = new List<string>();
            try
            {
                foreach (var (from, to) in files)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                    if (File.Exists(to))
                    {
                        File.Move(to, to + suffix);
                        renamed.Add(to);
                    }

                    File.Move(from, to);
                    added.Add(to);
                }

                onReplaced?.Invoke();
            }
            catch
            {
                foreach (var to in added)
                    TryRun(() => File.Delete(to));
                foreach (var to in renamed)
                    TryRun(() => File.Move(to + suffix, to, true));
                throw;
            }
        }

        /// <summary>
        ///     Starts the new version. It waits until this process exits, otherwise it would just activate this one.
        /// </summary>
        public static void StartNewVersion(string execFile)
        {
            var start = new ProcessStartInfo(execFile)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(execFile)!,
            };
            start.Environment[WAIT_PID_ENV] = Environment.ProcessId.ToString();
            using var proc = Process.Start(start);
        }

        public static void WaitForPreviousVersion()
        {
            var value = Environment.GetEnvironmentVariable(WAIT_PID_ENV);
            if (string.IsNullOrEmpty(value))
                return;

            Environment.SetEnvironmentVariable(WAIT_PID_ENV, null);
            try
            {
                if (int.TryParse(value, out var pid))
                {
                    using var old = Process.GetProcessById(pid);
                    old.WaitForExit(30000);
                }
            }
            catch
            {
                // It has already exited.
            }
        }

        public static void CleanUp()
        {
            if (!CanInstall)
                return;

            var appDir = Path.GetDirectoryName(Environment.ProcessPath)!;
            TryRun(() => DeleteDirectory(Path.Combine(appDir, WORK_DIR)));
            TryRun(() =>
            {
                foreach (var file in Directory.GetFiles(appDir, "*" + OLD_SUFFIX))
                    TryRun(() => File.Delete(file));
            });
        }

        private static HttpClient CreateClient()
        {
            // GitHub API rejects requests without `User-Agent`.
            var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SourceGit");
            return client;
        }

        private static string GetApiUrl()
        {
            foreach (var attr in Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>())
            {
                if (attr.Key.Equals("UpdateApiUrl", StringComparison.Ordinal))
                    return attr.Value;
            }

            throw new InvalidOperationException("UpdateApiUrl is not set");
        }

        private static string FindExecutable(string dir)
        {
            string found = null;
            foreach (var file in Directory.GetFiles(dir, "SourceGit.exe", SearchOption.AllDirectories))
            {
                if (found == null || file.Length < found.Length)
                    found = file;
            }

            return found;
        }

        private static void DeleteDirectory(string dir)
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }

        private static void TryRun(Action action)
        {
            try
            {
                action();
            }
            catch
            {
                // Leftovers are deleted at the next start.
            }
        }

        private const string WORK_DIR = ".sourcegit-update";
        private const string OLD_SUFFIX = ".sourcegit-old";
        private const string WAIT_PID_ENV = "SOURCEGIT_WAIT_FOR_PID";
        private static readonly TimeSpan s_stallTimeout = TimeSpan.FromSeconds(30);
    }
}
