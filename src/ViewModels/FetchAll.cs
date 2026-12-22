using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Updates upstreams of all local branches by fetching every remote tracked by at least one of them.
    /// </summary>
    public class FetchAll : Popup
    {
        public FetchAll(Repository repo, List<Models.Remote> remotes)
        {
            _repo = repo;
            _remotes = remotes;
            CanTerminate = true;
        }

        public static List<Models.Remote> GetTrackedRemotes(Repository repo)
        {
            return repo.Remotes.FindAll(r =>
            {
                var prefix = $"refs/remotes/{r.Name}/";
                return repo.Branches.Exists(b =>
                    b.IsLocal &&
                    !string.IsNullOrEmpty(b.Upstream) &&
                    b.Upstream.StartsWith(prefix, StringComparison.Ordinal));
            });
        }

        public override async Task<bool> Sure()
        {
            using var lockWatcher = _repo.LockWatcher();

            // Shares options with the `Fetch` popup.
            var notags = _repo.UIStates.FetchWithoutTags;
            var force = _repo.UIStates.EnableForceOnFetch;
            var log = _repo.CreateLog("Fetch All");
            Use(log);

            _cancellation = new CancellationTokenSource();
            var token = _cancellation.Token;

            foreach (var remote in _remotes)
            {
                await new Commands.Fetch(_repo.FullPath, remote, notags, force)
                    .WithCancellation(token)
                    .Use(log)
                    .ExecAsync();

                if (token.IsCancellationRequested)
                    break;
            }

            log.Complete();

            if (!token.IsCancellationRequested)
                _repo.MarkFetched();

            _cancellation = null;
            return true;
        }

        public override void Terminate()
        {
            // Just fire cancel event and UI will auto wait the `Sure` complete
            var _ = _cancellation?.CancelAsync();
        }

        private readonly Repository _repo;
        private readonly List<Models.Remote> _remotes;
        private CancellationTokenSource _cancellation = null;
    }
}
