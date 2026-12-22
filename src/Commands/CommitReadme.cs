using System.IO;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Creates `README.md` with the name of the repository and makes the initial commit with it.
    /// </summary>
    public class CommitReadme : Command
    {
        public CommitReadme(string ctx, string repo)
        {
            Context = ctx;
            WorkingDirectory = repo;
        }

        public async Task<bool> RunAsync()
        {
            // `git init` may be run again in a repository that has its own history.
            if (await new QueryRevisionByRefName(WorkingDirectory, "--quiet --verify HEAD").GetResultAsync().ConfigureAwait(false) != null)
                return true;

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
    }
}
