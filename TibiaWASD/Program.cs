using System.Diagnostics;

namespace TibiaWASD;

class Program
{

    [STAThread]
    static async Task Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Contains("--create-shortcut"))
        {
            await Launcher.CreateShortcut();
            return;
        }
        
        Launcher.EnsureTibiaRunning();

        Application.Run(new MainForm());
    }

}
