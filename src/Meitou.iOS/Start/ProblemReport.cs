using System.Reflection;
using System.Runtime.InteropServices;

namespace Meitou.Ios.Start;

/// <summary>
/// The page behind the game's Feedback button: a new issue in this port's repository, not in Meitou's, on its form for iPhones. The app sends nothing
/// itself: the player sees what is filled in, and submits it with their own account.
/// </summary>
internal static partial class ProblemReport
{
    /// <summary>
    /// The form's page. Its fields are filled by their ids in .github/ISSUE_TEMPLATE/bug.yml.
    /// </summary>
    private const string Form = "https://github.com/TropicalHibi/meitou-ios/issues/new?template=bug.yml";

    /// <summary>
    /// How much of the commit is told.
    /// </summary>
    private const int CommitLength = 9;

    /// <summary>
    /// The page for this app on this phone.
    /// </summary>
    public static Uri Page() => Page(AppVersion(InformationalVersion), PhoneModel(), Environment.OSVersion.Version.ToString());

    /// <summary>
    /// The page with the app's version, the phone's model and the version of iOS filled in.
    /// </summary>
    internal static Uri Page(string app, string phone, string system) =>
        new($"{Form}&version={Uri.EscapeDataString(app)}&phone={Uri.EscapeDataString(phone)}&ios={Uri.EscapeDataString(system)}");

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

    /// <summary>
    /// Apple's name for the phone's model, such as iPhone18,1; empty when the system does not tell it.
    /// </summary>
    private static unsafe string PhoneModel()
    {
        const int room = 64;
        byte* name = stackalloc byte[room];
        nuint length = room;

        return SystemValue("hw.machine", name, &length, null, 0) == 0 ? Marshal.PtrToStringUTF8((nint)name) ?? "" : "";
    }

    /// <summary>
    /// Reads a value of the system's (sysctl.h) into <paramref name="value"/>; 0 on success.
    /// </summary>
    [LibraryImport("/usr/lib/libSystem.dylib", EntryPoint = "sysctlbyname", StringMarshalling = StringMarshalling.Utf8)]
    private static unsafe partial int SystemValue(string name, byte* value, nuint* length, void* newValue, nuint newLength);
}
