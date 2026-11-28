using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length > 0 && string.Equals(args[0], "--selftest", StringComparison.OrdinalIgnoreCase))
            {
                string path = args.Length > 1
                    ? args[1]
                    : Path.Combine(Path.GetTempPath(), "monitor-ventoinhas-selftest.txt");
                Environment.ExitCode = SelfTest.Run(path);
                return;
            }

            if (args.Length > 0 && string.Equals(args[0], "--test", StringComparison.OrdinalIgnoreCase))
            {
                string outPath = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "monitor-ventoinhas-tests.txt");
                try
                {
                    using (StreamWriter sw = new StreamWriter(outPath, false, Encoding.UTF8))
                    {
                        Console.SetOut(sw);
                        Console.SetError(sw);
                        Environment.ExitCode = TestRunner.Run();
                        sw.Flush();
                    }
                }
                catch { Environment.ExitCode = 1; }
                return;
            }

            // Sem administrador o programa abre em modo somente leitura, com aviso no cabecalho.
            // O usuario pode elevar quando quiser pelo link vermelho na janela principal.
            bool admin = IsAdmin();

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                ReportFatal(e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                ReportFatal(e.ExceptionObject as Exception);
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(admin));
        }

        internal static bool IsAdmin()
        {
            try
            {
                System.Security.Principal.WindowsPrincipal p =
                    new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent());
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        /// <summary>Abre uma nova copia pedindo elevacao ao Windows (UAC).</summary>
        internal static void RestartAsAdmin(string[] args)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.Arguments = args == null ? "" : string.Join(" ", args);
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                System.Diagnostics.Process.Start(psi);
            }
            catch { }
        }

        /// <summary>Registra falhas recuperaveis sem interromper o programa.</summary>
        internal static void LogError(Exception ex)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MonitorVentoinhas");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "erros.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine,
                    Encoding.UTF8);
            }
            catch { }
            try { AppLog.Error("Program", ex); } catch { }
        }

        private static void ReportFatal(Exception ex)
        {
            string text = ex == null ? "Erro desconhecido." : ex.ToString();
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MonitorVentoinhas");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "erros.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text + Environment.NewLine,
                    Encoding.UTF8);
            }
            catch { }

            MessageBox.Show("Ocorreu um erro no Monitor de Ventoinhas:\n\n" + text,
                "Monitor de Ventoinhas", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
