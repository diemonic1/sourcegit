using System;
using System.IO;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Creates `README.md` with the name of the repository, if it does not exist yet, and stages it.
    /// </summary>
    public class StageReadme : Command
    {
        public StageReadme(string ctx, string repo)
        {
            Context = ctx;
            WorkingDirectory = repo;
            Args = $"add --force -- {FILE_NAME}";
        }

        public async Task<bool> RunAsync()
        {
            try
            {
                var file = Path.Combine(WorkingDirectory, FILE_NAME);
                if (!File.Exists(file))
                {
                    var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(WorkingDirectory)));
                    await File.WriteAllTextAsync(file, $"# {name}\n").ConfigureAwait(false);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                RaiseException(e.Message);
                return false;
            }

            return await ExecAsync().ConfigureAwait(false);
        }

        private const string FILE_NAME = "README.md";
    }
}
