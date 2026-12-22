using System;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Git can not rename a branch on a server, so it is pushed with the new name and the old one is deleted. Both are
    ///     done in a single atomic push: if the server rejects one of them (the default or a protected branch), nothing changes.
    /// </summary>
    public class RenameRemoteBranch : Command
    {
        public RenameRemoteBranch(string repo, Models.Remote remote, Models.Branch branch, string newName)
        {
            WorkingDirectory = repo;
            Context = repo;
            SSHKey = remote.PrivateSSHKey;

            _remote = remote.Name;
            _branch = branch;
            _newName = newName;
        }

        public async Task<bool> RunAsync()
        {
            // The branch on the server may have commits that are not fetched yet.
            if (!await FetchAsync(_branch.Name).ConfigureAwait(false))
                return false;

            var sha = await new QueryRevisionByRefName(WorkingDirectory, _branch.FullName).GetResultAsync().ConfigureAwait(false);
            if (string.IsNullOrEmpty(sha))
                return false;

            // It must not overwrite an existing branch or delete commits that were pushed after the fetch above.
            Args = $"push --progress --atomic --force-with-lease=refs/heads/{_newName}: --force-with-lease=refs/heads/{_branch.Name}:{sha} " +
                   $"{_remote} {sha}:refs/heads/{_newName} :refs/heads/{_branch.Name}";
            if (!await ExecAsync().ConfigureAwait(false))
                return false;

            // Refs that differ only in case are the same file on Windows and macOS, so it was deleted with the old one.
            if (_newName.Equals(_branch.Name, StringComparison.OrdinalIgnoreCase))
                await FetchAsync(_newName).ConfigureAwait(false);

            return true;
        }

        private async Task<bool> FetchAsync(string name)
        {
            Args = $"fetch --progress --no-tags {_remote} +refs/heads/{name}:refs/remotes/{_remote}/{name}";
            return await ExecAsync().ConfigureAwait(false);
        }

        private readonly string _remote;
        private readonly Models.Branch _branch;
        private readonly string _newName;
    }
}
