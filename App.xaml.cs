using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace VirtualDJPerformanceOptimizer
{
    public partial class App : System.Windows.Application
    {
        private Mutex? _singleInstanceMutex;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var enforcer = new AutoEnforceService();
            Localization.SetLanguage(enforcer.State.Language);

            // MODE 1: Silent desktop shortcut (--launch) -> opens VirtualDJ, enforces CPU/priority, and exits
            if (e.Args.Contains("--launch", StringComparer.OrdinalIgnoreCase))
            {
                if (Process.GetProcessesByName("virtualdj").Length == 0 && File.Exists(enforcer.State.VdjExePath))
                {
                    Process.Start(new ProcessStartInfo(enforcer.State.VdjExePath)
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetDirectoryName(enforcer.State.VdjExePath) ?? ""
                    });
                }

                for (int i = 0; i < 12; i++)
                {
                    await Task.Delay(800);
                    if (enforcer.ApplyToRunningInstances().ProcessCount > 0)
                        break;
                }

                enforcer.Dispose();
                Shutdown();
                return;
            }

            // Prevent launching multiple watcher instances
            _singleInstanceMutex = new Mutex(true, "VDJOptimizer_v1_0_Mutex", out bool createdNew);
            if (!createdNew)
            {
                System.Windows.MessageBox.Show(
                    Localization.T("AlreadyRunningMsg"),
                    Localization.T("AlreadyRunningTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                Shutdown();
                return;
            }

            bool startInTray = e.Args.Contains("--tray", StringComparer.OrdinalIgnoreCase);
            var mainWindow = new MainWindow(enforcer, startInTray);
            MainWindow = mainWindow;

            if (!startInTray)
            {
                mainWindow.Show();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _singleInstanceMutex?.Dispose();
            base.OnExit(e);
        }
    }
}
