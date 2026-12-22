using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Makes the empty initial commit, because a branch does not exist and can not be pushed before it.
    ///     Does nothing if there are commits already.
    /// </summary>
    public class InitialCommit : Command
    {
        public const string MESSAGE = "Initial commit";

        public InitialCommit(string ctx, string repo)
        {
            Context = ctx;
            WorkingDirectory = repo;

            // `--only` keeps files staged by the user out of this commit.
            Args = $"commit --only --allow-empty -m \"{MESSAGE}\"";
        }

        public async Task<bool> RunAsync()
        {
            if (await HasCommitsAsync(WorkingDirectory).ConfigureAwait(false))
                return true;

            return await ExecAsync().ConfigureAwait(false);
        }

        public static async Task<bool> HasCommitsAsync(string repo)
        {
            return await new QueryRevisionByRefName(repo, "--quiet --verify HEAD").GetResultAsync().ConfigureAwait(false) != null;
        }
    }
}
