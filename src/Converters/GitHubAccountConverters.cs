using System.Collections.Generic;

using Avalonia.Data.Converters;

namespace SourceGit.Converters
{
    public static class GitHubAccountConverters
    {
        public static readonly FuncValueConverter<List<Models.Remote>, Models.User> ToUser =
            new(v => Models.GitHubAccount.ToUser(ViewModels.GitHubAccounts.GetLogin(v)));

        public static readonly FuncValueConverter<List<Models.Remote>, bool> IsDefault =
            new(v => ViewModels.GitHubAccounts.GetLogin(v) == null);

        public static readonly FuncValueConverter<List<Models.Remote>, bool> IsNotDefault =
            new(v => ViewModels.GitHubAccounts.GetLogin(v) != null);

        public static readonly FuncValueConverter<List<Models.Remote>, string> ToTip =
            new(v => App.Text("GitHubAccounts.Tip", ViewModels.GitHubAccounts.GetLogin(v) ?? App.Text("GitHubAccounts.Default")));

        public static readonly FuncValueConverter<Models.User, string> ToRepositoryTip =
            new(v => v == null ? null : App.Text("GitHubAccounts.RepositoryTip", v.Name));
    }
}
