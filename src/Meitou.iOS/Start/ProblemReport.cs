using System.Reflection;

namespace Meitou.Ios.Start;

/// <summary>
/// The page behind the game's Feedback button: a new issue in this port's repository, not in Meitou's, on its form for iPhones. The app sends nothing
/// itself: the player sees what is filled in, and submits it with their own account.
/// </summary>
internal static class ProblemReport
{
    /// <summary>
    /// How much of the commit is told.
    /// </summary>
    private const int CommitLength = 9;

    /// <summary>
    /// The page for this app on this phone.
    /// </summary>
    public static Uri Page() => Page(AppVersion(InformationalVersion), IssueForm.PhoneModel(), Environment.OSVersion.Version.ToString());

    /// <summary>
    /// The page with the app's version, the phone's model and the version of iOS filled in, by the fields' ids in .github/ISSUE_TEMPLATE/bug.yml.
    /// </summary>
    internal static Uri Page(string app, string phone, string system) =>
        IssueForm.Page("bug.yml", [("version", app), ("phone", phone), ("ios", system)]);

    /// <summary>
    /// The app's version with a short commit, such as 0.1+4e642df19, from <paramref name="informational"/>, which has the whole one.
    /// </summary>
    internal static string AppVersion(string informational)
    {
        int plus = informational.IndexOf('+');
        return plus < 0 ? informational : informational[..Math.Min(informational.Length, plus + 1 + CommitLength)];
    }

    /// <summary>
    /// The app's version and, behind a plus sign, the commit it was built from.
    /// </summary>
    internal static string InformationalVersion =>
        typeof(ProblemReport).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
