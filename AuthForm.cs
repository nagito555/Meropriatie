using System;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace Vulpes0
{
    public partial class AuthForm : Form
    {
        private TextBox txtLogin;
        private TextBox txtPassword;
        private TextBox txtRegLogin;
        private TextBox txtRegPassword;
        private TextBox txtRegPassword2;
        private TextBox txtSurname;
        private TextBox txtName;
        private TextBox txtPhone;
        private TextBox txtEmail;
        private TabControl tabs;

        public AuthForm()
        {
            InitializeComponent();
            BuildInterface();
            if (!HasAnyUsers())
            {
                MessageBox.Show("Это первый запуск. Сначала создайте учётную запись администратора.",
                    "Первый запуск", MessageBoxButtons.OK, MessageBoxIcon.Information);
                using (AdminSetupForm setup = new AdminSetupForm())
                {
                    if (setup.ShowDialog(this) != DialogResult.OK)
                        BeginInvoke(new Action(Close));
                }
            }
        }

        private void BuildInterface()
        {
            Text = "Сервис организации мероприятий — вход";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ClientSize = new Size(480, 470);
            BackColor = Color.FromArgb(245, 247, 250);

            Label title = new Label
            {
                Text = "СЕРВИС ОРГАНИЗАЦИИ МЕРОПРИЯТИЙ",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 55, 80),
                AutoSize = false, TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top, Height = 65
            };
            tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9) };
            TabPage loginPage = new TabPage("Вход");
            TabPage registerPage = new TabPage("Регистрация клиента");
            tabs.TabPages.Add(loginPage);
            tabs.TabPages.Add(registerPage);

            TableLayoutPanel loginPanel = CreatePanel();
            txtLogin = AddTextField(loginPanel, "Логин");
            txtPassword = AddTextField(loginPanel, "Пароль");
            txtPassword.UseSystemPasswordChar = true;
            Button loginButton = CreateButton("Войти");
            loginButton.Click += LoginClick;
            loginPanel.Controls.Add(loginButton);
            loginPage.Controls.Add(loginPanel);

            TableLayoutPanel registerPanel = CreatePanel();
            txtRegLogin = AddTextField(registerPanel, "Придумайте логин");
            txtRegPassword = AddTextField(registerPanel, "Пароль (минимум 8 символов)");
            txtRegPassword.UseSystemPasswordChar = true;
            txtRegPassword2 = AddTextField(registerPanel, "Повторите пароль");
            txtRegPassword2.UseSystemPasswordChar = true;
            txtSurname = AddTextField(registerPanel, "Фамилия");
            txtName = AddTextField(registerPanel, "Имя");
            txtPhone = AddTextField(registerPanel, "Телефон");
            txtEmail = AddTextField(registerPanel, "Электронная почта");
            Button registerButton = CreateButton("Зарегистрироваться");
            registerButton.Click += RegisterClick;
            registerPanel.Controls.Add(registerButton);
            registerPage.Controls.Add(registerPanel);

            Controls.Add(tabs);
            Controls.Add(title);
        }

        private TableLayoutPanel CreatePanel()
        {
            return new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(55, 18, 55, 18),
                ColumnCount = 1, AutoScroll = true
            };
        }

        private TextBox AddTextField(TableLayoutPanel panel, string placeholder)
        {
            TextBox box = new TextBox { Dock = DockStyle.Top, Font = new Font("Segoe UI", 10), Height = 30 };
            box.Tag = placeholder;
            box.Text = placeholder;
            box.ForeColor = Color.Gray;
            box.GotFocus += delegate
            {
                if (box.ForeColor == Color.Gray) { box.Text = ""; box.ForeColor = Color.Black; }
            };
            box.LostFocus += delegate
            {
                if (String.IsNullOrWhiteSpace(box.Text))
                { box.Text = placeholder; box.ForeColor = Color.Gray; }
            };
            panel.Controls.Add(box);
            panel.Controls.Add(new Label { Height = 8, Dock = DockStyle.Top });
            return box;
        }

        private Button CreateButton(string text)
        {
            return new Button
            {
                Text = text, Height = 38, Dock = DockStyle.Top,
                BackColor = Color.FromArgb(35, 105, 170), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
        }

        private static string Value(TextBox box)
        {
            return box.ForeColor == Color.Gray ? "" : box.Text.Trim();
        }

        private bool HasAnyUsers()
        {
            return Convert.ToInt32(Database.Scalar("SELECT COUNT(*) FROM [УчетныеЗаписи]")) > 0;
        }

        private void LoginClick(object sender, EventArgs e)
        {
            string login = Value(txtLogin);
            string password = Value(txtPassword);
            if (login.Length == 0 || password.Length == 0)
            {
                MessageBox.Show("Введите логин и пароль."); return;
            }

            try
            {
                DataTable data = Database.Query(
                    "SELECT U.[КодПользователя], U.[Логин], U.[ХэшПароля], U.[Соль], U.[КодКлиента], U.[Активен], R.[НазваниеРоли] " +
                    "FROM [УчетныеЗаписи] AS U INNER JOIN [Роли] AS R ON U.[КодРоли]=R.[КодРоли] WHERE U.[Логин]=?", login);

                if (data.Rows.Count == 0) { MessageBox.Show("Неверный логин или пароль."); return; }
                DataRow row = data.Rows[0];
                if (!Convert.ToBoolean(row["Активен"])) { MessageBox.Show("Учётная запись отключена."); return; }

                byte[] salt = Convert.FromBase64String(Convert.ToString(row["Соль"]));
                byte[] expected = Convert.FromBase64String(Convert.ToString(row["ХэшПароля"]));
                byte[] actual;
                using (Rfc2898DeriveBytes derive = new Rfc2898DeriveBytes(password, salt, 100000))
                    actual = derive.GetBytes(expected.Length);

                if (!FixedTimeEquals(expected, actual)) { MessageBox.Show("Неверный логин или пароль."); return; }

                UserSession.IdUser = Convert.ToInt32(row["КодПользователя"]);
                UserSession.Login = Convert.ToString(row["Логин"]);
                UserSession.Role = Convert.ToString(row["НазваниеРоли"]);
                UserSession.IdClient = row["КодКлиента"] == DBNull.Value ? 0 : Convert.ToInt32(row["КодКлиента"]);
                if (UserSession.IdClient > 0)
                {
                    object fio = Database.Scalar("SELECT [Фамилия] & ' ' & [Имя] FROM [Клиенты] WHERE [КодКлиента]=?", UserSession.IdClient);
                    UserSession.Fio = Convert.ToString(fio);
                }
                else UserSession.Fio = UserSession.Login;

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка входа:\n" + ex.Message, "Авторизация", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RegisterClick(object sender, EventArgs e)
        {
            string login = Value(txtRegLogin);
            string password = Value(txtRegPassword);
            if (password != Value(txtRegPassword2))
            { MessageBox.Show("Пароли не совпадают."); return; }
            if (login.Length < 3 || password.Length < 8 ||
                Value(txtSurname).Length == 0 || Value(txtName).Length == 0)
            { MessageBox.Show("Заполните ФИО, логин (от 3 символов) и пароль (от 8 символов)."); return; }

            try
            {
                if (Convert.ToInt32(Database.Scalar("SELECT COUNT(*) FROM [УчетныеЗаписи] WHERE [Логин]=?", login)) > 0)
                { MessageBox.Show("Такой логин уже существует."); return; }

                int roleId = Convert.ToInt32(Database.Scalar("SELECT [КодРоли] FROM [Роли] WHERE [НазваниеРоли]='Клиент'"));
                byte[] salt = new byte[16];
                using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
                byte[] hash;
                using (Rfc2898DeriveBytes derive = new Rfc2898DeriveBytes(password, salt, 100000))
                    hash = derive.GetBytes(32);

                using (OleDbConnection connection = Database.OpenConnection())
                using (OleDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        using (OleDbCommand client = new OleDbCommand(
                            "INSERT INTO [Клиенты] ([Фамилия],[Имя],[Телефон],[Почта]) VALUES (?,?,?,?)", connection, transaction))
                        {
                            client.Parameters.AddWithValue("@p1", Value(txtSurname));
                            client.Parameters.AddWithValue("@p2", Value(txtName));
                            client.Parameters.AddWithValue("@p3", Value(txtPhone));
                            client.Parameters.AddWithValue("@p4", Value(txtEmail));
                            client.ExecuteNonQuery();
                        }
                        int clientId;
                        using (OleDbCommand identity = new OleDbCommand("SELECT @@IDENTITY", connection, transaction))
                            clientId = Convert.ToInt32(identity.ExecuteScalar());

                        using (OleDbCommand account = new OleDbCommand(
                            "INSERT INTO [УчетныеЗаписи] ([Логин],[ХэшПароля],[Соль],[КодРоли],[КодКлиента],[Активен]) VALUES (?,?,?,?,?,?)",
                            connection, transaction))
                        {
                            account.Parameters.AddWithValue("@p1", login);
                            account.Parameters.AddWithValue("@p2", Convert.ToBase64String(hash));
                            account.Parameters.AddWithValue("@p3", Convert.ToBase64String(salt));
                            account.Parameters.AddWithValue("@p4", roleId);
                            account.Parameters.AddWithValue("@p5", clientId);
                            account.Parameters.AddWithValue("@p6", true);
                            account.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch { transaction.Rollback(); throw; }
                }

                MessageBox.Show("Регистрация завершена. Теперь войдите в систему.");
                tabs.SelectedIndex = 0;
                txtLogin.Text = login; txtLogin.ForeColor = Color.Black;
                txtPassword.Text = ""; txtPassword.ForeColor = Color.Black;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось зарегистрироваться:\n" + ex.Message, "Регистрация", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }

    internal sealed class AdminSetupForm : Form
    {
        private TextBox login = new TextBox();
        private TextBox password = new TextBox();

        public AdminSetupForm()
        {
            Text = "Создание администратора"; StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
            ClientSize = new Size(350, 190);
            Label info = new Label { Text = "Создайте первую учётную запись администратора", Dock = DockStyle.Top, Height = 40 };
            login = new TextBox { Dock = DockStyle.Top };
            password = new TextBox { UseSystemPasswordChar = true, Dock = DockStyle.Top };
            Button create = new Button { Text = "Создать администратора", Dock = DockStyle.Bottom, Height = 38 };
            create.Click += CreateClick;
            Controls.Add(password); Controls.Add(login); Controls.Add(info); Controls.Add(create);
        }

        private void CreateClick(object sender, EventArgs e)
        {
            if (login.Text.Trim().Length < 3 || password.Text.Length < 8)
            { MessageBox.Show("Логин должен быть от 3 символов, пароль — от 8."); return; }
            try
            {
                byte[] salt = new byte[16];
                using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
                byte[] hash;
                using (Rfc2898DeriveBytes derive = new Rfc2898DeriveBytes(password.Text, salt, 100000))
                    hash = derive.GetBytes(32);
                int roleId = Convert.ToInt32(Database.Scalar("SELECT [КодРоли] FROM [Роли] WHERE [НазваниеРоли]='Администратор'"));
                Database.Execute("INSERT INTO [УчетныеЗаписи] ([Логин],[ХэшПароля],[Соль],[КодРоли],[КодКлиента],[Активен]) VALUES (?,?,?,?,?,?)",
                    login.Text.Trim(), Convert.ToBase64String(hash), Convert.ToBase64String(salt), roleId, DBNull.Value, true);
                MessageBox.Show("Администратор создан. Теперь войдите.");
                DialogResult = DialogResult.OK; Close();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка создания администратора"); }
        }
    }
}
