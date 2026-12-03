using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;

namespace Vulpes0
{
    public static class Database
    {
        private static string DatabasePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "СервисМероприятий.accdb"); }
        }

        private static string ConnectionString
        {
            get { return "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + DatabasePath + ";Persist Security Info=False;"; }
        }

        public static OleDbConnection OpenConnection()
        {
            if (!File.Exists(DatabasePath))
                throw new FileNotFoundException("Не найден файл базы данных:\n" + DatabasePath);
            OleDbConnection connection = new OleDbConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        public static void Initialize()
        {
            using (OleDbConnection connection = OpenConnection())
            {
                EnsureTable(connection, "Роли",
                    "CREATE TABLE [Роли] ([КодРоли] COUNTER CONSTRAINT [PK_Роли] PRIMARY KEY, [НазваниеРоли] TEXT(50) NOT NULL)");
                EnsureTable(connection, "УчетныеЗаписи",
                    "CREATE TABLE [УчетныеЗаписи] ([КодПользователя] COUNTER CONSTRAINT [PK_УчетныеЗаписи] PRIMARY KEY, [Логин] TEXT(100) NOT NULL, [ХэшПароля] TEXT(255) NOT NULL, [Соль] TEXT(100) NOT NULL, [КодРоли] LONG NOT NULL, [КодКлиента] LONG, [Активен] YESNO)");
                EnsureTable(connection, "ЗаписиНаМероприятия",
                    "CREATE TABLE [ЗаписиНаМероприятия] ([КодЗаписи] COUNTER CONSTRAINT [PK_ЗаписиНаМероприятия] PRIMARY KEY, [КодКлиента] LONG NOT NULL, [КодМероприятия] LONG NOT NULL, [ДатаЗаписи] DATETIME, [Статус] TEXT(50))");

                SeedRole(connection, "Администратор");
                SeedRole(connection, "Менеджер");
                SeedRole(connection, "Клиент");
            }
        }

        private static bool TableExists(OleDbConnection connection, string tableName)
        {
            DataTable schema = connection.GetSchema("Tables");
            foreach (DataRow row in schema.Rows)
                if (String.Equals(Convert.ToString(row["TABLE_NAME"]), tableName, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static void EnsureTable(OleDbConnection connection, string tableName, string sql)
        {
            if (!TableExists(connection, tableName))
            {
                using (OleDbCommand command = new OleDbCommand(sql, connection))
                    command.ExecuteNonQuery();
            }
        }

        private static void SeedRole(OleDbConnection connection, string role)
        {
            using (OleDbCommand check = new OleDbCommand("SELECT COUNT(*) FROM [Роли] WHERE [НазваниеРоли]=?", connection))
            {
                check.Parameters.AddWithValue("@p1", role);
                if (Convert.ToInt32(check.ExecuteScalar()) > 0) return;
            }
            using (OleDbCommand insert = new OleDbCommand("INSERT INTO [Роли] ([НазваниеРоли]) VALUES (?)", connection))
            {
                insert.Parameters.AddWithValue("@p1", role);
                insert.ExecuteNonQuery();
            }
        }

        public static DataTable Query(string sql, params object[] parameters)
        {
            using (OleDbConnection connection = OpenConnection())
            using (OleDbCommand command = new OleDbCommand(sql, connection))
            {
                foreach (object value in parameters)
                    command.Parameters.AddWithValue("@p", value ?? DBNull.Value);
                using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
                {
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        public static int Execute(string sql, params object[] parameters)
        {
            using (OleDbConnection connection = OpenConnection())
            using (OleDbCommand command = new OleDbCommand(sql, connection))
            {
                foreach (object value in parameters)
                    command.Parameters.AddWithValue("@p", value ?? DBNull.Value);
                return command.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params object[] parameters)
        {
            using (OleDbConnection connection = OpenConnection())
            using (OleDbCommand command = new OleDbCommand(sql, connection))
            {
                foreach (object value in parameters)
                    command.Parameters.AddWithValue("@p", value ?? DBNull.Value);
                return command.ExecuteScalar();
            }
        }
    }
}
