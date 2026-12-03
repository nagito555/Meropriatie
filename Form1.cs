using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Vulpes0
{
    public partial class Form1 : Form
    {
        private DataGridView grid;
        private ComboBox section;
        private TextBox search;
        private Label status;
        private Button addButton;
        private Button deleteButton;
        private Button editButton;
        private Button bookButton;
        private Button approveButton;
        private Button usersButton;

        internal sealed class TableInfo
        {
            public string Caption;
            public string Table;
            public string Key;
            public string[] Fields;
            public TableInfo(string caption, string table, string key, params string[] fields)
            { Caption = caption; Table = table; Key = key; Fields = fields; }
        }

        private readonly Dictionary<string, TableInfo> tables = new Dictionary<string, TableInfo>
        {
            { "Клиенты", new TableInfo("Клиенты","Клиенты","КодКлиента","Фамилия","Имя","Телефон","Почта") },
            { "Мероприятия", new TableInfo("Мероприятия","Мероприятия","КодМероприятия","Название","КоличествоKюдей","Дата начала","ОбщаяСтоимость","КодКлиента","КодТипа","КодСотрудника") },
            { "Сотрудники", new TableInfo("Сотрудники","Сотрудники","КодСотрудника","Фамилия","Имя","Должность","Телефон") },
            { "Типы мероприятий", new TableInfo("Типы мероприятий","ТипыМероприятий","КодТипа","НазваниеТипа","Описание") },
            { "Услуги", new TableInfo("Услуги","Услуги","КодУслуги","НазваниеУслуги","Цена","Описание") },
            { "Услуги мероприятий", new TableInfo("Услуги мероприятий","УслугиМероприятий","КодЗаписи","КодМероприятия","КодУслуги","Количество") }
        };
        
        public Form1()
        {
            InitializeComponent();
            BuildInterface();
            LoadSections();
            LoadCurrent();
        }

        private void BuildInterface()
        {
            Text = "Сервис организации мероприятий — " + UserSession.Fio + " (" + UserSession.Role + ")";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = Color.FromArgb(245, 247, 250);

            Panel header = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Color.FromArgb(34, 57, 82) };
            Label title = new Label
            {
                Text = "СЕРВИС ОРГАНИЗАЦИИ МЕРОПРИЯТИЙ",
                ForeColor = Color.White, Font = new Font("Segoe UI", 16, FontStyle.Bold),
                AutoSize = true, Location = new Point(20, 10)
            };
            Label subtitle = new Label
            {
                Text = "Пользователь: " + UserSession.Fio + "   |   Роль: " + UserSession.Role,
                ForeColor = Color.FromArgb(220, 230, 240), AutoSize = true,
                Location = new Point(22, 43)
            };
            header.Controls.Add(title); header.Controls.Add(subtitle);

            FlowLayoutPanel toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, Height = 55, Padding = new Padding(10, 8, 8, 4),
                BackColor = Color.White, WrapContents = false, AutoScroll = true
            };
            section = new ComboBox { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9) };
            section.SelectedIndexChanged += delegate { LoadCurrent(); };
            search = new TextBox { Width = 230, Font = new Font("Segoe UI", 9) };
            search.TextChanged += delegate { ApplySearch(); };
            addButton = MakeButton("Добавить");
            editButton = MakeButton("Изменить");
            deleteButton = MakeButton("Удалить");
            bookButton = MakeButton("Записаться");
            approveButton = MakeButton("Обработать заявку");
            usersButton = MakeButton("Пользователи");
            Button refresh = MakeButton("Обновить");
            Button logout = MakeButton("Выйти");

            addButton.Click += AddClick;
            editButton.Click += EditClick;
            deleteButton.Click += DeleteClick;
            bookButton.Click += BookClick;
            approveButton.Click += ApproveClick;
            usersButton.Click += UsersClick;
            refresh.Click += delegate { LoadCurrent(); };
            logout.Click += delegate { Close(); };

            toolbar.Controls.Add(section);
            toolbar.Controls.Add(search);
            toolbar.Controls.Add(refresh);
            toolbar.Controls.Add(addButton);
            toolbar.Controls.Add(editButton);
            toolbar.Controls.Add(deleteButton);
            toolbar.Controls.Add(bookButton);
            toolbar.Controls.Add(approveButton);
            toolbar.Controls.Add(usersButton);
            toolbar.Controls.Add(logout);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
                RowHeadersVisible = false, Font = new Font("Segoe UI", 9),
                AutoGenerateColumns = true
            };
            status = new Label { Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(10, 5, 0, 0), BackColor = Color.White, ForeColor = Color.DimGray };

            Controls.Add(grid);
            Controls.Add(status);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private Button MakeButton(string text)
        {
            return new Button
            {
                Text = text, AutoSize = true, Height = 32, Margin = new Padding(4, 2, 4, 2),
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(232, 239, 246),
                ForeColor = Color.FromArgb(35, 60, 85), Font = new Font("Segoe UI", 9)
            };
        }

        private void LoadSections()
        {
            section.Items.Clear();
            if (UserSession.Role == "Клиент")
            {
                section.Items.Add("Мероприятия");
                section.Items.Add("Мои заявки");
                bookButton.Visible = true;
            }
            else
            {
                foreach (string key in tables.Keys) section.Items.Add(key);
                section.Items.Add("Заявки клиентов");
                if (UserSession.Role == "Администратор") section.Items.Add("Пользователи");
                bookButton.Visible = false;
            }
            section.SelectedIndex = 0;
            UpdateButtons();
        }

        private string CurrentSection { get { return Convert.ToString(section.SelectedItem) ?? "Мероприятия"; } }

        private void UpdateButtons()
        {
            string current = CurrentSection;
            bool admin = UserSession.Role == "Администратор";
            bool manager = UserSession.Role == "Менеджер";
            bool client = UserSession.Role == "Клиент";

            addButton.Visible = admin || (manager && current == "Мероприятия");
            editButton.Visible = admin;
            deleteButton.Visible = admin;
            bookButton.Visible = client && current == "Мероприятия";
            approveButton.Visible = (admin || manager) && current == "Заявки клиентов";
            usersButton.Visible = admin;
        }

        private void LoadCurrent()
        {
            if (grid == null || section == null || section.SelectedItem == null) return;
            string current = CurrentSection;
            try
            {
                DataTable data;
                if (current == "Мои заявки")
                {
                    data = Database.Query(
                        "SELECT M.[КодМероприятия], M.[Название], M.[Дата начала], Z.[ДатаЗаписи], Z.[Статус] " +
                        "FROM [ЗаписиНаМероприятия] AS Z INNER JOIN [Мероприятия] AS M ON Z.[КодМероприятия]=M.[КодМероприятия] " +
                        "WHERE Z.[КодКлиента]=?", UserSession.IdClient);
                }
                else if (current == "Заявки клиентов")
                {
                    data = Database.Query(
                        "SELECT Z.[КодЗаписи], C.[Фамилия] & ' ' & C.[Имя] AS [Клиент], M.[Название] AS [Мероприятие], " +
                        "Z.[ДатаЗаписи], Z.[Статус] FROM ([ЗаписиНаМероприятия] AS Z " +
                        "INNER JOIN [Клиенты] AS C ON Z.[КодКлиента]=C.[КодКлиента]) " +
                        "INNER JOIN [Мероприятия] AS M ON Z.[КодМероприятия]=M.[КодМероприятия]");
                }
                else if (current == "Пользователи")
                {
                    data = Database.Query(
                        "SELECT U.[КодПользователя], U.[Логин], R.[НазваниеРоли] AS [Роль], U.[Активен] " +
                        "FROM [УчетныеЗаписи] AS U INNER JOIN [Роли] AS R ON U.[КодРоли]=R.[КодРоли]");
                }
                else
                {
                    TableInfo info = tables[current];
                    data = Database.Query("SELECT * FROM [" + info.Table + "]");
                }
                grid.DataSource = data;
                ApplySearch();
                UpdateButtons();
                status.Text = "Раздел: " + current + "    |    Записей: " + grid.Rows.Count + "    |    " + UserSession.Role;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить раздел «" + current + "».\n" + ex.Message,
                    "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplySearch()
        {
            if (grid == null) return;
            DataTable table = grid.DataSource as DataTable;
            if (table == null && grid.DataSource is DataView)
                table = ((DataView)grid.DataSource).Table;
            if (table == null) return;
            string term = search == null ? "" : search.Text.Trim();
            if (term.Length == 0) { table.DefaultView.RowFilter = ""; return; }
            string safe = term.Replace("'", "''").Replace("[", "").Replace("]", "");
            var filters = table.Columns.Cast<DataColumn>()
                .Where(c => c.DataType == typeof(string) || c.DataType == typeof(int) || c.DataType == typeof(decimal) || c.DataType == typeof(DateTime))
                .Select(c => "Convert([" + c.ColumnName + "], 'System.String') LIKE '%" + safe + "%'");
            table.DefaultView.RowFilter = String.Join(" OR ", filters);
            grid.DataSource = table.DefaultView;
        }

        private void AddClick(object sender, EventArgs e)
        {
            string current = CurrentSection;
            if (current == "Пользователи") { ManageUsers(); return; }
            if (current == "Заявки клиентов") return;
            if (!tables.ContainsKey(current)) return;
            using (RecordForm form = new RecordForm(tables[current], null))
            {
                if (form.ShowDialog(this) == DialogResult.OK) LoadCurrent();
            }
        }

        private void EditClick(object sender, EventArgs e)
        {
            if (UserSession.Role != "Администратор" || grid.CurrentRow == null) return;
            string current = CurrentSection;
            if (!tables.ContainsKey(current)) return;
            TableInfo info = tables[current];
            object id = grid.CurrentRow.Cells[info.Key].Value;
            DataTable record = Database.Query("SELECT * FROM [" + info.Table + "] WHERE [" + info.Key + "]=?", id);
            if (record.Rows.Count == 0) return;
            using (RecordForm form = new RecordForm(info, record.Rows[0]))
            {
                if (form.ShowDialog(this) == DialogResult.OK) LoadCurrent();
            }
        }

        private void DeleteClick(object sender, EventArgs e)
        {
            if (UserSession.Role != "Администратор" || grid.CurrentRow == null) return;
            string current = CurrentSection;
            if (!tables.ContainsKey(current)) return;
            TableInfo info = tables[current];
            object id = grid.CurrentRow.Cells[info.Key].Value;
            if (MessageBox.Show("Удалить выбранную запись?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                Database.Execute("DELETE FROM [" + info.Table + "] WHERE [" + info.Key + "]=?", id);
                LoadCurrent();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Запись не удалена. Возможно, на неё ссылаются другие записи.\n" + ex.Message);
            }
        }


        private void BookClick(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null ||
                !grid.Columns.Contains("КодМероприятия"))
            {
                MessageBox.Show("Сначала выберите мероприятие.");
                return;
            }

            if (UserSession.IdClient <= 0)
            {
                MessageBox.Show(
                    "Ваш аккаунт не связан с записью клиента. Обратитесь к администратору.");
                return;
            }

            try
            {
                int eventId = Convert.ToInt32(
                    grid.CurrentRow.Cells["КодМероприятия"].Value);

                using (var connection = Database.OpenConnection())
                {
                    
                    using (var check = new System.Data.OleDb.OleDbCommand(
                        "SELECT COUNT(*) FROM [ЗаписиНаМероприятия] " +
                        "WHERE [КодКлиента]=? AND [КодМероприятия]=?",
                        connection))
                    {
                        check.Parameters.Add(
                            "@client", System.Data.OleDb.OleDbType.Integer).Value =
                            UserSession.IdClient;

                        check.Parameters.Add(
                            "@event", System.Data.OleDb.OleDbType.Integer).Value =
                            eventId;

                        int count = Convert.ToInt32(check.ExecuteScalar());

                        if (count > 0)
                        {
                            MessageBox.Show(
                                "Вы уже записаны на это мероприятие.");
                            return;
                        }
                    }

                    
                    using (var insert = new System.Data.OleDb.OleDbCommand(
                        "INSERT INTO [ЗаписиНаМероприятия] " +
                        "([КодКлиента],[КодМероприятия],[ДатаЗаписи],[Статус]) " +
                        "VALUES (?,?,?,?)",
                        connection))
                    {
                        insert.Parameters.Add(
                            "@client", System.Data.OleDb.OleDbType.Integer).Value =
                            UserSession.IdClient;

                        insert.Parameters.Add(
                            "@event", System.Data.OleDb.OleDbType.Integer).Value =
                            eventId;

                        insert.Parameters.Add(
                            "@date", System.Data.OleDb.OleDbType.Date).Value =
                            DateTime.Now;

                        insert.Parameters.Add(
                            "@status", System.Data.OleDb.OleDbType.VarWChar, 50).Value =
                            "Новая";

                        insert.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(
                    "Заявка успешно отправлена! Ожидайте подтверждения менеджера.");

                LoadCurrent();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось записаться:\n" + ex.Message,
                    "Ошибка записи",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        private void ApproveClick(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null || !grid.Columns.Contains("КодЗаписи")) return;
            object id = grid.CurrentRow.Cells["КодЗаписи"].Value;
            string[] choices = { "Подтверждена", "Отклонена" };
            using (ChoiceForm choice = new ChoiceForm("Выберите решение по заявке", choices))
            {
                if (choice.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Database.Execute("UPDATE [ЗаписиНаМероприятия] SET [Статус]=? WHERE [КодЗаписи]=?", choice.SelectedValue, id);
                    LoadCurrent();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
        }

        private void UsersClick(object sender, EventArgs e) { ManageUsers(); }

        private void ManageUsers()
        {
            using (UsersForm form = new UsersForm())
                if (form.ShowDialog(this) == DialogResult.OK) LoadCurrent();
        }
    }

    internal sealed class RecordForm : Form
    {
        private readonly Dictionary<string, TextBox> inputs = new Dictionary<string, TextBox>();
        private readonly object recordId;
        private readonly bool editing;

        public RecordForm(Form1.TableInfo t, DataRow row)
        {
            string caption = t.Caption;
            string table = t.Table;
            string key = t.Key;
            string[] fields = t.Fields;
            recordId = row == null ? null : row[key];
            editing = row != null;
            Text = (editing ? "Изменение: " : "Добавление: ") + caption;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(500, Math.Min(650, 120 + fields.Length * 48));
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;

            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18),
                ColumnCount = 2
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            int rowIndex = 0;
            foreach (string field in fields)
            {
                if (field == key) continue;
                Label label = new Label { Text = field, AutoSize = true, Anchor = AnchorStyles.Left };
                TextBox input = new TextBox { Dock = DockStyle.Fill };
                if (row != null && row[field] != DBNull.Value) input.Text = Convert.ToString(row[field]);
                inputs[field] = input;
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
                panel.Controls.Add(label, 0, rowIndex);
                panel.Controls.Add(input, 1, rowIndex++);
            }
            Button save = new Button { Text = "Сохранить", Dock = DockStyle.Fill, Height = 36 };
            save.Click += delegate { Save(table, key); };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            panel.Controls.Add(save, 1, rowIndex);
            Controls.Add(panel);
        }

        private void Save(string table, string key)
        {
            try
            {
                List<string> columns = new List<string>();
                List<string> marks = new List<string>();
                List<object> values = new List<object>();
                foreach (KeyValuePair<string, TextBox> pair in inputs)
                {
                    columns.Add("[" + pair.Key + "]");
                    marks.Add("?");
                    values.Add(ParseValue(pair.Key, pair.Value.Text));
                }
                if (editing)
                {
                    List<string> sets = columns.Select(c => c + "=?").ToList();
                    values.Add(recordId);
                    Database.Execute("UPDATE [" + table + "] SET " + String.Join(",", sets) + " WHERE [" + key + "]=?", values.ToArray());
                }
                else
                {
                    Database.Execute("INSERT INTO [" + table + "] (" + String.Join(",", columns) + ") VALUES (" + String.Join(",", marks) + ")", values.ToArray());
                }
                DialogResult = DialogResult.OK; Close();
            }
            catch (Exception ex) { MessageBox.Show("Не удалось сохранить запись.\n" + ex.Message, "Ошибка"); }
        }

        private object ParseValue(string field, string text)
        {
            if (String.IsNullOrWhiteSpace(text)) return DBNull.Value;
            if (field == "КоличествоKюдей" || field.StartsWith("Код") || field == "Количество")
                return Convert.ToInt32(text);
            if (field == "Цена" || field == "ОбщаяСтоимость")
                return Convert.ToDecimal(text);
            if (field == "Дата начала")
                return DateTime.Parse(text);
            return text.Trim();
        }
    }

    internal sealed class ChoiceForm : Form
    {
        public string SelectedValue { get { return Convert.ToString(combo.SelectedItem); } }
        private ComboBox combo;
        public ChoiceForm(string title, string[] choices)
        {
            Text = title; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(300, 125);
            combo = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
            combo.Items.AddRange(choices); combo.SelectedIndex = 0;
            Button ok = new Button { Text = "Применить", Dock = DockStyle.Bottom, Height = 34 };
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(combo); Controls.Add(ok);
        }
    }

    internal sealed class UsersForm : Form
    {
        private DataGridView grid;
        private ComboBox role;
        public UsersForm()
        {
            Text = "Управление пользователями"; StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 430);
            grid = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            FlowLayoutPanel top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
            Button create = new Button { Text = "Создать пользователя" };
            Button change = new Button { Text = "Назначить роль" };
            Button toggle = new Button { Text = "Вкл./выкл." };
            role = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            role.Items.AddRange(new object[] { "Администратор", "Менеджер", "Клиент" });
            role.SelectedIndex = 2;
            create.Click += CreateUser;
            change.Click += ChangeRole;
            toggle.Click += ToggleUser;
            top.Controls.Add(create); top.Controls.Add(role); top.Controls.Add(change); top.Controls.Add(toggle);
            Controls.Add(grid); Controls.Add(top);
            LoadUsers();
        }

        private void LoadUsers()
        {
            grid.DataSource = Database.Query(
                "SELECT U.[КодПользователя], U.[Логин], R.[НазваниеРоли] AS [Роль], U.[Активен] " +
                "FROM [УчетныеЗаписи] AS U INNER JOIN [Роли] AS R ON U.[КодРоли]=R.[КодРоли]");
        }

        private void CreateUser(object sender, EventArgs e)
        {
            using (CreateUserForm form = new CreateUserForm())
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (Convert.ToInt32(Database.Scalar("SELECT COUNT(*) FROM [УчетныеЗаписи] WHERE [Логин]=?", form.LoginValue)) > 0)
                    { MessageBox.Show("Такой логин уже существует."); return; }
                    byte[] salt = new byte[16];
                    using (System.Security.Cryptography.RandomNumberGenerator rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(salt);
                    byte[] hash;
                    using (System.Security.Cryptography.Rfc2898DeriveBytes derive =
                        new System.Security.Cryptography.Rfc2898DeriveBytes(form.PasswordValue, salt, 100000))
                        hash = derive.GetBytes(32);
                    int roleId = Convert.ToInt32(Database.Scalar("SELECT [КодРоли] FROM [Роли] WHERE [НазваниеРоли]=?", form.RoleValue));
                    Database.Execute("INSERT INTO [УчетныеЗаписи] ([Логин],[ХэшПароля],[Соль],[КодРоли],[КодКлиента],[Активен]) VALUES (?,?,?,?,?,?)",
                        form.LoginValue, Convert.ToBase64String(hash), Convert.ToBase64String(salt), roleId, DBNull.Value, true);
                    LoadUsers();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка создания пользователя"); }
            }
        }

        private void ChangeRole(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null) return;
            try
            {
                int roleId = Convert.ToInt32(Database.Scalar("SELECT [КодРоли] FROM [Роли] WHERE [НазваниеРоли]=?", role.SelectedItem.ToString()));
                int id = Convert.ToInt32(grid.CurrentRow.Cells["КодПользователя"].Value);
                if (id == UserSession.IdUser && role.SelectedItem.ToString() != "Администратор")
                { MessageBox.Show("Нельзя снять роль администратора с текущей учётной записи."); return; }
                Database.Execute("UPDATE [УчетныеЗаписи] SET [КодРоли]=? WHERE [КодПользователя]=?", roleId, id);
                LoadUsers();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void ToggleUser(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null) return;
            int id = Convert.ToInt32(grid.CurrentRow.Cells["КодПользователя"].Value);
            if (id == UserSession.IdUser) { MessageBox.Show("Нельзя отключить текущую учётную запись."); return; }
            bool active = Convert.ToBoolean(grid.CurrentRow.Cells["Активен"].Value);
            Database.Execute("UPDATE [УчетныеЗаписи] SET [Активен]=? WHERE [КодПользователя]=?", !active, id);
            LoadUsers();
        }
    }

    internal sealed class CreateUserForm : Form
    {
        private TextBox login = new TextBox();
        private TextBox password = new TextBox();
        private ComboBox role = new ComboBox();
        public string LoginValue { get { return login.Text.Trim(); } }
        public string PasswordValue { get { return password.Text; } }
        public string RoleValue { get { return Convert.ToString(role.SelectedItem); } }

        public CreateUserForm()
        {
            Text = "Новая учётная запись"; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(330, 210);
            login = new TextBox { Dock = DockStyle.Top };
            password = new TextBox { UseSystemPasswordChar = true, Dock = DockStyle.Top };
            role = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
            role.Items.AddRange(new object[] { "Администратор", "Менеджер" }); role.SelectedIndex = 0;
            Button save = new Button { Text = "Создать", Dock = DockStyle.Bottom, Height = 36 };
            save.Click += delegate
            {
                if (LoginValue.Length < 3 || PasswordValue.Length < 8) { MessageBox.Show("Логин от 3 символов, пароль от 8."); return; }
                DialogResult = DialogResult.OK; Close();
            };
            Controls.Add(save); Controls.Add(role); Controls.Add(password); Controls.Add(login);
        }
    }
}
