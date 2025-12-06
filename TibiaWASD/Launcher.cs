using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TibiaWASD;

public static class Launcher
{
    private const string ConfigFileName = "tibia_path.txt";

    public static void EnsureTibiaRunning()
    {
        var existing = Process.GetProcessesByName("client").FirstOrDefault(p => p.MainWindowTitle.Contains("Tibia")) ??
                       Process.GetProcessesByName("Tibia").FirstOrDefault(p => p.MainWindowTitle.Contains("Tibia"));

        if (existing != null)
        {
            WindowHelper.AttachedProcessId = existing.Id;
            return;
        }

        string tibiaPath = GetTibiaPath();
        if (string.IsNullOrEmpty(tibiaPath) || !System.IO.File.Exists(tibiaPath))
        {
            var result = MessageBox.Show("Tibia executable not found. Would you like to locate it manually?", 
                "Tibia Not Found", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                
            if (result == DialogResult.Yes)
            {
                using (OpenFileDialog openFileDialog = new OpenFileDialog())
                {
                    openFileDialog.Filter = "Tibia Executable (Tibia.exe)|Tibia.exe|All files (*.*)|*.*";
                    openFileDialog.FilterIndex = 1;
                    openFileDialog.RestoreDirectory = true;

                    if (openFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        tibiaPath = openFileDialog.FileName;
                        System.IO.File.WriteAllText(ConfigFileName, tibiaPath);
                    }
                    else
                    {
                        return;
                    }
                }
            }
            else
            {
                return;
            }
        }

        try 
        {
            Process p = Process.Start(new ProcessStartInfo(tibiaPath) { WorkingDirectory = Path.GetDirectoryName(tibiaPath) })!;
            WindowHelper.AttachedProcessId = p.Id;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to launch Tibia: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        } 
    }

    private static string GetTibiaPath()
    {
        if (System.IO.File.Exists(ConfigFileName))
        {
            return System.IO.File.ReadAllText(ConfigFileName).Trim();
        }
        
        // Default common paths?
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string defaultPath = Path.Combine(localAppData, "Tibia", "packages", "Tibia", "bin", "Tibia.exe");
        if (System.IO.File.Exists(defaultPath)) return defaultPath;

        return string.Empty;
    }

    public static async Task CreateShortcut()
    {
        string currentExe = Environment.ProcessPath!;
        string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string shortcutPath = Path.Combine(desktopPath, "Tibia WASD.lnk");

        try
        {
            string script = $"-s \"$s=(New-Object -COM WScript.Shell).CreateShortcut('{shortcutPath}');$s.TargetPath='{currentExe}';$s.Description='Launch Tibia with WASD remapping';$s.Save()\"";

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = script,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var process = Process.Start(psi);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
            
            MessageBox.Show($"Shortcut created at:\n{shortcutPath}", "Shortcut Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
            
            // Also try to find Tibia path to save it if not already saved
            if (!System.IO.File.Exists(ConfigFileName))
            {
                var result = MessageBox.Show("Would you like to locate your Tibia.exe now to save it for future launches?", 
                    "Locate Tibia", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    
                if (result == DialogResult.Yes)
                {
                     using (OpenFileDialog openFileDialog = new OpenFileDialog())
                    {
                        openFileDialog.Filter = "Tibia Executable (Tibia.exe)|Tibia.exe|All files (*.*)|*.*";
                        openFileDialog.FilterIndex = 1;
                        openFileDialog.RestoreDirectory = true;

                        if (openFileDialog.ShowDialog() == DialogResult.OK)
                        {
                            System.IO.File.WriteAllText(ConfigFileName, openFileDialog.FileName);
                            MessageBox.Show("Tibia path saved.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to create shortcut: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
