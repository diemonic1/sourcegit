using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json.Serialization;

namespace SourceGit.Models
{
    public class Version
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("tag_name")]
        public string TagName { get; set; }

        [JsonPropertyName("published_at")]
        public DateTime PublishedAt { get; set; }

        [JsonPropertyName("body")]
        public string Body { get; set; }

        [JsonPropertyName("html_url")]
        public string PageUrl { get; set; }

        [JsonPropertyName("assets")]
        public List<VersionAsset> Assets { get; set; }

        [JsonIgnore]
        public VersionAsset Package => Assets?.Find(x => x.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

        [JsonIgnore]
        public System.Version CurrentVersion { get; }

        [JsonIgnore]
        public string CurrentVersionStr => $"v{CurrentVersion}";

        [JsonIgnore]
        public string NewVersionStr => $"v{TagName?.TrimStart('v', 'V')}";

        [JsonIgnore]
        public string UpdatingStr => App.Text("SelfUpdate.Updating", CurrentVersionStr, NewVersionStr);

        [JsonIgnore]
        public bool IsNewVersion =>
            System.Version.TryParse(TagName?.TrimStart('v', 'V'), out var latest) &&
            Normalize(latest).CompareTo(Normalize(CurrentVersion)) > 0;

        [JsonIgnore]
        public string ReleaseDateStr => DateTimeFormat.Format(PublishedAt, true);

        public Version()
        {
            var assembly = Assembly.GetExecutingAssembly().GetName();
            CurrentVersion = assembly.Version ?? new System.Version();
        }

        // Missing numbers are -1, so `1.0.1` would be less than `1.0.1.0`.
        public static System.Version Normalize(System.Version ver)
        {
            return new System.Version(ver.Major, ver.Minor, Math.Max(0, ver.Build), Math.Max(0, ver.Revision));
        }
    }

    public class VersionAsset
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        public long Size { get; set; }

        [JsonPropertyName("digest")]
        public string Digest { get; set; }

        [JsonPropertyName("browser_download_url")]
        public string DownloadUrl { get; set; }
    }

    public class AlreadyUpToDate;

    public class SelfUpdateFailed
    {
        public string Reason
        {
            get;
            private set;
        }

        public SelfUpdateFailed(Exception e)
        {
            if (e.InnerException is { } inner)
                Reason = inner.Message;
            else
                Reason = e.Message;
        }
    }
}
