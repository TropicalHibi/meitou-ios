using System.Runtime.InteropServices;

namespace Meitou.Ios.Start;

/// <summary>
/// The forms for new issues in this port's repository, opened in the browser with fields filled in.
/// </summary>
internal static partial class IssueForm
{
    /// <summary>
    /// The page for a new issue.
    /// </summary>
    private const string NewIssue = "https://github.com/TropicalHibi/meitou-ios/issues/new";

    /// <summary>
    /// The page of the form in .github/ISSUE_TEMPLATE/<paramref name="file"/>, with <paramref name="fields"/> filled in by their ids.
    /// </summary>
    public static Uri Page(string file, IEnumerable<(string Id, string Value)> fields) =>
        new($"{NewIssue}?template={file}" + string.Concat(fields.Select(field => $"&{field.Id}={Uri.EscapeDataString(field.Value)}")));

    /// <summary>
    /// Apple's name for the phone's model, such as iPhone18,1; empty when the system does not tell it.
    /// </summary>
    public static unsafe string PhoneModel()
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
