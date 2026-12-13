namespace vibrance.GUI.common
{
    /// <summary>
    /// Where new versions are published. The app never contacts GitHub on its own: an automatic
    /// update check made Chrome block the unsigned single-file build as dangerous, so the Updates
    /// button only opens this page in the browser.
    /// </summary>
    internal static class UpdateChecker
    {
        internal const string ReleasesPage = "https://github.com/rekznoz/vibranceGUI/releases/latest";
    }
}
