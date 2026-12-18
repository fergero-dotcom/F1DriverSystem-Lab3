using System;
using System.Windows.Forms;
using F1DriverSystem.Core;
using Ninject;

namespace F1DriverSystem.WinFormsApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (IKernel kernel = new StandardKernel(new SimpleConfigModule()))
            {
                Application.Run(new MainForm(kernel.Get<ILogic>()));
            }
        }
    }
}
