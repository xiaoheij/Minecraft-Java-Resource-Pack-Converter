using System;
using System.IO;
using System.Windows.Forms;

namespace MCResourcePackConverter
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                LogException(e.Exception);
                MessageBox.Show(e.Exception.Message, "材质包版本转换器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                LogException(ex);
                MessageBox.Show(ex != null ? ex.Message : "发生未知错误。", "材质包版本转换器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            string initialPath = null;
            if (args != null && args.Length > 0)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (String.Equals(args[i], "--input", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        initialPath = args[i + 1];
                        break;
                    }
                    if (!args[i].StartsWith("--", StringComparison.Ordinal))
                    {
                        initialPath = args[i];
                        break;
                    }
                }
            }

            try
            {
                Application.Run(new MainForm(initialPath));
            }
            catch (Exception ex)
            {
                LogException(ex);
                MessageBox.Show(ex.ToString(), "材质包版本转换器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void LogException(Exception ex)
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, "converter-error.log");
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" +
                    (ex == null ? "unknown" : ex.ToString()) + "\n\n");
            }
            catch
            {
            }
        }
    }
}
