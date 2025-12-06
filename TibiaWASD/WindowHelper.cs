using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;

namespace TibiaWASD;

public static class WindowHelper
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    public static string GetActiveWindowTitle()
    {
        const int nChars = 256;
        StringBuilder Buff = new StringBuilder(nChars);
        IntPtr handle = GetForegroundWindow();

        if (GetWindowText(handle, Buff, nChars) > 0)
        {
            return Buff.ToString();
        }
        return string.Empty;
    }

    public static int AttachedProcessId { get; set; } = -1;

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    public static bool IsTibiaActive()
    {
        if (AttachedProcessId == -1) return false;

        IntPtr handle = GetForegroundWindow();
        if (handle == IntPtr.Zero) return false;

        GetWindowThreadProcessId(handle, out uint pid);
        return pid == AttachedProcessId;
    }

    public static bool IsAttachedProcessRunning()
    {
        if (AttachedProcessId == -1) return true; // Not attached yet, don't close

        try
        {
            Process.GetProcessById(AttachedProcessId);
            return true;
        }
        catch (ArgumentException)
        {
            return false; // Process doesn't exist
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, [Out] byte[] lpBuffer, int dwSize, out IntPtr lpNumberOfBytesRead);

    public static bool IsLoginWindowOpen()
    {
        if (AttachedProcessId == -1) return false;

        try
        {
            Process process = Process.GetProcessById(AttachedProcessId);
            if (process.MainModule == null) return false;

            IntPtr baseAddress = process.MainModule.BaseAddress;
            IntPtr targetAddress = IntPtr.Add(baseAddress, 0x31C5E8);

            byte[] buffer = new byte[1];
            if (ReadProcessMemory(process.Handle, targetAddress, buffer, 1, out _))
            {
                return buffer[0] == 10;
            }
        }
        catch
        {
            // Ignore errors (process might be closing, access denied, etc.)
        }
        return false;
    }
}
