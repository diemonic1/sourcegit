using System;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Queries the name and email that git uses to sign commits. Pass null to query the global ones.
    /// </summary>
    public class QueryAuthor : Command
    {
        public QueryAuthor(string repo)
        {
            Context = repo;
            WorkingDirectory = repo ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        public async Task<(string Name, string Email)> GetAsync(bool onlyLocal)
        {
            var scope = onlyLocal ? "--local " : string.Empty;

            Args = $"config {scope}--get user.name";
            var name = await ReadToEndAsync().ConfigureAwait(false);

            Args = $"config {scope}--get user.email";
            var email = await ReadToEndAsync().ConfigureAwait(false);

            return (name.StdOut.Trim(), email.StdOut.Trim());
        }
    }
}
