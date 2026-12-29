namespace SourceGit.Models
{
    /// <summary>
    ///     Who can see the repository on GitHub. The numbers are stored in preferences.
    /// </summary>
    public enum RepositoryVisibility
    {
        Unknown = 0,
        Public = 1,
        Private = 2,
        Internal = 3,
    }
}
