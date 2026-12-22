using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class RenameBranch : Popup
    {
        public Models.Branch Target
        {
            get;
        }

        // Remote branch that is tracked by the local `Target`.
        public Models.Branch Upstream
        {
            get;
        }

        public string RenameUpstreamTip
        {
            get;
        }

        public bool RenameUpstream
        {
            get => _renameUpstream;
            set
            {
                if (SetProperty(ref _renameUpstream, value))
                {
                    OnPropertyChanged(nameof(IsRemoteAffected));
                    ValidateProperty(_name, nameof(Name));
                }
            }
        }

        public bool IsRemoteAffected => !Target.IsLocal || _renameUpstream;

        [Required(ErrorMessage = "Branch name is required!!!")]
        [CustomValidation(typeof(RenameBranch), nameof(ValidateBranchName))]
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value, true);
        }

        public RenameBranch(Repository repo, Models.Branch target)
        {
            _repo = repo;
            _name = target.Name;
            Target = target;

            if (target.IsLocal && !string.IsNullOrEmpty(target.Upstream))
            {
                Upstream = repo.Branches.Find(x => !x.IsLocal && x.FullName.Equals(target.Upstream, StringComparison.Ordinal));
                if (Upstream != null)
                {
                    RenameUpstreamTip = App.Text("RenameBranch.WithTrackingRemote", Upstream.FriendlyName);

                    // `feature` may track `origin/master`, that should not be renamed by accident.
                    _renameUpstream = Upstream.Name.Equals(target.Name, StringComparison.Ordinal);
                }
            }
        }

        public static ValidationResult ValidateBranchName(string name, ValidationContext ctx)
        {
            if (ctx.ObjectInstance is RenameBranch rename)
            {
                if (!Models.RefName.IsValidBranchName(name))
                    return new ValidationResult("Bad branch name format!");

                var remoteBranch = rename.GetRemoteBranch();
                foreach (var b in rename._repo.Branches)
                {
                    var isSameScope = b.IsLocal ? rename.Target.IsLocal : b.Remote.Equals(remoteBranch?.Remote, StringComparison.Ordinal);
                    if (isSameScope && b != rename.Target && b != remoteBranch && b.Name.Equals(name, StringComparison.Ordinal))
                        return new ValidationResult("A branch with same name already exists!!!");
                }
            }

            return ValidationResult.Success;
        }

        public override async Task<bool> Sure()
        {
            if (Target.Name.Equals(_name, StringComparison.Ordinal))
                return true;

            using var lockWatcher = _repo.LockWatcher();
            ProgressDescription = $"Rename '{Target.FriendlyName}'";

            var log = _repo.CreateLog($"Rename Branch '{Target.FriendlyName}'");
            Use(log);

            // The remote branch goes first: if the server rejects it, the local one keeps its name too.
            var remoteBranch = GetRemoteBranch();
            var isRemoteRenamed = false;
            if (remoteBranch != null && !remoteBranch.Name.Equals(_name, StringComparison.Ordinal))
            {
                var remote = _repo.Remotes.Find(x => x.Name.Equals(remoteBranch.Remote, StringComparison.Ordinal));
                isRemoteRenamed = remote != null && await new Commands.RenameRemoteBranch(_repo.FullPath, remote, remoteBranch, _name)
                    .Use(log)
                    .RunAsync();

                if (!isRemoteRenamed)
                {
                    log.Complete();
                    return false;
                }
            }

            var succ = true;
            if (Target.IsLocal)
            {
                succ = await new Commands.Branch(_repo.FullPath, Target.Name)
                    .Use(log)
                    .RenameAsync(_name);
            }

            if (isRemoteRenamed)
            {
                foreach (var b in _repo.Branches)
                {
                    if (!b.IsLocal || !remoteBranch.FullName.Equals(b.Upstream, StringComparison.Ordinal))
                        continue;

                    var local = b == Target && succ ? _name : b.Name;
                    await new Commands.Config(_repo.FullPath)
                        .Use(log)
                        .SetAsync($"branch.{local}.merge", $"refs/heads/{_name}");
                }

                _repo.UIStates.RenameBranchFilter(remoteBranch.FullName, $"refs/remotes/{remoteBranch.Remote}/{_name}");
            }

            if (Target.IsLocal && succ)
                _repo.RefreshAfterRenameBranch(Target, _name);

            if (isRemoteRenamed)
                _repo.MarkBranchesDirtyManually();

            log.Complete();
            return succ;
        }

        private Models.Branch GetRemoteBranch()
        {
            if (!Target.IsLocal)
                return Target;

            return _renameUpstream ? Upstream : null;
        }

        private readonly Repository _repo;
        private string _name;
        private bool _renameUpstream = false;
    }
}
