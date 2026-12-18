using System.Diagnostics;

namespace Fonti.Cli;

/// <summary>Opens a link in the owner's default browser. Tests replace it.</summary>
public interface IBrowser
{
    void Open(Uri link);
}

internal sealed class DefaultBrowser : IBrowser
{
    public void Open(Uri link)
    {
        try
        {
            using var _ = Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception problem) when (problem is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            // No browser to open, such as over SSH. The link is printed, so the owner can open it.
        }
    }
}
