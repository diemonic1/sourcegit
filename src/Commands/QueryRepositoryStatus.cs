using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    public partial class QueryRepositoryStatus : Command
    {
        [GeneratedRegex(@"\+(\d+) \-(\d+)")]
        private static partial Regex REG_BRANCH_AB();

        public QueryRepositoryStatus(string repo)
        {
            WorkingDirectory = repo;
            RaiseError = false;
        }

        public async Task<Models.RepositoryStatus> GetResultAsync()
        {
            // `-uall` as in `QueryLocalChanges`: `-unormal` reports folders with only empty folders inside as untracked.
            Args = "--no-optional-locks status --porcelain=v2 -b -uall --ignore-submodules=dirty";
            var rs = await ReadToEndAsync().ConfigureAwait(false);
            if (!rs.IsSuccess)
                return null;

            var status = new Models.RepositoryStatus();
            var lines = rs.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            var count = lines.Length;
            if (count < 2)
                return null;

            var sha1 = lines[0].Substring(13).Trim(); // Remove "# branch.oid " prefix
            var head = lines[1].Substring(14).Trim(); // Remove "# branch.head " prefix

            if (head.Equals("(detached)", StringComparison.Ordinal))
                status.CurrentBranch = sha1.Length > 10 ? $"({sha1.Substring(0, 10)})" : "-";
            else
                status.CurrentBranch = head;

            var hasLocalChanges = false;
            for (var i = 2; i < count; i++)
            {
                var line = lines[i];
                if (line.StartsWith("# ", StringComparison.Ordinal))
                {
                    if (line.StartsWith("# branch.ab ", StringComparison.Ordinal))
                        ParseTrackStatus(status, line.Substring(12).Trim());
                }
                else
                {
                    hasLocalChanges = true;
                    CountChange(status, line);
                }
            }

            status.HasLocalChanges = hasLocalChanges;
            return status;
        }

        private static void CountChange(Models.RepositoryStatus status, string line)
        {
            if (line[0] == '?')
            {
                status.Untracked++;
            }
            else if (line[0] == 'u')
            {
                status.Conflicts++;
            }
            else if (line.Length > 3) // "1 XY ..." or "2 XY ..."
            {
                if (line[2] != '.')
                    status.Staged++;
                if (line[3] != '.')
                    status.Unstaged++;
            }
        }

        private void ParseTrackStatus(Models.RepositoryStatus status, string input)
        {
            var match = REG_BRANCH_AB().Match(input);
            if (match.Success)
            {
                status.Ahead = int.Parse(match.Groups[1].Value);
                status.Behind = int.Parse(match.Groups[2].Value);
            }
        }
    }
}
