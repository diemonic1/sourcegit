using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    public partial class QuerySubmodules
    {
        /// <summary>
        ///     `git submodule status` stops at the first submodule that is committed but missing in `.gitmodules`.
        ///     In that case, query only the submodules described in `.gitmodules`.
        /// </summary>
        private async Task<Result> ReadMappedStatusAsync()
        {
            Args = "config -z --file .gitmodules --get-regexp ^submodule\\..*\\.path$";
            var rs = await ReadToEndAsync().ConfigureAwait(false);
            if (!rs.IsSuccess)
                return rs;

            // Each record is `<key>\n<value>`
            var mapped = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in rs.StdOut.Split('\0', StringSplitOptions.RemoveEmptyEntries))
            {
                var sep = record.IndexOf('\n');
                if (sep > 0)
                    mapped.Add(record.Substring(sep + 1).TrimEnd('/'));
            }

            Args = "ls-files -s -z";
            rs = await ReadToEndAsync().ConfigureAwait(false);
            if (!rs.IsSuccess)
                return rs;

            // Each record is `<mode> <sha> <stage>\t<path>`. Unmerged paths appear several times.
            var builder = new StringBuilder();
            foreach (var record in rs.StdOut.Split('\0', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!record.StartsWith("160000 ", StringComparison.Ordinal))
                    continue;

                var path = record.Substring(record.IndexOf('\t') + 1);
                if (mapped.Remove(path))
                    builder.Append(' ').Append(path.Quoted());
            }

            // Without paths the command would query all submodules and fail again.
            if (builder.Length == 0)
                return Result.Failed(string.Empty);

            Args = $"submodule status --{builder}";
            return await ReadToEndAsync().ConfigureAwait(false);
        }
    }
}
