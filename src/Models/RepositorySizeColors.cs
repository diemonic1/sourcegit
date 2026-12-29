namespace SourceGit.Models
{
    /// <summary>
    ///     Default thresholds (MB) and colors (ARGB) for sizes of repositories. Smaller sizes have the color of usual text.
    /// </summary>
    public static class RepositorySizeColors
    {
        public const int DefaultMediumThreshold = 300;
        public const int DefaultLargeThreshold = 1536;

        public static uint DefaultMedium(bool isDark) => isDark ? 0xFFBFA77F : 0xFF8A6A35;
        public static uint DefaultLarge(bool isDark) => isDark ? 0xFFC98F8B : 0xFF9C5450;
    }
}
