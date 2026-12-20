using System;
using System.Drawing;
using System.Windows.Forms;

namespace FinanceManager
{
    /// <summary>
    /// 登录和注册窗体，负责在进入主系统前完成本地账号验证。
    /// </summary>
    public class LoginForm : Form
    {
        /// <summary>
        /// 数据库访问对象，用于注册账号和校验登录信息。
        /// </summary>
        private readonly FinanceDatabase _database;

        /// <summary>
        /// 登录与注册页签容器。
        /// </summary>
        private readonly TabControl _accountTabs;

        /// <summary>
        /// 登录用户名输入框。
        /// </summary>
        private readonly TextBox _loginUserNameText;

        /// <summary>
        /// 登录密码输入框。
        /// </summary>
        private readonly TextBox _loginPasswordText;

        /// <summary>
        /// 注册用户名输入框。
        /// </summary>
        private readonly TextBox _registerUserNameText;

        /// <summary>
        /// 注册密码输入框。
        /// </summary>
        private readonly TextBox _registerPasswordText;

        /// <summary>
        /// 注册确认密码输入框。
        /// </summary>
        private readonly TextBox _registerConfirmPasswordText;

        /// <summary>
        /// 页面底部状态提示。
        /// </summary>
        private readonly Label _statusLabel;

        /// <summary>
        /// 当前登录成功的用户名，主窗体会读取该值显示当前用户。
        /// </summary>
        public string AuthenticatedUserName { get; private set; }

        /// <summary>
        /// 构造登录注册窗体。
        /// </summary>
        /// <param name="database">已经初始化过的数据库对象。</param>
        public LoginForm(FinanceDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            AuthenticatedUserName = string.Empty;

            Text = "AI 记账本 - 账号登录";
            Size = new Size(480, 560);
            MinimumSize = new Size(440, 520);
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(246, 248, 250);

            _accountTabs = new TabControl { Dock = DockStyle.Fill };
            _loginUserNameText = new TextBox();
            _loginPasswordText = new TextBox { UseSystemPasswordChar = true };
            _registerUserNameText = new TextBox();
            _registerPasswordText = new TextBox { UseSystemPasswordChar = true };
            _registerConfirmPasswordText = new TextBox { UseSystemPasswordChar = true };
            _statusLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 38,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(75, 85, 99)
            };

            BuildUI();
            SelectDefaultTab();
        }

        /// <summary>
        /// 构建登录注册窗体的整体界面。
        /// </summary>
        private void BuildUI()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(24),
                BackColor = Color.FromArgb(246, 248, 250)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

            root.Controls.Add(BuildHeaderPanel(), 0, 0);
            root.Controls.Add(BuildTabPanel(), 0, 1);
            root.Controls.Add(_statusLabel, 0, 2);

