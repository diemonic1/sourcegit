using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class Init : Popup
    {
        public string TargetPath
        {
            get => _targetPath;
            set => SetProperty(ref _targetPath, value);
        }

        public string Reason
        {
            get;
            private set;
        }

        /// <summary>
        ///     Create `README.md` and make the initial commit with it.
        /// </summary>
        public bool WithReadme
        {
            get;
            set;
        } = false;

        public Init(string pageId, string path, RepositoryNode parent, int bookmark, string reason, string emoji = null)
        {
            _pageId = pageId;
            _targetPath = path;
            _parentNode = parent;
            _bookmark = bookmark;
            _emoji = emoji;

            Reason = string.IsNullOrEmpty(reason) ? "unknown error" : reason;
            Reason = Reason.Trim();
        }

        public override async Task<bool> Sure()
        {
            ProgressDescription = $"Initialize git repository at: '{_targetPath}'";

            var log = new CommandLog("Initialize");
            Use(log);

            var succ = await new Commands.Init(_pageId, _targetPath)
                .Use(log)
                .ExecAsync();

            if (succ && WithReadme)
                await new Commands.CommitReadme(_pageId, _targetPath).Use(log).RunAsync();

            log.Complete();

            if (succ)
            {
                var node = Preferences.Instance.FindOrAddNodeByRepositoryPath(_targetPath, _parentNode, true);
                node.Bookmark = _bookmark;
                node.Emoji = _emoji;
                await node.UpdateStatusAsync(false, null);

                Welcome.Instance.Refresh();
            }
            return succ;
        }

        private readonly string _pageId = null;
        private string _targetPath = null;
        private readonly RepositoryNode _parentNode = null;
        private readonly int _bookmark = 0;
        private readonly string _emoji;
    }
}
