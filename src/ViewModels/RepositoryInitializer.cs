using System.IO;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Prepares the first commit after `git init`.
    /// </summary>
    public static class RepositoryInitializer
    {
        /// <summary>
        ///     With README the user makes the first commit: the file is staged and the message is already filled in.
        ///     Without it there is nothing to commit, so an empty commit is made to create the branch.
        /// </summary>
        public static async Task PrepareAsync(string pageId, string repo, bool withReadme, CommandLog log)
        {
            // `git init` may be run again in a repository that has its own history.
            if (await Commands.InitialCommit.HasCommitsAsync(repo))
                return;

            if (!withReadme)
            {
                await new Commands.InitialCommit(pageId, repo).Use(log).RunAsync();
                return;
            }

            if (!await new Commands.StageReadme(pageId, repo).Use(log).RunAsync())
                return;

            // The message is loaded from this file when the repository is opened.
            var gitDir = Path.Combine(repo, ".git");
            if (Directory.Exists(gitDir))
            {
                var states = Models.RepositoryUIStates.Load(gitDir);
                states.LastCommitMessage = Commands.InitialCommit.MESSAGE;
                states.Save();
            }
        }
    }
}
