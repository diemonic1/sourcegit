using System.IO;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Message for a commit of a single file, as in GitHub Desktop. It is shown as a placeholder and used if the user
    ///     has not written anything.
    /// </summary>
    public partial class WorkingCopy
    {
        public string SuggestedCommitMessage
        {
            get => _suggestedCommitMessage;
            private set => SetProperty(ref _suggestedCommitMessage, value);
        }

        public bool CanCommit => !string.IsNullOrWhiteSpace(_commitMessage) || _suggestedCommitMessage != null;

        private void UpdateSuggestedCommitMessage()
        {
            // Merge, rebase and others have their own messages.
            var isSingle = !_useAmend && _inProgressContext == null && _staged.Count == 1;
            SuggestedCommitMessage = isSingle ? Suggest(_staged[0]) : null;
            OnPropertyChanged(nameof(CanCommit));
        }

        private static string Suggest(Models.Change change)
        {
            var name = Path.GetFileName(change.Path.TrimEnd('/'));
            switch (change.Index)
            {
                case Models.ChangeState.Added:
                case Models.ChangeState.Copied:
                    return $"Create {name}";
                case Models.ChangeState.Deleted:
                    return $"Delete {name}";
                case Models.ChangeState.Renamed:
                    var old = Path.GetFileName(change.OriginalPath);
                    return string.IsNullOrEmpty(old) || old == name ? $"Move {name}" : $"Rename {old} to {name}";
                default:
                    return $"Update {name}";
            }
        }

        private string _suggestedCommitMessage = null;
    }
}
