using System;
using System.Collections.Generic;

namespace SourceGit.Native
{
    public static class ProcessPath
    {
        /// <summary>
        ///     Adds folders that were added to `PATH` after this app was started, for example by the installer of Git.
        ///     Only Windows keeps the current value where it can be read.
        /// </summary>
        public static void Refresh()
        {
            if (!OperatingSystem.IsWindows())
                return;

            var dirs = new List<string>();
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Append(EnvironmentVariableTarget.Process);
            Append(EnvironmentVariableTarget.Machine);
            Append(EnvironmentVariableTarget.User);
            Environment.SetEnvironmentVariable("PATH", string.Join(';', dirs));

            void Append(EnvironmentVariableTarget target)
            {
                var value = Environment.GetEnvironmentVariable("PATH", target) ?? string.Empty;
                foreach (var dir in value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (known.Add(dir))
                        dirs.Add(dir);
                }
            }
        }
    }
}
