using System;
using System.Diagnostics;
using System.Text.RegularExpressions;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Progress of a popup that is shown under the title of the repository instead of the popup itself.
    /// </summary>
    public partial class TitleProgress : ObservableObject
    {
        // Mouse clicks on the repository are blocked while the popup is running.
        public bool BlocksRepository { get; init; } = false;

        // Count of `git fetch` commands to run.
        public int Steps { get; set; } = 1;

        public bool IsSucceeded { get; private set; } = false;

        public string Description
        {
            get => _description;
            private set => SetProperty(ref _description, value);
        }

        /// <summary>
        ///     From 0 to 1, never decreases. Git reports nothing until objects are being transferred, so the first part is filled by time.
        /// </summary>
        public double Value
        {
            get
            {
                if (IsSucceeded)
                    return 1;

                var waiting = WAITING_PART * (1 - Math.Exp(-_time.Elapsed.TotalSeconds / 3));
                _value = Math.Max(_value, (Math.Max(_step, 0) + Math.Max(waiting, _stepValue)) / Steps);
                return _value;
            }
        }

        public void Start()
        {
            _time.Restart();
        }

        public void Finish(bool succeeded)
        {
            IsSucceeded = succeeded;
        }

        public void OnReceiveLine(string line)
        {
            if (line.StartsWith("$ git fetch ", StringComparison.Ordinal))
            {
                _step = Math.Min(_step + 1, Steps - 1);
                _stepValue = 0;
                _time.Restart();
            }

            Description = line;

            var match = REG_PROGRESS().Match(line);
            if (!match.Success)
                return;

            var (from, to) = match.Groups[1].Value switch
            {
                "Receiving objects" or "Unpacking objects" or "Writing objects" => (WAITING_PART, 0.85),
                "Resolving deltas" => (0.85, 0.95),
                "Updating files" or "Filtering content" => (0.95, 1.0),
                _ => (0.0, 0.0),
            };

            var percent = Math.Min(int.Parse(match.Groups[2].Value), 100) / 100.0;
            _stepValue = Math.Max(_stepValue, from + (to - from) * percent);
        }

        [GeneratedRegex(@"^(?:remote: )?([A-Z][a-z]+ [a-z]+):\s+(\d{1,3})%")]
        private static partial Regex REG_PROGRESS();

        private const double WAITING_PART = 0.3;

        private readonly Stopwatch _time = new();
        private string _description = string.Empty;
        private double _value = 0;
        private double _stepValue = 0;
        private int _step = -1;
    }
}
