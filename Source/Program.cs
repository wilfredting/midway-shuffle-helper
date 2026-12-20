using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle(ShuffleMemory.Program.Name)]
[assembly: AssemblyProduct(ShuffleMemory.Program.Product)]
[assembly: AssemblyDescription("Mystery Shuffle tracker for Dota 2 — Midway of Madness")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0-beta.5")]
[assembly: AssemblyFileVersion("1.0.0.5")]

namespace ShuffleMemory {
internal static class Program {
    internal const string Name = "Midway Shuffle Helper";
#if BETA4_UPDATE
    // Beta 4 rejects a replacement unless its Windows product matches the old name.
    internal const string Product = "Shuffle Memory";
#else
    internal const string Product = Name;
#endif
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    internal static void Initialize() {
        SetProcessDpiAwarenessContext(new IntPtr(-4)); // Per monitor v2
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
    }

    [STAThread] static int Main() {
        try {
            Initialize();
            string executable = Application.ExecutablePath;
            bool first, restart;
            // Share the single-instance lock with older versions of the overlay.
            using (var instance = new Mutex(true, @"Local\ShuffleMemory.2DC83CA2", out first)) {
                if (!first) {
                    MessageBox.Show(Name + " is already open. Look for it on the taskbar.", Name);
                    return 0;
                }
                using (var window = new Dashboard()) {
                    Application.Run(window);
                    restart = window.RestartRequested;
                }
                instance.ReleaseMutex();
            }
            if (restart) Process.Start(new ProcessStartInfo(executable) { UseShellExecute = false });
            return 0;
        } catch (Exception e) {
            MessageBox.Show(e.GetBaseException().Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
}