            Controls.Add(root);
        }

        /// <summary>
        /// 创建窗体顶部标题区域。
        /// </summary>
        /// <returns>包含标题和说明的面板。</returns>
        private Control BuildHeaderPanel()
        {
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var titleLabel = new Label
            {
                Text = "AI 记账本",
                Dock = DockStyle.Fill,
                Font = new Font(Font.FontFamily, 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(17, 24, 39),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var subTitleLabel = new Label
            {
                Text = "请登录后进入个人财务管理系统",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleCenter
            };

            header.Controls.Add(titleLabel, 0, 0);
            header.Controls.Add(subTitleLabel, 0, 1);
            return header;
        }

        /// <summary>
        /// 创建登录和注册页签区域。
        /// </summary>
        /// <returns>包裹页签的卡片面板。</returns>
        private Control BuildTabPanel()
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(14),
                BorderStyle = BorderStyle.FixedSingle
            };

            _accountTabs.TabPages.Add(BuildLoginTab());
            _accountTabs.TabPages.Add(BuildRegisterTab());
            card.Controls.Add(_accountTabs);
            return card;
        }

        /// <summary>
        /// 创建登录页签。
        /// </summary>
        /// <returns>登录页签对象。</returns>
        private TabPage BuildLoginTab()
        {
            var tab = new TabPage("登录");
            tab.BackColor = Color.White;

            var layout = CreateAccountLayout();
            AddInputRow(layout, "用户名：", _loginUserNameText, 0);
            AddInputRow(layout, "密码：", _loginPasswordText, 1);

            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 10, 0, 0)
            };

            var loginButton = CreateButton("登录", Color.FromArgb(33, 126, 201));
            var exitButton = CreateButton("退出", Color.FromArgb(107, 114, 128));
            loginButton.Click += LoginButton_Click;
            exitButton.Click += ExitButton_Click;
            buttonPanel.Controls.Add(loginButton);
            buttonPanel.Controls.Add(exitButton);

            layout.Controls.Add(buttonPanel, 0, 2);
            layout.SetColumnSpan(buttonPanel, 2);
            tab.Controls.Add(layout);
            AcceptButton = loginButton;
            return tab;
        }

        /// <summary>
        /// 创建注册页签。
        /// </summary>
        /// <returns>注册页签对象。</returns>
        private TabPage BuildRegisterTab()
        {
            var tab = new TabPage("注册");
            tab.BackColor = Color.White;

            var layout = CreateAccountLayout();
            layout.RowStyles.Clear();
            layout.RowCount = 5;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            AddInputRow(layout, "用户名：", _registerUserNameText, 0);
            AddInputRow(layout, "密码：", _registerPasswordText, 1);
            AddInputRow(layout, "确认密码：", _registerConfirmPasswordText, 2);

            var ruleLabel = new Label
            {
                Text = "用户名 3-20 个字符，密码至少 6 个字符。",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(ruleLabel, 1, 3);

            var registerButtonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 10, 0, 0)
            };

            var registerButton = CreateButton("注册账号", Color.FromArgb(46, 160, 67));
            registerButton.Width = 106;
            registerButton.Click += RegisterButton_Click;
            registerButtonPanel.Controls.Add(registerButton);

            layout.Controls.Add(registerButtonPanel, 0, 4);
            layout.SetColumnSpan(registerButtonPanel, 2);
            tab.Controls.Add(layout);
            return tab;
        }

        /// <summary>
        /// 创建账号表单通用布局。
        /// </summary>
        /// <returns>两列表单布局。</returns>
        private static TableLayoutPanel CreateAccountLayout()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(22, 28, 22, 18)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            return layout;
        }

        /// <summary>
        /// 向账号表单中添加一行标签和输入框。
        /// </summary>
        /// <param name="layout">目标表单布局。</param>
        /// <param name="labelText">标签文本。</param>
        /// <param name="textBox">输入框控件。</param>
        /// <param name="rowIndex">目标行号。</param>
        private static void AddInputRow(TableLayoutPanel layout, string labelText, TextBox textBox, int rowIndex)
        {
            var label = new Label
            {
                Text = labelText,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(55, 65, 81)
            };

            textBox.Dock = DockStyle.Fill;
            textBox.Margin = new Padding(0, 9, 0, 9);
            layout.Controls.Add(label, 0, rowIndex);
            layout.Controls.Add(textBox, 1, rowIndex);
        }

        /// <summary>
        /// 创建统一视觉风格的按钮。
        /// </summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="color">按钮背景色。</param>
        /// <returns>样式化按钮。</returns>
        private static Button CreateButton(string text, Color color)
        {
            var button = new Button
            {
                Text = text,
                Width = 86,
                Height = 34,
                Margin = new Padding(8, 0, 0, 0),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        /// <summary>
        /// 根据是否已有账号决定默认打开登录页还是注册页。
        /// </summary>
        private void SelectDefaultTab()
        {
            if (_database.HasRegisteredUsers())
            {
                _accountTabs.SelectedIndex = 0;
                SetStatus("请输入账号密码登录。", false);
                return;
            }

            _accountTabs.SelectedIndex = 1;
            SetStatus("首次使用请先注册一个本地账号。", false);
        }

        /// <summary>
        /// 登录按钮事件，校验账号密码并进入主系统。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void LoginButton_Click(object sender, EventArgs e)
        {
            string userName = _loginUserNameText.Text.Trim();
            string password = _loginPasswordText.Text;

            if (!_database.ValidateUser(userName, password, out string message))
            {
                SetStatus(message, true);
                return;
            }

            AuthenticatedUserName = userName;
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>
        /// 注册按钮事件，创建本地账号并切换回登录页。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void RegisterButton_Click(object sender, EventArgs e)
        {
            string userName = _registerUserNameText.Text.Trim();
            string password = _registerPasswordText.Text;
            string confirmPassword = _registerConfirmPasswordText.Text;

            if (password != confirmPassword)
            {
                SetStatus("两次输入的密码不一致。", true);
                return;
            }

            if (!_database.RegisterUser(userName, password, out string message))
            {
                SetStatus(message, true);
                return;
            }

            _loginUserNameText.Text = userName;
            _loginPasswordText.Clear();
            _registerPasswordText.Clear();
            _registerConfirmPasswordText.Clear();
            _accountTabs.SelectedIndex = 0;
            SetStatus(message, false);
        }

        /// <summary>
        /// 退出按钮事件，关闭登录窗体并结束程序。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void ExitButton_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        /// <summary>
        /// 设置底部状态文本与颜色。
        /// </summary>
        /// <param name="message">需要显示的提示信息。</param>
        /// <param name="isError">是否为错误提示。</param>
        private void SetStatus(string message, bool isError)
        {
            _statusLabel.Text = message;
            _statusLabel.ForeColor = isError ? Color.FromArgb(185, 28, 28) : Color.FromArgb(75, 85, 99);
        }
    }
}
