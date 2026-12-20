using System;
using System.Windows.Forms;

namespace FinanceManager
{
    /// <summary>
    /// 应用程序入口类。
    /// 包含初始化 Windows 窗体应用程序的逻辑。
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// 主入口点。
        /// </summary>
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var database = new FinanceDatabase();
            database.InitializeDatabase();

            using (var loginForm = new LoginForm(database))
            {
                if (loginForm.ShowDialog() == DialogResult.OK)
                {
                    Application.Run(new MainForm(loginForm.AuthenticatedUserName));
                }
            }
        }
    }
}
