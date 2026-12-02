using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AUSTFlow
{
    internal static class Program
    {
        private const string MutexName = @"Local\AUSTFlow_SingleInstance_v2_Mutex";
        private static readonly IntPtr HWND_BROADCAST = (IntPtr)0xffff;
        public static readonly int ShowWindowMessage = RegisterWindowMessage("AUSTFlow_ShowMainWindow_Msg");

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int RegisterWindowMessage(string message);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wparam, IntPtr lparam);

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    PostMessage(HWND_BROADCAST, ShowWindowMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                bool startInBackground = false;
                if (args != null)
                {
                    foreach (string arg in args)
                    {
                        if (string.Equals(arg, "--background", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(arg, "/background", StringComparison.OrdinalIgnoreCase))
                        {
                            startInBackground = true;
                            break;
                        }
                    }
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(startInBackground));
            }
        }
    }
}
