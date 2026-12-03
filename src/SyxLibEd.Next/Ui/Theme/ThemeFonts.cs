using System.Drawing.Text;

namespace SyxLibEd.Next.Ui.Theme;

/// <summary>
/// The fonts of the program. The website uses Inter and JetBrains Mono, which are usually
/// not installed on Windows: here we use Segoe UI and the first monospaced font installed.
/// The Font objects live as long as the program, which is why they are never disposed.
/// </summary>
public static class ThemeFonts
{
    private const string SansFamily = "Segoe UI";
    private static readonly string[] PreferredMonospaceFamilies = ["JetBrains Mono", "Cascadia Mono", "Consolas"];
    private static readonly string MonospaceFamily = FindMonospaceFamily();

    /// <summary>Ordinary text: search boxes, rows of the lists.</summary>
    public static readonly Font Body = new(SansFamily, 9f);

    /// <summary>Uppercase labels: panel titles, column headers.</summary>
    public static readonly Font Label = new(MonospaceFamily, 8f);

    public static readonly Font Pad = new(MonospaceFamily, 8.5f);
    public static readonly Font PadPrimary = new(MonospaceFamily, 8.5f, FontStyle.Bold);
    public static readonly Font Wordmark = new(MonospaceFamily, 11f, FontStyle.Bold);
    public static readonly Font Hex = new(MonospaceFamily, 10f);
    public static readonly Font Analysis = new(MonospaceFamily, 9f);
    public static readonly Font Status = new(MonospaceFamily, 8.5f);

    /// <summary>The code to approve in the browser during sign-in.</summary>
    public static readonly Font UserCode = new(MonospaceFamily, 20f, FontStyle.Bold);

    private static string FindMonospaceFamily()
    {
        using var installedFonts = new InstalledFontCollection();
        HashSet<string> installedNames = installedFonts.Families.Select(family => family.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string? preferredFamily = PreferredMonospaceFamilies.FirstOrDefault(installedNames.Contains);
        return preferredFamily ?? FontFamily.GenericMonospace.Name;
    }
}
