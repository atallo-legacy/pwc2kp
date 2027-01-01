using System;
using System.Globalization;
using System.Windows.Forms;

namespace FullExportPwc
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // The program is in English, so the error messages of .NET must be too
            CultureInfo english = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = english;
            CultureInfo.DefaultThreadCurrentUICulture = english;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
