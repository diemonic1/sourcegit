using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    /// <summary>
    ///     Runs `git init` in a new or an existing folder and opens the created repository.
    /// </summary>
    public class CreateRepository : Popup
    {
        [Required(ErrorMessage = "Repository folder is required")]
        [CustomValidation(typeof(CreateRepository), nameof(ValidateTargetPath))]
        public string TargetPath
        {
            get => _targetPath;
            set => SetProperty(ref _targetPath, value, true);
        }

        /// <summary>
        ///     The group and the icon. It also opens the repository after it is created.
        /// </summary>
        public OpenLocalRepository Options
        {
            get;
        }

        /// <summary>
        ///     Create `README.md` and make the initial commit with it.
        /// </summary>
        public bool WithReadme
        {
            get;
            set;
        } = false;

        public CreateRepository(string pageId)
        {
            _pageId = pageId;
            Options = new OpenLocalRepository(pageId, null);
        }

        public static ValidationResult ValidateTargetPath(string path, ValidationContext _)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path.Trim()))
                return new ValidationResult("Full path is required");

            path = path.Trim();
            if (File.Exists(path))
                return new ValidationResult("There is a file with this name");

            if (Directory.Exists(Path.Combine(path, ".git")) || File.Exists(Path.Combine(path, ".git")))
                return new ValidationResult("This folder is already a repository");

            return ValidationResult.Success;
        }

        public override async Task<bool> Sure()
        {
            var path = _targetPath.Trim();
            ProgressDescription = $"Initialize git repository at: '{path}'";

            try
            {
                Directory.CreateDirectory(path);
            }
            catch (Exception e)
            {
                Models.Notification.Send(_pageId, e.Message, true);
                return false;
            }

            var log = new CommandLog("Initialize");
            Use(log);

            var succ = await new Commands.Init(_pageId, path)
                .Use(log)
                .ExecAsync();

            // The repository is already created, so open it even if the commit failed (no author in git settings, for example).
            if (succ && WithReadme)
                await new Commands.CommitReadme(_pageId, path).Use(log).RunAsync();

            log.Complete();
            if (!succ)
                return false;

            Options.RepoPath = path;
            return await Options.Sure();
        }

        private readonly string _pageId;
        private string _targetPath = string.Empty;
    }
}
