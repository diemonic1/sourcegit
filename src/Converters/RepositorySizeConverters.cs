using Avalonia.Data.Converters;

namespace SourceGit.Converters
{
    public static class RepositorySizeConverters
    {
        public static readonly FuncValueConverter<Models.RepositorySize, string> ToShortText =
            new(v => v == null ? "..." : Format(v.Total));

        public static string Format(long bytes)
        {
            var units = App.Text("Welcome.Size.Units").Split(',');
            var value = (double)bytes;
            var unit = 0;
            while (value >= 1000 && unit < units.Length - 1)
            {
                value /= 1024;
                unit++;
            }

            // Tenths are only useful for small numbers of large units.
            var format = unit >= 2 && value < 100 ? "0.#" : "0";
            return $"{value.ToString(format)} {units[unit]}";
        }
    }
}
