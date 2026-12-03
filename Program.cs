using System;
using System.Windows.Forms;

namespace Vulpes0
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            string databasePath = System.IO.Path.Combine(Application.StartupPath, "СервисМероприятий.accdb");
            AppDomain.CurrentDomain.SetData("DataDirectory", Application.StartupPath);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                Database.Initialize();
                using (AuthForm auth = new AuthForm())
                {
                    if (auth.ShowDialog() == DialogResult.OK)
                        Application.Run(new Form1());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось запустить приложение.\n\n" + ex.Message +
                    "\n\nПроверьте файл СервисМероприятий.accdb и наличие Microsoft Access Database Engine (ACE).",
                    "Ошибка запуска", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    public static class UserSession
    {
        public static int IdUser { get; set; }
        public static int IdClient { get; set; }
        public static string Login { get; set; } = "";
        public static string Role { get; set; } = "";
        public static string Fio { get; set; } = "";
    }
}
