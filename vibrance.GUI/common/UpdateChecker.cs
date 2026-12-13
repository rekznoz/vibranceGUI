using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace vibrance.GUI.common
{
    /// <summary>
    /// Asks GitHub for the latest release of this fork. It only reads the version number and never
    /// downloads or runs anything: the user decides whether to open the download page.
    /// </summary>
    internal static class UpdateChecker
    {
        internal const string ReleasesPage = "https://github.com/rekznoz/vibranceGUI/releases/latest";
        private const string LatestReleaseApi = "https://api.github.com/repos/rekznoz/vibranceGUI/releases/latest";
        private static readonly Regex TagName = new Regex("\"tag_name\"\\s*:\\s*\"[vV]?(?<version>[0-9]+(\\.[0-9]+){1,3})\"");

        internal static Version CurrentVersion
        {
            get { return Normalize(Assembly.GetExecutingAssembly().GetName().Version); }
        }

        /// <summary>Returns the newer version when there is one, and null otherwise or when GitHub cannot be reached.</summary>
        internal static Task<Version> FindNewerVersionAsync()
        {
            return Task.Run(() =>
            {
                Version latest = ReadLatestVersion();
                return latest != null && latest > CurrentVersion ? latest : null;
            });
        }

        private static Version ReadLatestVersion()
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(LatestReleaseApi);
                request.Method = "GET";
                // GitHub rejects API requests without a User-Agent.
                request.UserAgent = "vibranceGUI/" + CurrentVersion;
                request.Accept = "application/vnd.github+json";
                request.Timeout = 10000;
                request.ReadWriteTimeout = 10000;

                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                    return ParseReleaseVersion(reader.ReadToEnd());
            }
            catch (Exception ex) when (ex is WebException || ex is IOException || ex is NotSupportedException)
            {
                // Offline, rate limited or no release yet: try again another day.
                Trace.TraceInformation("vibranceGUI update check failed: {0}", ex.Message);
                return null;
            }
        }

        /// <summary>Reads the version from the tag_name of a GitHub release, for example "v2.6.0".</summary>
        internal static Version ParseReleaseVersion(string releaseJson)
        {
            Match match = TagName.Match(releaseJson ?? "");
            return match.Success && Version.TryParse(match.Groups["version"].Value, out Version version)
                ? Normalize(version)
                : null;
        }

        /// <summary>2.5 and 2.5.0.0 both become 2.5.0, so they compare as equal.</summary>
        internal static Version Normalize(Version version)
        {
            return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
        }

        internal static string Today
        {
            get { return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        }
    }
}
