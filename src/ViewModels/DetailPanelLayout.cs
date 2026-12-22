using System.Text.Json.Serialization;

using Avalonia.Controls;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Size of the panel with details of a commit. It is one for all repositories.
    /// </summary>
    public class DetailPanelLayout
    {
        /// <summary>
        ///     Part of the page from 0 to 1, when the panel is at the bottom.
        /// </summary>
        public double Height
        {
            get => GetPart(_top, _bottom);
            set => (_top, _bottom) = Split(value);
        }

        /// <summary>
        ///     Part of the page from 0 to 1, when the panel is on the right.
        /// </summary>
        public double Width
        {
            get => GetPart(_left, _right);
            set => (_left, _right) = Split(value);
        }

        public bool IsCollapsed { get; set; } = false;

        // `GridSplitter` changes two values one by one, so they are kept as they are.
        [JsonIgnore]
        public GridLength Top { get => _top; set => _top = value; }

        [JsonIgnore]
        public GridLength Bottom { get => _bottom; set => _bottom = value; }

        [JsonIgnore]
        public GridLength Left { get => _left; set => _left = value; }

        [JsonIgnore]
        public GridLength Right { get => _right; set => _right = value; }

        private static double GetPart(GridLength other, GridLength panel)
        {
            var total = other.Value + panel.Value;
            return total > 0 ? panel.Value / total : 0.5;
        }

        private static (GridLength, GridLength) Split(double part)
        {
            if (!(part > 0 && part < 1))
                part = 0.5;
            return (new GridLength(1 - part, GridUnitType.Star), new GridLength(part, GridUnitType.Star));
        }

        private GridLength _top = new(1, GridUnitType.Star);
        private GridLength _bottom = new(1, GridUnitType.Star);
        private GridLength _left = new(1, GridUnitType.Star);
        private GridLength _right = new(1, GridUnitType.Star);
    }
}
