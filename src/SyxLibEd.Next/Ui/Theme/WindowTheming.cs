using System.Runtime.InteropServices;

namespace SyxLibEd.Next.Ui.Theme;

/// <summary>
/// The parts of the window painted by Windows and not by the program: title bar and scroll
/// bars. They are cosmetic touches: on a Windows that does not know them the call returns
/// an error and the window stays light, which is why the result is not checked.
/// </summary>
public static class WindowTheming
{
    private const int UseImmersiveDarkModeAttribute = 20;

    /// <summary>The same attribute had the number 19 before Windows 10 version 2004 (for example on Windows Server 2019).</summary>
    private const int UseImmersiveDarkModeAttributeBeforeVersion2004 = 19;

    private const int Succeeded = 0;
    private const string DarkScrollBarsThemeName = "DarkMode_Explorer";

    public static void UseDarkTitleBar(IntPtr windowHandle)
    {
        int isEnabled = 1;
        int result = DwmSetWindowAttribute(windowHandle, UseImmersiveDarkModeAttribute, ref isEnabled, sizeof(int));
        if (result != Succeeded)
        {
            _ = DwmSetWindowAttribute(windowHandle, UseImmersiveDarkModeAttributeBeforeVersion2004, ref isEnabled, sizeof(int));
        }
    }

    public static void UseDarkScrollBars(IntPtr controlHandle)
    {
        _ = SetWindowTheme(controlHandle, DarkScrollBarsThemeName, null);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr windowHandle, int attribute, ref int attributeValue, int attributeSize);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr windowHandle, string? applicationName, string? idList);
}
