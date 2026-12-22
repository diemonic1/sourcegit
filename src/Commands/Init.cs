namespace SourceGit.Commands
{
    public class Init : Command
    {
        public Init(string ctx, string dir)
        {
            Context = ctx;
            WorkingDirectory = dir;

            // Git still uses `master` if the name is not configured.
            var hasDefaultBranch = !string.IsNullOrEmpty(new Config(null).Get("init.defaultBranch"));
            Args = hasDefaultBranch ? "init -q" : "init -q -b main";
        }
    }
}
