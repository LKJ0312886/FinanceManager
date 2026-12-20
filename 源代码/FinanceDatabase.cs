using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace FinanceManager
{
    /// <summary>
    /// 数据库操作类，负责 SQLite 文件创建、表结构初始化以及所有数据读写。
    /// </summary>
    public class FinanceDatabase
    {
        /// <summary>
        /// SQLite 数据库文件名，程序会在可执行文件目录下自动创建。
        /// </summary>
        private const string DatabaseFileName = "finance.db";

        /// <summary>
        /// 本系统用于标记示例数据的备注前缀，避免重复插入。
        /// </summary>
        private const string SampleNotePrefix = "示例：";

        /// <summary>
        /// 当前数据库文件的完整路径。
        /// </summary>
        private readonly string _databasePath;

        /// <summary>
        /// 构造函数，计算数据库文件路径。
        /// </summary>
        public FinanceDatabase()
        {
            string appFolder = AppDomain.CurrentDomain.BaseDirectory;
            _databasePath = Path.Combine(appFolder, DatabaseFileName);
        }

        /// <summary>
        /// 初始化数据库，创建文件、表结构、默认分类、默认预算和演示记录。
        /// </summary>
        public void InitializeDatabase()
        {
            if (!File.Exists(_databasePath))
            {
                SQLiteConnection.CreateFile(_databasePath);
            }

            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                CreateTables(connection);
                InsertDefaultCategories(connection);
                EnsureSampleBudgets(connection);
                EnsureSampleRecords(connection);
            }
        }

        /// <summary>
        /// 获取 SQLite 连接字符串。
        /// </summary>
        /// <returns>可直接传入 SQLiteConnection 的连接字符串。</returns>
        private string GetConnectionString()
        {
            return $"Data Source={_databasePath};Version=3;Pooling=True;Journal Mode=WAL;";
        }

        /// <summary>
        /// 创建核心数据库表。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        private static void CreateTables(SQLiteConnection connection)
        {
            // 收支表：保存金额、类型、分类、时间和备注，是系统最核心的数据表。
            string recordsSql = @"
                CREATE TABLE IF NOT EXISTS Records (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Amount REAL NOT NULL,
                    Type TEXT NOT NULL,
                    Category TEXT NOT NULL,
                    Date TEXT NOT NULL,
                    Note TEXT,
                    IsIncome INTEGER NOT NULL
                );";

            // 预算表：保存分类预算，系统按自然月统计当前已用额度。
            string budgetsSql = @"
                CREATE TABLE IF NOT EXISTS Budgets (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Category TEXT NOT NULL,
                    BudgetLimit REAL NOT NULL,
                    IsIncome INTEGER NOT NULL
                );";

            // 分类表：区分收入分类和支出分类，供录入、筛选和 AI 分类使用。
            string categoriesSql = @"
                CREATE TABLE IF NOT EXISTS Categories (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    IsIncome INTEGER NOT NULL
                );";

            // Users table: stores local login accounts. Passwords are saved as PBKDF2 hashes with random salts.
            string usersSql = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserName TEXT NOT NULL UNIQUE,
                    PasswordHash TEXT NOT NULL,
                    PasswordSalt TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    LastLoginAt TEXT
                );";

            ExecuteNonQuery(connection, recordsSql);
            ExecuteNonQuery(connection, budgetsSql);
            ExecuteNonQuery(connection, categoriesSql);
            ExecuteNonQuery(connection, usersSql);
        }

        /// <summary>
        /// 执行不返回结果集的 SQL 语句。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        /// <param name="sql">需要执行的 SQL。</param>
        private static void ExecuteNonQuery(SQLiteConnection connection, string sql)
        {
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 插入系统默认分类；如果分类已经存在则跳过。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        private static void InsertDefaultCategories(SQLiteConnection connection)
        {
            var categories = new List<CategoryItem>
            {
                new CategoryItem { Name = "工资", IsIncome = true },
                new CategoryItem { Name = "奖金", IsIncome = true },
                new CategoryItem { Name = "报销", IsIncome = true },
                new CategoryItem { Name = "兼职", IsIncome = true },
                new CategoryItem { Name = "投资收益", IsIncome = true },
                new CategoryItem { Name = "其他收入", IsIncome = true },
                new CategoryItem { Name = "餐饮", IsIncome = false },
                new CategoryItem { Name = "交通", IsIncome = false },
                new CategoryItem { Name = "娱乐", IsIncome = false },
                new CategoryItem { Name = "购物", IsIncome = false },
                new CategoryItem { Name = "住房", IsIncome = false },
                new CategoryItem { Name = "医疗", IsIncome = false },
                new CategoryItem { Name = "学习", IsIncome = false },
                new CategoryItem { Name = "日用", IsIncome = false },
                new CategoryItem { Name = "其他支出", IsIncome = false }
            };

            foreach (CategoryItem category in categories)
            {
                AddCategoryIfMissing(connection, category.Name, category.IsIncome);
            }
        }

        /// <summary>
        /// 确保指定分类存在，避免用户手动录入分类后筛选列表缺失。
        /// </summary>
        /// <param name="name">分类名称。</param>
        /// <param name="isIncome">是否为收入分类。</param>
        public void AddCategoryIfMissing(string name, bool isIncome)
        {
            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                AddCategoryIfMissing(connection, name, isIncome);
            }
        }

        /// <summary>
        /// 在同一个连接内插入缺失分类。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        /// <param name="name">分类名称。</param>
        /// <param name="isIncome">是否为收入分类。</param>
        private static void AddCategoryIfMissing(SQLiteConnection connection, string name, bool isIncome)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            string existsSql = "SELECT COUNT(1) FROM Categories WHERE Name=@name AND IsIncome=@isIncome";
            using (var existsCommand = new SQLiteCommand(existsSql, connection))
            {
                existsCommand.Parameters.AddWithValue("@name", name.Trim());
                existsCommand.Parameters.AddWithValue("@isIncome", isIncome ? 1 : 0);
                long count = Convert.ToInt64(existsCommand.ExecuteScalar());
                if (count > 0)
                {
                    return;
                }
            }

            string insertSql = "INSERT INTO Categories (Name, IsIncome) VALUES (@name, @isIncome)";
            using (var insertCommand = new SQLiteCommand(insertSql, connection))
            {
                insertCommand.Parameters.AddWithValue("@name", name.Trim());
                insertCommand.Parameters.AddWithValue("@isIncome", isIncome ? 1 : 0);
                insertCommand.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 插入默认支出预算，便于首次运行时直接看到预算提醒效果。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        private static void EnsureSampleBudgets(SQLiteConnection connection)
        {
            if (CountRows(connection, "Budgets") > 0)
            {
                return;
            }

            var budgets = new List<BudgetItem>
            {
                new BudgetItem { Category = "餐饮", Limit = 1200, IsIncome = false },
                new BudgetItem { Category = "交通", Limit = 400, IsIncome = false },
                new BudgetItem { Category = "娱乐", Limit = 500, IsIncome = false },
                new BudgetItem { Category = "购物", Limit = 900, IsIncome = false },
                new BudgetItem { Category = "日用", Limit = 500, IsIncome = false }
            };

            foreach (BudgetItem budget in budgets)
            {
                SaveBudget(connection, budget);
            }
        }

        /// <summary>
        /// 插入跨月示例记录，帮助图表和报告拥有可验证的数据。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        private static void EnsureSampleRecords(SQLiteConnection connection)
        {
            string existsSql = "SELECT COUNT(1) FROM Records WHERE Note LIKE @prefix";
            using (var command = new SQLiteCommand(existsSql, connection))
            {
                command.Parameters.AddWithValue("@prefix", SampleNotePrefix + "%");
                long sampleCount = Convert.ToInt64(command.ExecuteScalar());
                if (sampleCount > 0)
                {
                    return;
                }
            }

            DateTime today = DateTime.Today;
            var sample = new List<FinanceRecord>
            {
                new FinanceRecord { Amount = 5200, Type = "收入", Category = "工资", Date = today.AddDays(-25), Note = SampleNotePrefix + "本月工资到账", IsIncome = true },
                new FinanceRecord { Amount = 800, Type = "收入", Category = "兼职", Date = today.AddDays(-8), Note = SampleNotePrefix + "兼职项目结算", IsIncome = true },
                new FinanceRecord { Amount = 58, Type = "支出", Category = "餐饮", Date = today.AddDays(-23), Note = SampleNotePrefix + "午餐外卖", IsIncome = false },
                new FinanceRecord { Amount = 28, Type = "支出", Category = "交通", Date = today.AddDays(-22), Note = SampleNotePrefix + "地铁和公交", IsIncome = false },
                new FinanceRecord { Amount = 128, Type = "支出", Category = "娱乐", Date = today.AddDays(-19), Note = SampleNotePrefix + "电影票", IsIncome = false },
                new FinanceRecord { Amount = 366, Type = "支出", Category = "购物", Date = today.AddDays(-10), Note = SampleNotePrefix + "超市日用品采购", IsIncome = false },
                new FinanceRecord { Amount = 75, Type = "支出", Category = "餐饮", Date = today.AddDays(-3), Note = SampleNotePrefix + "朋友聚餐", IsIncome = false },
                new FinanceRecord { Amount = 5000, Type = "收入", Category = "工资", Date = today.AddMonths(-1).AddDays(-2), Note = SampleNotePrefix + "上月工资", IsIncome = true },
                new FinanceRecord { Amount = 980, Type = "支出", Category = "住房", Date = today.AddMonths(-1).AddDays(1), Note = SampleNotePrefix + "房租", IsIncome = false },
                new FinanceRecord { Amount = 420, Type = "支出", Category = "餐饮", Date = today.AddMonths(-1).AddDays(4), Note = SampleNotePrefix + "上月餐饮合计", IsIncome = false },
                new FinanceRecord { Amount = 260, Type = "支出", Category = "交通", Date = today.AddMonths(-2).AddDays(5), Note = SampleNotePrefix + "通勤交通", IsIncome = false },
                new FinanceRecord { Amount = 5100, Type = "收入", Category = "工资", Date = today.AddMonths(-2).AddDays(2), Note = SampleNotePrefix + "前两月工资", IsIncome = true },
                new FinanceRecord { Amount = 630, Type = "支出", Category = "学习", Date = today.AddMonths(-2).AddDays(9), Note = SampleNotePrefix + "课程学习资料", IsIncome = false }
            };

            foreach (FinanceRecord record in sample)
            {
                AddRecord(connection, record);
            }
        }

        /// <summary>
        /// 查询指定表的行数。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        /// <param name="tableName">表名。</param>
        /// <returns>表中的行数。</returns>
        private static long CountRows(SQLiteConnection connection, string tableName)
        {
            using (var command = new SQLiteCommand($"SELECT COUNT(1) FROM {tableName}", connection))
            {
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }

        /// <summary>
        /// 查询收支记录，可按时间区间、收入支出类型或分类过滤。
        /// </summary>
        /// <param name="start">筛选开始日期，为 null 时不限制。</param>
        /// <param name="end">筛选结束日期，为 null 时不限制。</param>
        /// <param name="typeFilter">“全部”“收入”“支出”或具体分类。</param>
        /// <returns>符合条件的收支记录。</returns>
        public List<FinanceRecord> GetRecords(DateTime? start, DateTime? end, string typeFilter)
        {
            var list = new List<FinanceRecord>();

            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                string sql = "SELECT Id, Amount, Type, Category, Date, Note, IsIncome FROM Records WHERE 1=1";

                if (start.HasValue)
                {
                    sql += " AND Date >= @start";
                }

                if (end.HasValue)
                {
                    sql += " AND Date <= @end";
                }

                if (!string.IsNullOrWhiteSpace(typeFilter) && typeFilter != "全部")
                {
                    if (typeFilter == "收入")
                    {
                        sql += " AND IsIncome = 1";
                    }
                    else if (typeFilter == "支出")
                    {
                        sql += " AND IsIncome = 0";
                    }
                    else
                    {
                        sql += " AND Category = @category";
                    }
                }

                sql += " ORDER BY Date DESC, Id DESC";

                using (var command = new SQLiteCommand(sql, connection))
                {
                    if (start.HasValue)
                    {
                        command.Parameters.AddWithValue("@start", start.Value.ToString("yyyy-MM-dd"));
                    }

                    if (end.HasValue)
                    {
                        command.Parameters.AddWithValue("@end", end.Value.ToString("yyyy-MM-dd"));
                    }

                    if (!string.IsNullOrWhiteSpace(typeFilter) && typeFilter != "全部" && typeFilter != "收入" && typeFilter != "支出")
                    {
                        command.Parameters.AddWithValue("@category", typeFilter);
                    }

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            bool isIncome = Convert.ToInt32(reader["IsIncome"]) == 1;
                            list.Add(new FinanceRecord
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Amount = Convert.ToDecimal(reader["Amount"]),
                                Type = isIncome ? "收入" : "支出",
                                Category = reader["Category"].ToString() ?? string.Empty,
                                Date = DateTime.ParseExact(reader["Date"].ToString() ?? DateTime.Today.ToString("yyyy-MM-dd"), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                                Note = reader["Note"].ToString() ?? string.Empty,
                                IsIncome = isIncome
                            });
                        }
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// 根据主键读取一条记录。
        /// </summary>
        /// <param name="recordId">记录主键。</param>
        /// <returns>存在时返回记录，不存在时返回 null。</returns>
        public FinanceRecord GetRecordById(int recordId)
        {
            return GetRecords(null, null, null).Find(r => r.Id == recordId);
        }

        /// <summary>
        /// 插入新的收支记录。
        /// </summary>
        /// <param name="record">需要保存的记录。</param>
        public void AddRecord(FinanceRecord record)
        {
            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                AddCategoryIfMissing(connection, record.Category, record.IsIncome);
                AddRecord(connection, record);
            }
        }

        /// <summary>
        /// 在同一个数据库连接内插入收支记录。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        /// <param name="record">需要保存的记录。</param>
        private static void AddRecord(SQLiteConnection connection, FinanceRecord record)
        {
            string insertSql = @"
                INSERT INTO Records (Amount, Type, Category, Date, Note, IsIncome)
                VALUES (@amount, @type, @category, @date, @note, @isIncome);";

            using (var command = new SQLiteCommand(insertSql, connection))
            {
                command.Parameters.AddWithValue("@amount", record.Amount);
                command.Parameters.AddWithValue("@type", record.IsIncome ? "收入" : "支出");
                command.Parameters.AddWithValue("@category", record.Category);
                command.Parameters.AddWithValue("@date", record.Date.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("@note", record.Note);
                command.Parameters.AddWithValue("@isIncome", record.IsIncome ? 1 : 0);
                command.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 更新已有收支记录。
        /// </summary>
        /// <param name="record">包含新内容的记录。</param>
        public void UpdateRecord(FinanceRecord record)
        {
            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                AddCategoryIfMissing(connection, record.Category, record.IsIncome);

                string sql = @"
                    UPDATE Records
                    SET Amount=@amount,
                        Type=@type,
                        Category=@category,
                        Date=@date,
                        Note=@note,
                        IsIncome=@isIncome
                    WHERE Id=@id";

                using (var command = new SQLiteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@amount", record.Amount);
                    command.Parameters.AddWithValue("@type", record.IsIncome ? "收入" : "支出");
                    command.Parameters.AddWithValue("@category", record.Category);
                    command.Parameters.AddWithValue("@date", record.Date.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@note", record.Note);
                    command.Parameters.AddWithValue("@isIncome", record.IsIncome ? 1 : 0);
                    command.Parameters.AddWithValue("@id", record.Id);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 删除指定收支记录。
        /// </summary>
        /// <param name="recordId">需要删除的记录主键。</param>
        public void DeleteRecord(int recordId)
        {
            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                string sql = "DELETE FROM Records WHERE Id=@id";
                using (var command = new SQLiteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@id", recordId);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 获取所有预算项。
        /// </summary>
        /// <returns>预算项列表。</returns>
        public List<BudgetItem> GetBudgets()
        {
            var list = new List<BudgetItem>();

            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                string sql = "SELECT Id, Category, BudgetLimit, IsIncome FROM Budgets ORDER BY Category";
                using (var command = new SQLiteCommand(sql, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new BudgetItem
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Category = reader["Category"].ToString() ?? string.Empty,
                            Limit = Convert.ToDecimal(reader["BudgetLimit"]),
                            IsIncome = Convert.ToInt32(reader["IsIncome"]) == 1
                        });
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// 保存预算，支持新增、按主键更新和按分类自动覆盖。
        /// </summary>
        /// <param name="budget">预算对象。</param>
        public void SaveBudget(BudgetItem budget)
        {
            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                SaveBudget(connection, budget);
            }
        }

        /// <summary>
        /// 在同一连接内保存预算。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        /// <param name="budget">预算对象。</param>
        private static void SaveBudget(SQLiteConnection connection, BudgetItem budget)
        {
            AddCategoryIfMissing(connection, budget.Category, budget.IsIncome);
            int existingId = budget.Id == 0 ? FindBudgetId(connection, budget.Category, budget.IsIncome) : budget.Id;

            if (existingId == 0)
            {
                string insertSql = "INSERT INTO Budgets (Category, BudgetLimit, IsIncome) VALUES (@category, @limit, @isIncome)";
                using (var command = new SQLiteCommand(insertSql, connection))
                {
                    command.Parameters.AddWithValue("@category", budget.Category);
                    command.Parameters.AddWithValue("@limit", budget.Limit);
                    command.Parameters.AddWithValue("@isIncome", budget.IsIncome ? 1 : 0);
                    command.ExecuteNonQuery();
                }
            }
            else
            {
                string updateSql = "UPDATE Budgets SET Category=@category, BudgetLimit=@limit, IsIncome=@isIncome WHERE Id=@id";
                using (var command = new SQLiteCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@category", budget.Category);
                    command.Parameters.AddWithValue("@limit", budget.Limit);
                    command.Parameters.AddWithValue("@isIncome", budget.IsIncome ? 1 : 0);
                    command.Parameters.AddWithValue("@id", existingId);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 根据分类和类型查找预算主键。
        /// </summary>
        /// <param name="connection">已打开的 SQLite 连接。</param>
        /// <param name="category">预算分类。</param>
        /// <param name="isIncome">是否为收入预算。</param>
        /// <returns>预算主键，不存在时返回 0。</returns>
        private static int FindBudgetId(SQLiteConnection connection, string category, bool isIncome)
        {
            string sql = "SELECT Id FROM Budgets WHERE Category=@category AND IsIncome=@isIncome ORDER BY Id LIMIT 1";
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@category", category);
                command.Parameters.AddWithValue("@isIncome", isIncome ? 1 : 0);
                object result = command.ExecuteScalar();
                return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
            }
        }

        /// <summary>
        /// 删除指定预算项。
        /// </summary>
        /// <param name="budgetId">预算主键。</param>
        public void DeleteBudget(int budgetId)
        {
            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                string sql = "DELETE FROM Budgets WHERE Id=@id";
                using (var command = new SQLiteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@id", budgetId);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 获取所有分类，也可以只获取收入或支出分类。
        /// </summary>
        /// <param name="isIncome">为 null 时返回全部分类。</param>
        /// <returns>分类列表。</returns>
        public List<CategoryItem> GetCategories(bool? isIncome = null)
        {
            var list = new List<CategoryItem>();

            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                string sql = "SELECT Id, Name, IsIncome FROM Categories";
                if (isIncome.HasValue)
                {
                    sql += " WHERE IsIncome=@isIncome";
                }
                sql += " ORDER BY IsIncome DESC, Name";

                using (var command = new SQLiteCommand(sql, connection))
                {
                    if (isIncome.HasValue)
                    {
                        command.Parameters.AddWithValue("@isIncome", isIncome.Value ? 1 : 0);
                    }

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new CategoryItem
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"].ToString() ?? string.Empty,
                                IsIncome = Convert.ToInt32(reader["IsIncome"]) == 1
                            });
                        }
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// 自动分类收支文本，用于界面中的 AI 自动分类按钮和保存逻辑。
        /// </summary>
        /// <param name="note">用户输入的备注文本。</param>
        /// <param name="isIncome">是否为收入。</param>
        /// <returns>AI 推断出的分类。</returns>
        public string AutoClassifyCategory(string note, bool isIncome)
        {
            return AIAnalyzer.AutoCategoryByText(note, isIncome);
        }

        /// <summary>
        /// Checks whether at least one local login account exists.
        /// </summary>
        /// <returns>True when the Users table already contains accounts.</returns>
        public bool HasRegisteredUsers()
        {
            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                return CountRows(connection, "Users") > 0;
            }
        }

        /// <summary>
        /// Creates a new local login account after validating the username and password.
        /// </summary>
        /// <param name="userName">Account name entered by the user.</param>
        /// <param name="password">Plain password entered in the registration form.</param>
        /// <param name="message">User-facing result message.</param>
        /// <returns>True when the account was created.</returns>
        public bool RegisterUser(string userName, string password, out string message)
        {
            string normalizedName = NormalizeUserName(userName);
            if (!ValidateAccountInput(normalizedName, password, out message))
            {
                return false;
            }

            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                if (UserExists(connection, normalizedName))
                {
                    message = "该用户名已经存在，请换一个用户名。";
                    return false;
                }

                byte[] salt = RandomNumberGenerator.GetBytes(16);
                string hash = HashPassword(password, salt);
                string insertSql = @"
                    INSERT INTO Users (UserName, PasswordHash, PasswordSalt, CreatedAt)
                    VALUES (@userName, @hash, @salt, @createdAt)";

                using (var command = new SQLiteCommand(insertSql, connection))
                {
                    command.Parameters.AddWithValue("@userName", normalizedName);
                    command.Parameters.AddWithValue("@hash", hash);
                    command.Parameters.AddWithValue("@salt", Convert.ToBase64String(salt));
                    command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    command.ExecuteNonQuery();
                }
            }

            message = "注册成功，请使用新账号登录。";
            return true;
        }

        /// <summary>
        /// Validates a local login account and updates the last-login time on success.
        /// </summary>
        /// <param name="userName">Account name entered by the user.</param>
        /// <param name="password">Plain password entered in the login form.</param>
        /// <param name="message">User-facing result message.</param>
        /// <returns>True when the account and password are valid.</returns>
        public bool ValidateUser(string userName, string password, out string message)
        {
            string normalizedName = NormalizeUserName(userName);
            if (string.IsNullOrWhiteSpace(normalizedName) || string.IsNullOrWhiteSpace(password))
            {
                message = "请输入用户名和密码。";
                return false;
            }

            using (var connection = new SQLiteConnection(GetConnectionString()))
            {
                connection.Open();
                string sql = "SELECT PasswordHash, PasswordSalt FROM Users WHERE UserName=@userName LIMIT 1";
                using (var command = new SQLiteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@userName", normalizedName);
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            message = "用户名不存在，请先注册。";
                            return false;
                        }

                        string storedHash = reader["PasswordHash"].ToString() ?? string.Empty;
                        string storedSalt = reader["PasswordSalt"].ToString() ?? string.Empty;
                        byte[] salt = Convert.FromBase64String(storedSalt);
                        string enteredHash = HashPassword(password, salt);
                        if (!CryptographicOperations.FixedTimeEquals(
                            Encoding.UTF8.GetBytes(storedHash),
                            Encoding.UTF8.GetBytes(enteredHash)))
                        {
                            message = "密码错误，请重新输入。";
                            return false;
                        }
                    }
                }

                string updateSql = "UPDATE Users SET LastLoginAt=@lastLoginAt WHERE UserName=@userName";
                using (var updateCommand = new SQLiteCommand(updateSql, connection))
                {
                    updateCommand.Parameters.AddWithValue("@lastLoginAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    updateCommand.Parameters.AddWithValue("@userName", normalizedName);
                    updateCommand.ExecuteNonQuery();
                }
            }

            message = "登录成功。";
            return true;
        }

        /// <summary>
        /// Normalizes account names before saving or comparing them.
        /// </summary>
        /// <param name="userName">Raw account name.</param>
        /// <returns>Trimmed account name.</returns>
        private static string NormalizeUserName(string userName)
        {
            return (userName ?? string.Empty).Trim();
        }

        /// <summary>
        /// Performs basic validation for account registration.
        /// </summary>
        /// <param name="userName">Normalized account name.</param>
        /// <param name="password">Plain password.</param>
        /// <param name="message">Validation message.</param>
        /// <returns>True when the account input is acceptable.</returns>
        private static bool ValidateAccountInput(string userName, string password, out string message)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                message = "用户名不能为空。";
                return false;
            }

            if (userName.Length < 3 || userName.Length > 20)
            {
                message = "用户名长度需要在 3 到 20 个字符之间。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                message = "密码至少需要 6 个字符。";
                return false;
            }

            message = string.Empty;
            return true;
        }

        /// <summary>
        /// Checks whether a username already exists.
        /// </summary>
        /// <param name="connection">Open SQLite connection.</param>
        /// <param name="userName">Normalized account name.</param>
        /// <returns>True when the account exists.</returns>
        private static bool UserExists(SQLiteConnection connection, string userName)
        {
            string sql = "SELECT COUNT(1) FROM Users WHERE UserName=@userName";
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@userName", userName);
                return Convert.ToInt64(command.ExecuteScalar()) > 0;
            }
        }

        /// <summary>
        /// Hashes a password by PBKDF2-SHA256.
        /// </summary>
        /// <param name="password">Plain password.</param>
        /// <param name="salt">Random salt.</param>
        /// <returns>Base64 encoded password hash.</returns>
        private static string HashPassword(string password, byte[] salt)
        {
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                100000,
                HashAlgorithmName.SHA256,
                32);
            return Convert.ToBase64String(hash);
        }
    }
}
