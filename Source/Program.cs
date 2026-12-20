using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Shuffle Memory")]
[assembly: AssemblyProduct("Shuffle Memory")]
[assembly: AssemblyDescription("Mystery Shuffle tracker for Dota 2 — Midway of Madness")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0-beta.4")]
[assembly: AssemblyFileVersion("1.0.0.4")]

namespace ShuffleMemory {
internal static class Program {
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
            using (var instance = new Mutex(true, @"Local\ShuffleMemory.2DC83CA2", out first)) {
                if (!first) {
                    MessageBox.Show("Shuffle Memory is already open. Look for it on the taskbar.", "Shuffle Memory");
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
            MessageBox.Show(e.GetBaseException().Message, "Shuffle Memory", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
}
