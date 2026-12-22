using System.Collections.Generic;

using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace SourceGit.ViewModels
{
    // Actions for an author: keep colors only for the commits of this person and mark this person with a frame.
    public partial class Histories
    {
        public Models.User FilteredUser
        {
            get => _filteredUser;
        }

        public bool IsFilteredBy(Models.User user, bool isCommitter)
        {
            return _filteredUser != null && _isFilteredByCommitter == isCommitter && _filteredUser.Equals(user);
        }

        public void ToggleUserFilter(Models.User user, bool isCommitter)
        {
            if (IsFilteredBy(user, isCommitter))
                ClearUserFilter();
            else
                SetCommitsFilter(new Models.OwnCommits(user, isCommitter), user, isCommitter);
        }

        public void ClearUserFilter()
        {
            if (_filteredUser != null)
                SetCommitsFilter(null, null, false);
        }

        public uint? GetAuthorColor(Models.User user)
        {
            return _repo.UIStates.AuthorMarks.Find(x => x.IsFor(user))?.Color;
        }

        // Null removes the frame.
        public void SetAuthorColor(Models.User user, uint? color)
        {
            var marks = _repo.UIStates.AuthorMarks;
            marks.RemoveAll(x => x.IsFor(user));
            if (color is { } value)
                marks.Add(new Models.AuthorMark() { Name = user.Name, Email = user.Email, Color = value });

            _repo.UIStates.Save();
            UpdateAuthorFrames(_commits);
            OnPropertyChanged(AuthorMarksChanged);
        }

        private void UpdateAuthorFrames(List<Models.Commit> commits)
        {
            // Users are cached, so there are much fewer of them than commits.
            var brushes = new Dictionary<Models.User, IBrush>();
            foreach (var commit in commits)
            {
                if (!brushes.TryGetValue(commit.Author, out var brush))
                {
                    brush = GetAuthorColor(commit.Author) is { } color ? new ImmutableSolidColorBrush(color) : null;
                    brushes.Add(commit.Author, brush);
                }

                commit.AuthorFrame = brush;
            }
        }

        private void SetCommitsFilter(Models.OwnCommits filter, Models.User user, bool isCommitter)
        {
            _ownCommits = filter;
            _filteredUser = user;
            _isFilteredByCommitter = isCommitter;

            OnPropertyChanged(nameof(IsOnlyOwnBranches));
            OnPropertyChanged(nameof(FilteredUser));
            Tree.SetOwnCommits(filter);
            GenerateGraph(_commits);
        }

        public const string AuthorMarksChanged = "AuthorMarks";

        private Models.User _filteredUser = null;
        private bool _isFilteredByCommitter = false;
    }
}
