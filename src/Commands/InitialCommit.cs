using System.IO;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Makes the initial commit, because a branch does not exist and can not be pushed before it. The commit is empty,
    ///     or contains `README.md` with the name of the repository. Does nothing if there are commits already.
    /// </summary>
    public class InitialCommit : Command
    {
        public InitialCommit(string ctx, string repo, bool withReadme)
        {
            Context = ctx;
            WorkingDirectory = repo;
            _withReadme = withReadme;
        }

        public async Task<bool> RunAsync()
        {
            // `git init` may be run again in a repository that has its own history.
            if (await new QueryRevisionByRefName(WorkingDirectory, "--quiet --verify HEAD").GetResultAsync().ConfigureAwait(false) != null)
                return true;

            // `--only` keeps files staged by the user out of this commit.
            if (!_withReadme)
            {
                Args = "commit --only --allow-empty -m \"Initial commit\"";
                return await ExecAsync().ConfigureAwait(false);
            }

            try
            {
                // The existing file is committed as it is.
                var file = Path.Combine(WorkingDirectory, FILE_NAME);
                if (!File.Exists(file))
                {
                    var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(WorkingDirectory)));
                    await File.WriteAllTextAsync(file, $"# {name}\n").ConfigureAwait(false);
                }
            }
            catch (IOException e)
            {
                RaiseException(e.Message);
                return false;
            }
            catch (System.UnauthorizedAccessException e)
            {
                RaiseException(e.Message);
                return false;
            }

            Args = $"add --force -- {FILE_NAME}";
            if (!await ExecAsync().ConfigureAwait(false))
                return false;

            Args = $"commit --only -m \"Initial commit\" -- {FILE_NAME}";
            return await ExecAsync().ConfigureAwait(false);
        }

        private const string FILE_NAME = "README.md";
        private readonly bool _withReadme;
    }
}
