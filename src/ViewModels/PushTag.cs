using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class PushTag : Popup
    {
        public Models.Tag Target
        {
            get;
        }

        public List<Models.Remote> Remotes
        {
            get => _repo.Remotes;
        }

        public Models.Remote SelectedRemote
        {
            get;
            set;
        }

        public bool PushAllRemotes
        {
            get => _pushAllRemotes;
            set => SetProperty(ref _pushAllRemotes, value);
        }

        public override TitleProgress TitleProgress { get; } = new();

        public PushTag(Repository repo, Models.Tag target)
        {
            _repo = repo;
            Target = target;
            SelectedRemote = _repo.Remotes[0];
            CanTerminate = true;
        }

        public override async Task<bool> Sure()
        {
            using var lockWatcher = _repo.LockWatcher();
            ProgressDescription = "Pushing tag ...";

            var log = _repo.CreateLog("Push Tag");
            Use(log);

            _cancellation = new CancellationTokenSource();
            var token = _cancellation.Token;

            var succ = true;
            var tag = $"refs/tags/{Target.Name}";
            if (_pushAllRemotes)
            {
                foreach (var remote in _repo.Remotes)
                {
                    succ = await new Commands.Push(_repo.FullPath, remote, tag, false)
                        .WithCancellation(token)
                        .Use(log)
                        .ExecAsync();
                    if (!succ || token.IsCancellationRequested)
                        break;
                }
            }
            else
            {
                succ = await new Commands.Push(_repo.FullPath, SelectedRemote, tag, false)
                    .WithCancellation(token)
                    .Use(log)
                    .ExecAsync();
            }

            log.Complete();

            _cancellation = null;
            return succ;
        }

        public override void Terminate()
        {
            // Just fire cancel event and UI will auto wait the `Sure` complete
            var _ = _cancellation?.CancelAsync();
        }

        private readonly Repository _repo = null;
        private bool _pushAllRemotes = false;
        private CancellationTokenSource _cancellation = null;
    }
}
