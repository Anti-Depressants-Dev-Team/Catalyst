using System;
using Velopack;

namespace Catalyst;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack MUST be the very first thing to run
        VelopackApp.Build().Run();

        // Then start the WPF application normally
        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
