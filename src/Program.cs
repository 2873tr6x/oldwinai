using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
using System.Net;
using System.Windows;
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("Checks")]

namespace OldWinAI
{

    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            ManagerUpdate.WaitForExit(args);
            using (var instance = new Mutex(true, @"Local\oldwinai", out var first))
            {
                if (!first) return;
                ServicePointManager.DefaultConnectionLimit = 12;
                var app = new Application();
                Settings config;
                try { config = Settings.Load(); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "oldwinai · settings.xml"); config = new Settings { AutoCheck = false }; }
                app.Run(new Dashboard(config));
            }
        }
    }



}
