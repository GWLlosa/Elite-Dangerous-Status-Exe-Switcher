using System.Diagnostics;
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

var quit = new ManualResetEvent(false);
Console.CancelKeyPress += (s, e) => { e.Cancel = true; quit.Set(); };
quit.WaitOne();
