using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class CreateGroup : Popup
    {
        [Required(ErrorMessage = "Group name is required!")]
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value, true);
        }

        public CreateGroup(RepositoryNode parent, int column = 0)
        {
            _parent = parent;
            _column = column;
        }

        public override Task<bool> Sure()
        {
            Preferences.Instance.AddNode(new RepositoryNode()
            {
                Id = Guid.NewGuid().ToString(),
                Name = _name,
                IsRepository = false,
                IsExpanded = false,
                Column = _column,
            }, _parent, true);

            Welcome.Instance.Refresh();
            return Task.FromResult(true);
        }

        private readonly RepositoryNode _parent = null;
        private readonly int _column = 0;
        private string _name = string.Empty;
    }
}
