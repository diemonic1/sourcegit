using System;
using System.Collections.Generic;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     A row of the list: a title of the group or some emojis.
    /// </summary>
    public record EmojiRow(string Title, List<Models.Emoji> Emojis);

    public class EmojiPicker : ObservableObject
    {
        public string Filter
        {
            get => _filter;
            set
            {
                if (SetProperty(ref _filter, value))
                    Rows = CreateRows();
            }
        }

        public List<EmojiRow> Rows
        {
            get => _rows;
            private set
            {
                if (SetProperty(ref _rows, value))
                    OnPropertyChanged(nameof(IsEmpty));
            }
        }

        public bool IsEmpty => _rows.Count == 0;

        public EmojiPicker()
        {
            _rows = CreateRows();
        }

        // The list is long, so emojis are grouped by rows to create only visible ones.
        private List<EmojiRow> CreateRows()
        {
            var words = (_filter ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var rows = new List<EmojiRow>();
            var group = string.Empty;
            List<Models.Emoji> row = null;

            foreach (var emoji in Models.Emoji.All)
            {
                if (!emoji.IsMatch(words))
                    continue;

                if (emoji.Group != group)
                {
                    group = emoji.Group;
                    row = null;
                    rows.Add(new EmojiRow(App.Text($"EmojiPicker.{group}"), []));
                }

                if (row == null || row.Count == EMOJIS_PER_ROW)
                {
                    row = [];
                    rows.Add(new EmojiRow(null, row));
                }

                row.Add(emoji);
            }

            return rows;
        }

        private const int EMOJIS_PER_ROW = 10;

        private string _filter = string.Empty;
        private List<EmojiRow> _rows = [];
    }
}
