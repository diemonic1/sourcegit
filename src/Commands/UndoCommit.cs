using System;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Undoes the last commit of the current branch. All its changes stay staged.
    /// </summary>
    public class UndoCommit : Command
    {
        public record Target(string SHA, string[] Parents)
        {
            public bool IsMerge => Parents.Length > 1;
        }

        public UndoCommit(string repo)
        {
            WorkingDirectory = repo;
            Context = repo;
        }

        /// <summary>
        ///     Returns the last commit, or null if it already exists in any remote branch.
        /// </summary>
        public Target GetTarget()
        {
            Args = QUERY_ARGS;
            return Parse(ReadToEnd());
        }

        public async Task<Target> GetTargetAsync()
        {
            Args = QUERY_ARGS;
            return Parse(await ReadToEndAsync().ConfigureAwait(false));
        }

        public async Task<bool> RunAsync(Target target)
        {
            // The first commit has no parent to go back to. Without `HEAD`, all tracked files become staged as new ones.
            // The old value is passed to git, so nothing happens if the branch was changed in the meantime.
            Args = target.Parents.Length == 0
                ? $"update-ref -d HEAD {target.SHA}"
                : $"update-ref -m \"reset: undo commit\" HEAD {target.Parents[0]} {target.SHA}";
            return await ExecAsync().ConfigureAwait(false);
        }

        private static Target Parse(Result rs)
        {
            if (!rs.IsSuccess)
                return null;

            var parts = rs.StdOut.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? null : new Target(parts[0], parts[1..]);
        }

        // If `HEAD` is not pushed, it is always the first one in the output.
        private const string QUERY_ARGS = "log -1 --no-show-signature --format=\"%H %P\" HEAD --not --remotes";
    }
}
