using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public record RepositoryIconFile(string FullPath, string RelativePath);

    /// <summary>
    ///     All images of a repository that can be used as its icon. The most suitable ones go first.
    /// </summary>
    public class RepositoryIconPicker : ObservableObject
    {
        public string Filter
        {
            get => _filter;
            set
            {
                if (SetProperty(ref _filter, value))
                    UpdateRows();
            }
        }

        // There may be thousands of images, so they are grouped by rows to create only visible ones.
        public List<List<RepositoryIconFile>> Rows
        {
            get => _rows;
            private set => SetProperty(ref _rows, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public bool IsEmpty
        {
            get => _isEmpty;
            private set => SetProperty(ref _isEmpty, value);
        }

        public RepositoryIconPicker(string repo)
        {
            _repo = repo;
        }

        public async Task LoadAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var token = timeout.Token;

            _files = await Task.Run(() =>
            {
                var files = new List<RepositoryIconFile>();
                foreach (var file in Models.RepositoryIcon.FindAll(_repo, token))
                    files.Add(new RepositoryIconFile(file, Path.GetRelativePath(_repo, file).Replace('\\', '/')));
                return files;
            });

            IsLoading = false;
            UpdateRows();
        }

        private void UpdateRows()
        {
            var words = (_filter ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var rows = new List<List<RepositoryIconFile>>();

            foreach (var file in _files)
            {
                if (!Array.TrueForAll(words, x => file.RelativePath.Contains(x, StringComparison.OrdinalIgnoreCase)))
                    continue;

                if (rows.Count == 0 || rows[^1].Count == ICONS_PER_ROW)
                    rows.Add([]);
                rows[^1].Add(file);
            }

            Rows = rows;
            IsEmpty = !_isLoading && rows.Count == 0;
        }

        private const int ICONS_PER_ROW = 7;

        private readonly string _repo;
        private string _filter = string.Empty;
        private bool _isLoading = true;
        private bool _isEmpty = false;
        private List<RepositoryIconFile> _files = [];
        private List<List<RepositoryIconFile>> _rows = [];
    }
}
