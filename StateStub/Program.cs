using System.Diagnostics;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using static System.Console;

try
{
    using var proc = Process.GetCurrentProcess();
    proc.PriorityClass = ProcessPriorityClass.BelowNormal;
}
catch { }



var myName = System.IO.Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "StateStub";
Title = myName;
WriteLine($"[{DateTime.Now:HH:mm:ss}] {myName} online. Press Ctrl+C to exit.");

// Show a persistent foreground window to help Stream Deck detect this process
// as the active application. The window will remain open for the life of the
// process and be closed when the process receives Ctrl+C. This is more
// reliable for profile switching than a very short transient flash.
Form? persistentForm = null;

void ShowPersistentForegroundWindow()
{
    var t = new Thread(() =>
    {
        var f = new Form();
        f.FormBorderStyle = FormBorderStyle.None;
    // Show in taskbar so the window appears in Alt+Tab and is considered a proper
    // application window by Windows (helps Stream Deck detect the foreground app).
    f.ShowInTaskbar = true;
    // Set a helpful window title (appears in Alt+Tab) based on the process name.
    try { f.Text = myName; } catch { }
        f.StartPosition = FormStartPosition.Manual;
        f.Size = new Size(24, 24);
        try
        {
            var scr = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 800, 600);
            f.Location = new Point(Math.Max(0, scr.Width - f.Width - 8), Math.Max(0, scr.Height - f.Height - 48));
        }
        catch { f.Location = new Point(0, 0); }
        f.TopMost = true;

        f.Shown += (s, e) => { try { f.Activate(); } catch { } };

        // Keep reference so the main thread can close it on exit.
        persistentForm = f;

        // Run a standard message loop for the form. This call blocks until the
        // form is closed (by invoking Close from another thread).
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
            // Close the form on its owning thread.
            persistentForm.Invoke((Action)(() => persistentForm.Close()));
        }
    }
    catch { }
    quit.Set();
};
quit.WaitOne();
