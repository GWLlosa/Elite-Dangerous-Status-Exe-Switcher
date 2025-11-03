using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace StateStub.Core;

public static class StateRunner
{
    public static void Run(string name)
    {
        try
        {
            using var proc = Process.GetCurrentProcess();
            proc.PriorityClass = ProcessPriorityClass.BelowNormal;
        }
        catch { }

        var myName = name ?? "StateStub";
        try { Console.Title = myName; } catch { }
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {myName} online. Press Ctrl+C to exit.");

        Form? persistentForm = null;

        void ShowPersistentForegroundWindow()
        {
            var t = new Thread(() =>
            {
                var f = new Form();
                f.FormBorderStyle = FormBorderStyle.None;
                // Show in taskbar so Alt+Tab will list the window
                f.ShowInTaskbar = true;
                f.StartPosition = FormStartPosition.Manual;
                f.Size = new Size(24, 24);
                try
                {
                    var scr = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 800, 600);
                    f.Location = new Point(Math.Max(0, scr.Width - f.Width - 8), Math.Max(0, scr.Height - f.Height - 48));
                }
                catch { f.Location = new Point(0, 0); }
                f.TopMost = true;
                try { f.Text = myName; } catch { }
                f.Shown += (s, e) => { try { f.Activate(); } catch { } };

                persistentForm = f;
                Application.Run(f);
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
        }

        try { ShowPersistentForegroundWindow(); } catch { }

        var quit = new ManualResetEvent(false);
        Console.CancelKeyPress += (s, e) =>
        {
            e.Cancel = true;
            try
            {
                if (persistentForm is not null && !persistentForm.IsDisposed)
                {
                    persistentForm.Invoke((Action)(() => persistentForm.Close()));
                }
            }
            catch { }
            quit.Set();
        };

        quit.WaitOne();
    }
}
