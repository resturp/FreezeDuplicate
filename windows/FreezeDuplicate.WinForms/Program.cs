using System;
using System.Windows.Forms;

namespace FreezeDuplicate.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var app = new TrayApplicationContext();
        Application.Run(app);
    }
}

