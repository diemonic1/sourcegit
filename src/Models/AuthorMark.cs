using System;

namespace SourceGit.Models
{
    /// <summary>
    ///     Color of the frame around an author in the list of commits.
    /// </summary>
    public class AuthorMark
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public uint Color { get; set; } = 0;

        // One person may use several emails with the same name, so any match is enough.
        public bool IsFor(User user)
        {
            return IsSame(Email, user.Email) || IsSame(Name, user.Name);
        }

        private static bool IsSame(string l, string r)
        {
            return !string.IsNullOrWhiteSpace(l) && l.Equals(r, StringComparison.OrdinalIgnoreCase);
        }
    }
}
