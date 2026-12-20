using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace FinanceManager
{
    /// <summary>
    /// 应用主窗体，包含收支管理、预算管理、统计图表与 AI 分析报告功能。
    /// </summary>
    public class MainForm : Form
    {
        /// <summary>
        /// 数据库访问对象，负责所有 SQLite 读写。
        /// </summary>
        private readonly FinanceDatabase _database;

        /// <summary>
        /// 本地财务 Agent，负责聊天咨询和工具调度。
        /// </summary>
        private readonly FinanceAgent _financeAgent;

        /// <summary>
        /// DeepSeek 在线财务助手，负责联网生成更自然的财务咨询回答。
        /// </summary>
        private readonly DeepSeekFinanceAssistant _deepSeekAssistant;

        /// <summary>
        /// 当前已经登录系统的本地账号名。
        /// </summary>
        private readonly string _currentUserName;

        /// <summary>
        /// 主标签页控件，用于组织四个业务模块。
        /// </summary>
        private readonly TabControl _tabControl;

        /// <summary>
        /// 收支记录表格。
        /// </summary>
        private readonly DataGridView _recordsGrid;

        /// <summary>
        /// 预算设置表格。
        /// </summary>
        private readonly DataGridView _budgetGrid;

        /// <summary>
        /// 统计图表绘制面板。
        /// </summary>
        private readonly Panel _summaryChartPanel;

        /// <summary>
        /// 图表统计粒度下拉框，支持月度和季度。
        /// </summary>
        private readonly ComboBox _chartPeriodCombo;

        /// <summary>
        /// 图表上方的汇总说明标签。
        /// </summary>
        private readonly Label _analysisSummaryLabel;

        /// <summary>
        /// AI 月度财务报告文本框。
        /// </summary>
        private readonly TextBox _reportBox;

        /// <summary>
        /// 财务报告类型下拉框，可切换月度报告和周总结报告。
        /// </summary>
        private readonly ComboBox _reportTypeCombo;

        /// <summary>
        /// 时间对比的第一个开始日期选择器。
        /// </summary>
        private readonly DateTimePicker _compareStartOnePicker;

        /// <summary>
        /// 时间对比的第一个结束日期选择器。
        /// </summary>
        private readonly DateTimePicker _compareEndOnePicker;

        /// <summary>
        /// 时间对比的第二个开始日期选择器。
        /// </summary>
        private readonly DateTimePicker _compareStartTwoPicker;

        /// <summary>
        /// 时间对比的第二个结束日期选择器。
        /// </summary>
        private readonly DateTimePicker _compareEndTwoPicker;

        /// <summary>
        /// 执行时间段收支对比按钮。
        /// </summary>
        private readonly Button _comparePeriodButton;

        /// <summary>
        /// 时间段收支对比结果标签。
        /// </summary>
        private readonly Label _compareResultLabel;

        /// <summary>
        /// 记录筛选下拉框，可选择全部、收入、支出或具体分类。
        /// </summary>
        private readonly ComboBox _typeFilterCombo;

        /// <summary>
        /// 筛选开始日期。
        /// </summary>
        private readonly DateTimePicker _filterStartDatePicker;

        /// <summary>
        /// 筛选结束日期。
        /// </summary>
        private readonly DateTimePicker _filterEndDatePicker;

        /// <summary>
        /// 交易发生日期。
        /// </summary>
        private readonly DateTimePicker _recordDatePicker;

        /// <summary>
        /// 金额输入框。
        /// </summary>
        private readonly TextBox _amountText;

        /// <summary>
        /// 备注输入框，AI 分类会分析此内容。
        /// </summary>
        private readonly TextBox _noteText;

        /// <summary>
        /// 收支分类下拉框，允许选择默认分类或输入自定义分类。
        /// </summary>
        private readonly ComboBox _categoryCombo;

        /// <summary>
        /// 收入单选按钮。
        /// </summary>
        private readonly RadioButton _incomeRadio;

        /// <summary>
        /// 支出单选按钮。
        /// </summary>
        private readonly RadioButton _expenseRadio;

        /// <summary>
        /// 添加记录按钮。
        /// </summary>
        private readonly Button _addButton;

        /// <summary>
        /// 更新记录按钮。
        /// </summary>
        private readonly Button _updateButton;

        /// <summary>
        /// 删除记录按钮。
        /// </summary>
        private readonly Button _deleteButton;

        /// <summary>
        /// 刷新记录按钮。
        /// </summary>
        private readonly Button _refreshButton;

        /// <summary>
        /// AI 自动分类按钮。
        /// </summary>
        private readonly Button _autoCategoryButton;

        /// <summary>
        /// 跳转并生成报告按钮。
        /// </summary>
        private readonly Button _loadReportButton;

        /// <summary>
        /// 预算分类输入框。
        /// </summary>
        private readonly ComboBox _budgetCategoryCombo;

        /// <summary>
        /// 预算限额输入控件。
        /// </summary>
        private readonly NumericUpDown _budgetLimitNumeric;

        /// <summary>
        /// 保存预算按钮。
        /// </summary>
        private readonly Button _saveBudgetButton;

        /// <summary>
        /// 删除预算按钮。
        /// </summary>
        private readonly Button _deleteBudgetButton;

        /// <summary>
        /// 刷新预算按钮。
        /// </summary>
        private readonly Button _refreshBudgetButton;

        /// <summary>
        /// 刷新报告按钮。
        /// </summary>
        private readonly Button _refreshReportButton;

        /// <summary>
        /// 打开独立 AI 财务助手窗口按钮。
        /// </summary>
        private readonly Button _openAssistantButton;

        /// <summary>
        /// 独立 AI 财务助手窗口实例。
        /// </summary>
        private AIAssistantForm _assistantWindow;

        /// <summary>
        /// 当前选中的收支记录。
        /// </summary>
        private FinanceRecord _selectedRecord;

        /// <summary>
        /// 当前选中的预算记录。
        /// </summary>
        private BudgetItem _selectedBudget;

        /// <summary>
        /// 列表加载中的保护开关，避免初始化控件时重复触发查询。
        /// </summary>
        private bool _loadingLists;

        /// <summary>
        /// 主窗体构造函数，负责初始化控件、数据库和首屏数据。
        /// </summary>
        public MainForm(string currentUserName = "")
        {
            _currentUserName = string.IsNullOrWhiteSpace(currentUserName) ? "本地用户" : currentUserName.Trim();
            Text = $"AI 记账本 - 个人财务管理系统（当前用户：{_currentUserName}）";
            Size = new Size(1180, 780);
            MinimumSize = new Size(980, 660);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(246, 248, 250);

            _database = new FinanceDatabase();
            _database.InitializeDatabase();
            _financeAgent = new FinanceAgent();
            _deepSeekAssistant = new DeepSeekFinanceAssistant();

            _tabControl = new TabControl { Dock = DockStyle.Fill };
            _recordsGrid = CreateDataGrid();
            _budgetGrid = CreateDataGrid();
            _summaryChartPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            _chartPeriodCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _analysisSummaryLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            _reportBox = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 10F), BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(252, 253, 255), ForeColor = Color.FromArgb(31, 41, 55) };
            _reportTypeCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 132 };
            _compareStartOnePicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-1) };
            _compareEndOnePicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-1) };
            _compareStartTwoPicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-7) };
            _compareEndTwoPicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _compareResultLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(31, 41, 55) };

            _typeFilterCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _filterStartDatePicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-3) };
            _filterEndDatePicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _recordDatePicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _amountText = new TextBox();
            _noteText = new TextBox();
            _categoryCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };
            _incomeRadio = new RadioButton { Text = "收入", AutoSize = true, Checked = true };
            _expenseRadio = new RadioButton { Text = "支出", AutoSize = true };

            _addButton = CreateButton("添加记录", Color.FromArgb(33, 126, 201));
            _updateButton = CreateButton("更新记录", Color.FromArgb(46, 160, 67));
            _deleteButton = CreateButton("删除记录", Color.FromArgb(218, 54, 51));
            _refreshButton = CreateButton("刷新数据", Color.FromArgb(9, 105, 218));
            _autoCategoryButton = CreateButton("AI 分类", Color.FromArgb(130, 80, 223));
            _loadReportButton = CreateButton("生成报告", Color.FromArgb(130, 80, 223));

            _budgetCategoryCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };
            _budgetLimitNumeric = new NumericUpDown { DecimalPlaces = 2, Maximum = 1000000, Minimum = 0, Value = 1000, Increment = 50 };
            _saveBudgetButton = CreateButton("保存预算", Color.FromArgb(33, 126, 201));
            _deleteBudgetButton = CreateButton("删除预算", Color.FromArgb(218, 54, 51));
            _refreshBudgetButton = CreateButton("刷新预算", Color.FromArgb(9, 105, 218));
            _refreshReportButton = CreateButton("刷新报告", Color.FromArgb(33, 126, 201));
            _openAssistantButton = CreateButton("AI助手", Color.FromArgb(130, 80, 223));
            _comparePeriodButton = CreateButton("对比时间", Color.FromArgb(33, 126, 201));

            InitializeUI();
            LoadCategories();
            LoadRecords();
            LoadBudgets();
            UpdateChart();
            UpdateReport();
        }

        /// <summary>
        /// 创建统一样式的数据表格。
        /// </summary>
        /// <returns>配置好的 DataGridView。</returns>
        private static DataGridView CreateDataGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false
            };

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(242, 244, 247);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(36, 41, 47);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(208, 228, 255);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(36, 41, 47);
            return grid;
        }

        /// <summary>
        /// 创建统一样式按钮。
        /// </summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="color">按钮背景色。</param>
        /// <returns>配置好的按钮。</returns>
        private static Button CreateButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Height = 30,
                Width = 92,
                Margin = new Padding(4)
            };
        }

        /// <summary>
        /// 创建报告页使用的卡片容器。
        /// </summary>
        /// <param name="title">卡片标题。</param>
        /// <param name="subtitle">卡片副标题。</param>
        /// <param name="content">卡片主体内容。</param>
        /// <returns>带统一视觉样式的卡片面板。</returns>
        private Panel CreateCard(string title, string subtitle, Control content)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(14),
                Margin = new Padding(0, 0, 0, 12),
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var titleLabel = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(17, 24, 39),
                Font = new Font(Font.FontFamily, 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var subtitleLabel = new Label
            {
                Text = subtitle,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleLeft
            };

            layout.Controls.Add(titleLabel, 0, 0);
            layout.Controls.Add(subtitleLabel, 0, 1);
            layout.Controls.Add(content, 0, 2);
            card.Controls.Add(layout);
            return card;
        }

        /// <summary>
        /// 创建聊天区的快捷问题按钮。
        /// </summary>
        /// <param name="text">问题文本。</param>
        /// <returns>快捷问题按钮。</returns>
        private static Button CreateQuickQuestionButton(string text)
        {
            return new Button
            {
                Text = text,
                Height = 28,
                Width = 138,
                Margin = new Padding(0, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(238, 242, 255),
                ForeColor = Color.FromArgb(67, 56, 202)
            };
        }

        /// <summary>
        /// 搭建四个标签页的界面布局。
        /// </summary>
        private void InitializeUI()
        {
            var recordsTab = new TabPage("收支记录");
            var budgetTab = new TabPage("预算管理");
            var analysisTab = new TabPage("统计分析");
            var reportTab = new TabPage("财务报告");

            BuildRecordsTab(recordsTab);
            BuildBudgetTab(budgetTab);
            BuildAnalysisTab(analysisTab);
            BuildReportTab(reportTab);

            _tabControl.TabPages.Add(recordsTab);
            _tabControl.TabPages.Add(budgetTab);
            _tabControl.TabPages.Add(analysisTab);
            _tabControl.TabPages.Add(reportTab);
            Controls.Add(_tabControl);

            BindEvents();
        }

        /// <summary>
        /// 构建收支记录标签页。
        /// </summary>
        /// <param name="recordsTab">收支记录标签页对象。</param>
        private void BuildRecordsTab(TabPage recordsTab)
        {
            var recordPanel = new Panel { Dock = DockStyle.Top, Height = 168, Padding = new Padding(12), BackColor = Color.White };
            var recordLayout = new TableLayoutPanel { ColumnCount = 6, RowCount = 4, Dock = DockStyle.Fill };
            ConfigureSixColumnLayout(recordLayout);

            AddLabeledControl(recordLayout, "金额：", _amountText, 0, 0);
            AddLabeledControl(recordLayout, "分类：", _categoryCombo, 2, 0);
            AddLabeledControl(recordLayout, "日期：", _recordDatePicker, 4, 0);

            AddLabeledControl(recordLayout, "备注：", _noteText, 0, 1);
            recordLayout.Controls.Add(new Label { Text = "类型：", TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 2, 1);
            var radioPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            radioPanel.Controls.Add(_incomeRadio);
            radioPanel.Controls.Add(_expenseRadio);
            recordLayout.Controls.Add(radioPanel, 3, 1);
            recordLayout.Controls.Add(_autoCategoryButton, 4, 1);

            AddLabeledControl(recordLayout, "筛选：", _typeFilterCombo, 0, 2);
            AddLabeledControl(recordLayout, "开始：", _filterStartDatePicker, 2, 2);
            AddLabeledControl(recordLayout, "结束：", _filterEndDatePicker, 4, 2);

            var buttonPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            buttonPanel.Controls.Add(_addButton);
            buttonPanel.Controls.Add(_updateButton);
            buttonPanel.Controls.Add(_deleteButton);
            buttonPanel.Controls.Add(_refreshButton);
            buttonPanel.Controls.Add(_loadReportButton);
            recordLayout.Controls.Add(buttonPanel, 0, 3);
            recordLayout.SetColumnSpan(buttonPanel, 6);

            recordPanel.Controls.Add(recordLayout);

            var recordGridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = Color.FromArgb(246, 248, 250) };
            recordGridPanel.Controls.Add(_recordsGrid);

            recordsTab.Controls.Add(recordGridPanel);
            recordsTab.Controls.Add(recordPanel);
        }

        /// <summary>
        /// 构建预算管理标签页。
        /// </summary>
        /// <param name="budgetTab">预算管理标签页对象。</param>
        private void BuildBudgetTab(TabPage budgetTab)
        {
            var budgetPanel = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(12), BackColor = Color.White };
            var budgetLayout = new TableLayoutPanel { ColumnCount = 6, RowCount = 2, Dock = DockStyle.Fill };
            ConfigureSixColumnLayout(budgetLayout);

            AddLabeledControl(budgetLayout, "分类：", _budgetCategoryCombo, 0, 0);
            AddLabeledControl(budgetLayout, "限额：", _budgetLimitNumeric, 2, 0);

            var budgetButtonPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            budgetButtonPanel.Controls.Add(_saveBudgetButton);
            budgetButtonPanel.Controls.Add(_deleteBudgetButton);
            budgetButtonPanel.Controls.Add(_refreshBudgetButton);
            budgetLayout.Controls.Add(budgetButtonPanel, 4, 0);
            budgetLayout.SetColumnSpan(budgetButtonPanel, 2);

            budgetPanel.Controls.Add(budgetLayout);

            var budgetGridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = Color.FromArgb(246, 248, 250) };
            budgetGridPanel.Controls.Add(_budgetGrid);

            budgetTab.Controls.Add(budgetGridPanel);
            budgetTab.Controls.Add(budgetPanel);
        }

        /// <summary>
        /// 构建统计分析标签页。
        /// </summary>
        /// <param name="analysisTab">统计分析标签页对象。</param>
        private void BuildAnalysisTab(TabPage analysisTab)
        {
            var analysisPanel = new Panel { Dock = DockStyle.Top, Height = 126, Padding = new Padding(12), BackColor = Color.White };
            var analysisLayout = new TableLayoutPanel { ColumnCount = 10, RowCount = 2, Dock = DockStyle.Fill };
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            analysisLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            analysisLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            analysisLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            _chartPeriodCombo.Items.Add("月度统计");
            _chartPeriodCombo.Items.Add("季度统计");
            _chartPeriodCombo.SelectedIndex = 0;

            analysisLayout.Controls.Add(new Label { Text = "统计范围：", TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 0);
            analysisLayout.Controls.Add(_chartPeriodCombo, 1, 0);
            analysisLayout.Controls.Add(new Label { Text = "汇总：", TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 2, 0);
            analysisLayout.Controls.Add(_analysisSummaryLabel, 3, 0);
            analysisLayout.SetColumnSpan(_analysisSummaryLabel, 7);

            analysisLayout.Controls.Add(new Label { Text = "时间段A：", TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 1);
            analysisLayout.Controls.Add(_compareStartOnePicker, 1, 1);
            analysisLayout.Controls.Add(new Label { Text = "至", TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Fill }, 2, 1);
            analysisLayout.Controls.Add(_compareEndOnePicker, 3, 1);
            analysisLayout.Controls.Add(new Label { Text = "时间段B：", TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 4, 1);
            analysisLayout.Controls.Add(_compareStartTwoPicker, 5, 1);
            analysisLayout.Controls.Add(new Label { Text = "至", TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Fill }, 6, 1);
            analysisLayout.Controls.Add(_compareEndTwoPicker, 7, 1);
            analysisLayout.Controls.Add(_comparePeriodButton, 8, 1);
            analysisLayout.Controls.Add(_compareResultLabel, 9, 1);

            analysisPanel.Controls.Add(analysisLayout);
            analysisTab.Controls.Add(_summaryChartPanel);
            analysisTab.Controls.Add(analysisPanel);
        }

        /// <summary>
        /// 构建财务报告标签页。
        /// </summary>
        /// <param name="reportTab">财务报告标签页对象。</param>
        private void BuildReportTab(TabPage reportTab)
        {
            var reportPanel = new Panel { Dock = DockStyle.Top, Height = 82, Padding = new Padding(18, 12, 18, 12), BackColor = Color.FromArgb(31, 41, 55) };
            var headerLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            headerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            headerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            var titleLabel = new Label { Text = "财务报告", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font(Font.FontFamily, 14F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            var subtitleLabel = new Label { Text = "报告页专注展示月报和周报；AI 咨询可在独立窗口中进行", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(209, 213, 219), TextAlign = ContentAlignment.MiddleLeft };
            _reportTypeCombo.Items.Add("月度报告");
            _reportTypeCombo.Items.Add("周总结报告");
            _reportTypeCombo.SelectedIndex = 0;
            _refreshReportButton.Width = 104;
            _refreshReportButton.Height = 34;
            _refreshReportButton.BackColor = Color.FromArgb(59, 130, 246);
            _openAssistantButton.Width = 104;
            _openAssistantButton.Height = 34;
            _openAssistantButton.BackColor = Color.FromArgb(130, 80, 223);
            headerLayout.Controls.Add(titleLabel, 0, 0);
            headerLayout.Controls.Add(subtitleLabel, 0, 1);
            headerLayout.Controls.Add(_reportTypeCombo, 1, 0);
            headerLayout.SetRowSpan(_reportTypeCombo, 2);
            headerLayout.Controls.Add(_refreshReportButton, 2, 0);
            headerLayout.SetRowSpan(_refreshReportButton, 2);
            headerLayout.Controls.Add(_openAssistantButton, 3, 0);
            headerLayout.SetRowSpan(_openAssistantButton, 2);
            reportPanel.Controls.Add(headerLayout);

            var reportHostPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 244, 249), Padding = new Padding(14) };
            var reportContentPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = Color.FromArgb(252, 253, 255) };
            reportContentPanel.Controls.Add(_reportBox);
            Panel reportCard = CreateCard("月度财务总结报告", "自动整理本月收支、预算状态和省钱建议；AI 咨询请点击右上角按钮", reportContentPanel);
            reportHostPanel.Controls.Add(reportCard);

            reportTab.Controls.Add(reportHostPanel);
            reportTab.Controls.Add(reportPanel);
        }

        /// <summary>
        /// 配置常用六列表格布局。
        /// </summary>
        /// <param name="layout">需要配置的 TableLayoutPanel。</param>
        private static void ConfigureSixColumnLayout(TableLayoutPanel layout)
        {
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

            for (int i = 0; i < layout.RowCount; i++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            }
        }

        /// <summary>
        /// 向布局中添加一组标签和控件。
        /// </summary>
        /// <param name="layout">目标布局。</param>
        /// <param name="labelText">标签文本。</param>
        /// <param name="control">被标注的控件。</param>
        /// <param name="labelColumn">标签所在列。</param>
        /// <param name="row">所在行。</param>
        private static void AddLabeledControl(TableLayoutPanel layout, string labelText, Control control, int labelColumn, int row)
        {
            layout.Controls.Add(new Label { Text = labelText, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, labelColumn, row);
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control, labelColumn + 1, row);
        }

        /// <summary>
        /// 绑定所有按钮、表格和筛选控件事件。
        /// </summary>
        private void BindEvents()
        {
            _recordsGrid.CellClick += RecordsGrid_CellClick;
            _budgetGrid.CellClick += BudgetGrid_CellClick;
            _summaryChartPanel.Paint += SummaryChartPanel_Paint;

            _addButton.Click += AddButton_Click;
            _updateButton.Click += UpdateButton_Click;
            _deleteButton.Click += DeleteButton_Click;
            _refreshButton.Click += RefreshButton_Click;
            _autoCategoryButton.Click += AutoCategoryButton_Click;
            _loadReportButton.Click += LoadReportButton_Click;

            _saveBudgetButton.Click += SaveBudgetButton_Click;
            _deleteBudgetButton.Click += DeleteBudgetButton_Click;
            _refreshBudgetButton.Click += RefreshBudgetButton_Click;
            _refreshReportButton.Click += RefreshReportButton_Click;
            _openAssistantButton.Click += OpenAssistantButton_Click;
            _reportTypeCombo.SelectedIndexChanged += ReportTypeCombo_SelectedIndexChanged;
            _comparePeriodButton.Click += ComparePeriodButton_Click;
            _compareStartOnePicker.ValueChanged += ComparePeriodPicker_ValueChanged;
            _compareEndOnePicker.ValueChanged += ComparePeriodPicker_ValueChanged;
            _compareStartTwoPicker.ValueChanged += ComparePeriodPicker_ValueChanged;
            _compareEndTwoPicker.ValueChanged += ComparePeriodPicker_ValueChanged;

            _typeFilterCombo.SelectedIndexChanged += FilterControl_Changed;
            _filterStartDatePicker.ValueChanged += FilterControl_Changed;
            _filterEndDatePicker.ValueChanged += FilterControl_Changed;
            _incomeRadio.CheckedChanged += IncomeExpenseRadio_CheckedChanged;
            _expenseRadio.CheckedChanged += IncomeExpenseRadio_CheckedChanged;
            _chartPeriodCombo.SelectedIndexChanged += ChartPeriodCombo_SelectedIndexChanged;
        }

        /// <summary>
        /// 加载所有分类相关下拉框。
        /// </summary>
        private void LoadCategories()
        {
            _loadingLists = true;
            LoadRecordCategoryCombo();
            LoadFilterCombo();
            LoadBudgetCategoryCombo();
            _loadingLists = false;
        }

        /// <summary>
        /// 根据当前收入/支出单选状态加载录入分类。
        /// </summary>
        private void LoadRecordCategoryCombo()
        {
            string current = _categoryCombo.Text;
            bool isIncome = _incomeRadio.Checked;
            List<CategoryItem> categories = _database.GetCategories(isIncome);

            _categoryCombo.Items.Clear();
            foreach (CategoryItem category in categories)
            {
                _categoryCombo.Items.Add(category.Name);
            }

            SelectComboTextOrFirst(_categoryCombo, current);
        }

        /// <summary>
        /// 加载记录筛选下拉框。
        /// </summary>
        private void LoadFilterCombo()
        {
            string current = _typeFilterCombo.SelectedItem?.ToString() ?? "全部";
            List<string> categories = _database.GetCategories()
                .Select(c => c.Name)
                .Distinct()
                .OrderBy(name => name)
                .ToList();

            _typeFilterCombo.Items.Clear();
            _typeFilterCombo.Items.Add("全部");
            _typeFilterCombo.Items.Add("收入");
            _typeFilterCombo.Items.Add("支出");
            foreach (string category in categories)
            {
                _typeFilterCombo.Items.Add(category);
            }

            SelectComboTextOrFirst(_typeFilterCombo, current);
        }

        /// <summary>
        /// 加载预算分类下拉框。
        /// </summary>
        private void LoadBudgetCategoryCombo()
        {
            string current = _budgetCategoryCombo.Text;
            List<CategoryItem> categories = _database.GetCategories(false);

            _budgetCategoryCombo.Items.Clear();
            foreach (CategoryItem category in categories)
            {
                _budgetCategoryCombo.Items.Add(category.Name);
            }

            SelectComboTextOrFirst(_budgetCategoryCombo, current);
        }

        /// <summary>
        /// 选择下拉框中的指定文本，找不到时选择第一项。
        /// </summary>
        /// <param name="comboBox">目标下拉框。</param>
        /// <param name="text">优先选择的文本。</param>
        private static void SelectComboTextOrFirst(ComboBox comboBox, string text)
        {
            if (!string.IsNullOrWhiteSpace(text) && comboBox.Items.Contains(text))
            {
                comboBox.SelectedItem = text;
            }
            else if (comboBox.Items.Count > 0)
            {
                comboBox.SelectedIndex = 0;
            }
            else
            {
                comboBox.Text = string.Empty;
            }
        }

        /// <summary>
        /// 加载并显示收支记录。
        /// </summary>
        private void LoadRecords()
        {
            DateTime start = _filterStartDatePicker.Value.Date;
            DateTime end = _filterEndDatePicker.Value.Date;
            NormalizeDateRange(ref start, ref end);

            string filter = _typeFilterCombo.SelectedItem?.ToString() ?? "全部";
            List<FinanceRecord> records = _database.GetRecords(start, end, filter);

            _recordsGrid.DataSource = records.Select(r => new
            {
                r.Id,
                日期 = r.Date.ToString("yyyy-MM-dd"),
                类型 = r.Type,
                分类 = r.Category,
                金额 = r.Amount,
                备注 = r.Note
            }).ToList();

            FormatGrid(_recordsGrid);
            UpdateChart();
        }

        /// <summary>
        /// 加载并显示预算设置和本月执行情况。
        /// </summary>
        private void LoadBudgets()
        {
            List<BudgetItem> budgets = _database.GetBudgets();
            List<FinanceRecord> monthRecords = GetMonthRecords(DateTime.Today);
            List<BudgetStatus> statuses = AIAnalyzer.GetBudgetStatuses(monthRecords, budgets);

            _budgetGrid.DataSource = budgets.Select(b =>
            {
                BudgetStatus status = statuses.FirstOrDefault(s => s.Category == b.Category) ?? new BudgetStatus { Category = b.Category, Limit = b.Limit };
                return new
                {
                    b.Id,
                    分类 = b.Category,
                    预算金额 = b.Limit,
                    本月已用 = status.Spent,
                    剩余 = status.Remaining,
                    使用率 = status.Limit <= 0 ? "0.0%" : status.UsageRate.ToString("P1"),
                    状态 = status.IsOverBudget ? "已超预算" : "预算内"
                };
            }).ToList();

            FormatGrid(_budgetGrid);
        }

        /// <summary>
        /// 统一格式化表格显示。
        /// </summary>
        /// <param name="grid">需要格式化的表格。</param>
        private static void FormatGrid(DataGridView grid)
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            if (grid.Columns.Contains("Id"))
            {
                grid.Columns["Id"].Visible = false;
            }

            grid.AutoResizeColumns();
        }

        /// <summary>
        /// 刷新统计图表。
        /// </summary>
        private void UpdateChart()
        {
            bool monthly = _chartPeriodCombo.SelectedIndex <= 0;
            int maxPeriods = monthly ? 12 : 8;
            List<FinanceRecord> records = _database.GetRecords(null, null, null);
            List<PeriodSummary> summaries = AIAnalyzer.AggregateByPeriod(records, monthly);

            if (summaries.Count > maxPeriods)
            {
                summaries = summaries.Skip(summaries.Count - maxPeriods).ToList();
            }

            _summaryChartPanel.Tag = summaries;
            UpdateAnalysisSummary(summaries, monthly);
            UpdatePeriodComparison();
            _summaryChartPanel.Invalidate();
        }

        /// <summary>
        /// 更新统计分析页顶部的汇总文案。
        /// </summary>
        /// <param name="summaries">图表使用的周期数据。</param>
        /// <param name="monthly">是否为月度统计。</param>
        private void UpdateAnalysisSummary(List<PeriodSummary> summaries, bool monthly)
        {
            decimal income = summaries.Sum(s => s.Income);
            decimal expense = summaries.Sum(s => s.Expense);
            decimal balance = income - expense;
            string scope = monthly ? "最近月度" : "最近季度";
            _analysisSummaryLabel.Text = $"{scope}统计：收入 {FormatMoney(income)}，支出 {FormatMoney(expense)}，结余 {FormatMoney(balance)}";
        }

        /// <summary>
        /// 根据两个任意时间段刷新收入、支出和结余对比。
        /// </summary>
        private void UpdatePeriodComparison()
        {
            DateTime firstStart = _compareStartOnePicker.Value.Date;
            DateTime firstEnd = _compareEndOnePicker.Value.Date;
            DateTime secondStart = _compareStartTwoPicker.Value.Date;
            DateTime secondEnd = _compareEndTwoPicker.Value.Date;
            NormalizeDateRange(ref firstStart, ref firstEnd);
            NormalizeDateRange(ref secondStart, ref secondEnd);

            PeriodSummary first = GetRangeSummary(firstStart, firstEnd, "A");
            PeriodSummary second = GetRangeSummary(secondStart, secondEnd, "B");

            decimal incomeDelta = second.Income - first.Income;
            decimal expenseDelta = second.Expense - first.Expense;
            decimal balanceDelta = second.Balance - first.Balance;

            _compareResultLabel.Text =
                $"B 相比 A：收入{FormatDelta(incomeDelta)}，支出{FormatDelta(expenseDelta)}，结余{FormatDelta(balanceDelta)}";
        }

        /// <summary>
        /// 获取指定时间段的收支汇总。
        /// </summary>
        /// <param name="start">开始日期。</param>
        /// <param name="end">结束日期。</param>
        /// <param name="label">时间段标签。</param>
        /// <returns>该时间段收入、支出和结余。</returns>
        private PeriodSummary GetRangeSummary(DateTime start, DateTime end, string label)
        {
            List<FinanceRecord> records = _database.GetRecords(start, end, null);
            return new PeriodSummary
            {
                PeriodLabel = label,
                Income = records.Where(r => r.IsIncome).Sum(r => r.Amount),
                Expense = records.Where(r => !r.IsIncome).Sum(r => r.Amount)
            };
        }

        /// <summary>
        /// 格式化时间段对比差额。
        /// </summary>
        /// <param name="delta">差额。</param>
        /// <returns>带正负方向的金额文本。</returns>
        private static string FormatDelta(decimal delta)
        {
            if (delta > 0)
            {
                return "+" + FormatMoney(delta);
            }

            if (delta < 0)
            {
                return "-" + FormatMoney(Math.Abs(delta));
            }

            return "无变化";
        }

        /// <summary>
        /// 绘制月度或季度收支柱状图。
        /// </summary>
        /// <param name="sender">图表面板。</param>
        /// <param name="e">绘图参数。</param>
        private void SummaryChartPanel_Paint(object sender, PaintEventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null)
            {
                return;
            }

            var summaries = panel.Tag as List<PeriodSummary>;
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(panel.BackColor);

            if (summaries == null || summaries.Count == 0)
            {
                DrawCenteredMessage(graphics, panel, "暂无收支数据，无法显示图表。");
                return;
            }

            Rectangle plot = GetPlotArea(panel);
            DrawChartTitleAndLegend(graphics, panel);
            DrawChartGrid(graphics, plot);
            DrawBars(graphics, plot, summaries);
        }

        /// <summary>
        /// 计算图表绘图区。
        /// </summary>
        /// <param name="panel">图表面板。</param>
        /// <returns>绘图区矩形。</returns>
        private static Rectangle GetPlotArea(Panel panel)
        {
            int left = 72;
            int top = 64;
            int right = 32;
            int bottom = 78;
            return new Rectangle(left, top, Math.Max(120, panel.Width - left - right), Math.Max(120, panel.Height - top - bottom));
        }

        /// <summary>
        /// 绘制图表标题和图例。
        /// </summary>
        /// <param name="graphics">绘图对象。</param>
        /// <param name="panel">图表面板。</param>
        private void DrawChartTitleAndLegend(Graphics graphics, Panel panel)
        {
            using (var titleFont = new Font(Font.FontFamily, 12F, FontStyle.Bold))
            using (var legendFont = new Font(Font.FontFamily, 9F))
            using (var incomeBrush = new SolidBrush(Color.FromArgb(33, 126, 201)))
            using (var expenseBrush = new SolidBrush(Color.FromArgb(218, 54, 51)))
            {
                graphics.DrawString("收支统计图", titleFont, Brushes.Black, 24, 22);

                int legendX = Math.Max(240, panel.Width - 260);
                graphics.FillRectangle(incomeBrush, legendX, 25, 14, 14);
                graphics.DrawString("收入", legendFont, Brushes.Black, legendX + 20, 23);
                graphics.FillRectangle(expenseBrush, legendX + 80, 25, 14, 14);
                graphics.DrawString("支出", legendFont, Brushes.Black, legendX + 100, 23);
            }
        }

        /// <summary>
        /// 绘制图表背景网格和坐标轴。
        /// </summary>
        /// <param name="graphics">绘图对象。</param>
        /// <param name="plot">绘图区。</param>
        private static void DrawChartGrid(Graphics graphics, Rectangle plot)
        {
            using (var gridPen = new Pen(Color.FromArgb(225, 228, 232), 1))
            using (var axisPen = new Pen(Color.FromArgb(87, 96, 106), 1))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Bottom - (plot.Height * i / 4);
                    graphics.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                }

                graphics.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
                graphics.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            }
        }

        /// <summary>
        /// 绘制收入和支出柱子。
        /// </summary>
        /// <param name="graphics">绘图对象。</param>
        /// <param name="plot">绘图区。</param>
        /// <param name="summaries">周期统计数据。</param>
        private void DrawBars(Graphics graphics, Rectangle plot, List<PeriodSummary> summaries)
        {
            decimal maxValue = summaries.SelectMany(s => new[] { s.Income, s.Expense }).DefaultIfEmpty(1).Max();
            if (maxValue <= 0)
            {
                maxValue = 1;
            }

            float groupWidth = plot.Width / (float)summaries.Count;
            float barWidth = Math.Max(8, Math.Min(34, groupWidth / 4));

            using (var incomeBrush = new SolidBrush(Color.FromArgb(33, 126, 201)))
            using (var expenseBrush = new SolidBrush(Color.FromArgb(218, 54, 51)))
            using (var font = new Font(Font.FontFamily, 8F))
            {
                for (int i = 0; i < summaries.Count; i++)
                {
                    PeriodSummary item = summaries[i];
                    float centerX = plot.Left + groupWidth * i + groupWidth / 2;
                    DrawSingleBar(graphics, plot, centerX - barWidth - 3, barWidth, item.Income, maxValue, incomeBrush);
                    DrawSingleBar(graphics, plot, centerX + 3, barWidth, item.Expense, maxValue, expenseBrush);
                    DrawPeriodLabels(graphics, plot, centerX, item, font);
                }
            }
        }

        /// <summary>
        /// 绘制单根柱子。
        /// </summary>
        /// <param name="graphics">绘图对象。</param>
        /// <param name="plot">绘图区。</param>
        /// <param name="x">柱子左侧 X 坐标。</param>
        /// <param name="width">柱子宽度。</param>
        /// <param name="value">柱子数值。</param>
        /// <param name="maxValue">最大数值。</param>
        /// <param name="brush">柱子颜色画刷。</param>
        private static void DrawSingleBar(Graphics graphics, Rectangle plot, float x, float width, decimal value, decimal maxValue, Brush brush)
        {
            float height = (float)((double)value / (double)maxValue * plot.Height);
            RectangleF rect = new RectangleF(x, plot.Bottom - height, width, height);
            graphics.FillRectangle(brush, rect);
            graphics.DrawRectangle(Pens.White, Rectangle.Round(rect));
        }

        /// <summary>
        /// 绘制周期标签和结余信息。
        /// </summary>
        /// <param name="graphics">绘图对象。</param>
        /// <param name="plot">绘图区。</param>
        /// <param name="centerX">当前周期中心位置。</param>
        /// <param name="item">周期统计数据。</param>
        /// <param name="font">文本字体。</param>
        private static void DrawPeriodLabels(Graphics graphics, Rectangle plot, float centerX, PeriodSummary item, Font font)
        {
            string label = item.PeriodLabel;
            string balance = "结余 " + item.Balance.ToString("F0", CultureInfo.InvariantCulture);
            SizeF labelSize = graphics.MeasureString(label, font);
            SizeF balanceSize = graphics.MeasureString(balance, font);
            Brush balanceBrush = item.Balance >= 0 ? Brushes.ForestGreen : Brushes.Firebrick;

            graphics.DrawString(label, font, Brushes.Black, centerX - labelSize.Width / 2, plot.Bottom + 8);
            graphics.DrawString(balance, font, balanceBrush, centerX - balanceSize.Width / 2, plot.Bottom + 28);
        }

        /// <summary>
        /// 在面板中央绘制提示文本。
        /// </summary>
        /// <param name="graphics">绘图对象。</param>
        /// <param name="panel">目标面板。</param>
        /// <param name="message">提示文本。</param>
        private void DrawCenteredMessage(Graphics graphics, Panel panel, string message)
        {
            using (var font = new Font(Font.FontFamily, 10F))
            {
                SizeF size = graphics.MeasureString(message, font);
                graphics.DrawString(message, font, Brushes.Gray, (panel.Width - size.Width) / 2, (panel.Height - size.Height) / 2);
            }
        }

        /// <summary>
        /// 刷新财务报告。
        /// </summary>
        private void UpdateReport()
        {
            List<FinanceRecord> records = _database.GetRecords(null, null, null);
            List<BudgetItem> budgets = _database.GetBudgets();
            bool weeklyReport = _reportTypeCombo != null && _reportTypeCombo.SelectedItem?.ToString() == "周总结报告";
            _reportBox.Text = weeklyReport
                ? AIAnalyzer.GenerateWeeklySummaryReport(records, budgets)
                : AIAnalyzer.GenerateSummaryReport(records, budgets);
        }

        /// <summary>
        /// 添加记录按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void AddButton_Click(object sender, EventArgs e)
        {
            if (!TryBuildRecordFromInput(0, out FinanceRecord record))
            {
                return;
            }

            _database.AddRecord(record);
            _selectedRecord = null;
            ClearRecordInputAfterSave();
            RefreshAllData();
            ShowSaveResult("已添加收支记录。", record);
        }

        /// <summary>
        /// 更新记录按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void UpdateButton_Click(object sender, EventArgs e)
        {
            if (_selectedRecord == null)
            {
                MessageBox.Show("请先选择要更新的记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!TryBuildRecordFromInput(_selectedRecord.Id, out FinanceRecord record))
            {
                return;
            }

            _database.UpdateRecord(record);
            _selectedRecord = record;
            RefreshAllData();
            ShowSaveResult("已更新收支记录。", record);
        }

        /// <summary>
        /// 删除记录按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void DeleteButton_Click(object sender, EventArgs e)
        {
            if (_selectedRecord == null)
            {
                MessageBox.Show("请先选择要删除的记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult result = MessageBox.Show("确认删除选中的收支记录吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                return;
            }

            _database.DeleteRecord(_selectedRecord.Id);
            _selectedRecord = null;
            RefreshAllData();
            MessageBox.Show("已删除收支记录。", "操作成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// 刷新记录按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void RefreshButton_Click(object sender, EventArgs e)
        {
            RefreshAllData();
        }

        /// <summary>
        /// AI 分类按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void AutoCategoryButton_Click(object sender, EventArgs e)
        {
            string text = string.IsNullOrWhiteSpace(_noteText.Text) ? _categoryCombo.Text : _noteText.Text;
            string category = _database.AutoClassifyCategory(text, _incomeRadio.Checked);
            SetComboText(_categoryCombo, category);
        }

        /// <summary>
        /// 生成报告按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void LoadReportButton_Click(object sender, EventArgs e)
        {
            UpdateReport();
            _tabControl.SelectedIndex = 3;
        }

        /// <summary>
        /// 保存预算按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void SaveBudgetButton_Click(object sender, EventArgs e)
        {
            string category = _budgetCategoryCombo.Text.Trim();
            decimal limit = _budgetLimitNumeric.Value;

            if (string.IsNullOrWhiteSpace(category) || limit <= 0)
            {
                MessageBox.Show("请输入有效预算分类和预算金额。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var budget = new BudgetItem
            {
                Id = _selectedBudget != null && _selectedBudget.Category == category ? _selectedBudget.Id : 0,
                Category = category,
                Limit = limit,
                IsIncome = false
            };

            _database.SaveBudget(budget);
            _selectedBudget = null;
            LoadCategories();
            LoadBudgets();
            UpdateReport();
            MessageBox.Show("预算已保存。", "操作成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// 删除预算按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void DeleteBudgetButton_Click(object sender, EventArgs e)
        {
            if (_selectedBudget == null)
            {
                MessageBox.Show("请先选择要删除的预算。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult result = MessageBox.Show("确认删除选中的预算设置吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                return;
            }

            _database.DeleteBudget(_selectedBudget.Id);
            _selectedBudget = null;
            LoadBudgets();
            UpdateReport();
            MessageBox.Show("预算已删除。", "操作成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// 刷新预算按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void RefreshBudgetButton_Click(object sender, EventArgs e)
        {
            LoadBudgets();
        }

        /// <summary>
        /// 刷新报告按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void RefreshReportButton_Click(object sender, EventArgs e)
        {
            UpdateReport();
        }

        /// <summary>
        /// 打开独立 AI 财务助手窗口。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void OpenAssistantButton_Click(object sender, EventArgs e)
        {
            if (_assistantWindow == null || _assistantWindow.IsDisposed)
            {
                _assistantWindow = new AIAssistantForm(_database, _financeAgent, _deepSeekAssistant);
                _assistantWindow.FormClosed += (closedSender, args) => _assistantWindow = null;
                _assistantWindow.Show(this);
                return;
            }

            if (_assistantWindow.WindowState == FormWindowState.Minimized)
            {
                _assistantWindow.WindowState = FormWindowState.Normal;
            }

            _assistantWindow.Activate();
        }

        /// <summary>
        /// 报告类型切换事件，支持月度报告和周总结报告。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void ReportTypeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateReport();
        }

        /// <summary>
        /// 时间段对比按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void ComparePeriodButton_Click(object sender, EventArgs e)
        {
            UpdatePeriodComparison();
        }

        /// <summary>
        /// 时间段对比选择器变化事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void ComparePeriodPicker_ValueChanged(object sender, EventArgs e)
        {
            UpdatePeriodComparison();
        }

        /// <summary>
        /// 筛选条件变化事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void FilterControl_Changed(object sender, EventArgs e)
        {
            if (_loadingLists)
            {
                return;
            }

            LoadRecords();
        }

        /// <summary>
        /// 收入/支出类型切换事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void IncomeExpenseRadio_CheckedChanged(object sender, EventArgs e)
        {
            if (_loadingLists || !_incomeRadio.Checked && !_expenseRadio.Checked)
            {
                return;
            }

            LoadRecordCategoryCombo();
        }

        /// <summary>
        /// 图表统计粒度切换事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void ChartPeriodCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateChart();
        }

        /// <summary>
        /// 收支表格单击事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">单元格事件参数。</param>
        private void RecordsGrid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = _recordsGrid.Rows[e.RowIndex];
            if (row.Cells["Id"].Value == null)
            {
                return;
            }

            int id = Convert.ToInt32(row.Cells["Id"].Value);
            LoadSelectedRecord(id);
        }

        /// <summary>
        /// 预算表格单击事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">单元格事件参数。</param>
        private void BudgetGrid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = _budgetGrid.Rows[e.RowIndex];
            if (row.Cells["Id"].Value == null)
            {
                return;
            }

            int id = Convert.ToInt32(row.Cells["Id"].Value);
            _selectedBudget = _database.GetBudgets().FirstOrDefault(b => b.Id == id);
            if (_selectedBudget == null)
            {
                return;
            }

            SetComboText(_budgetCategoryCombo, _selectedBudget.Category);
            _budgetLimitNumeric.Value = Math.Min(_budgetLimitNumeric.Maximum, Math.Max(_budgetLimitNumeric.Minimum, _selectedBudget.Limit));
        }

        /// <summary>
        /// 从输入区构建收支记录。
        /// </summary>
        /// <param name="recordId">记录主键，新增时为 0。</param>
        /// <param name="record">构建成功后的记录。</param>
        /// <returns>输入合法时返回 true。</returns>
        private bool TryBuildRecordFromInput(int recordId, out FinanceRecord record)
        {
            record = null;

            if (!decimal.TryParse(_amountText.Text.Trim(), out decimal amount) || amount <= 0)
            {
                MessageBox.Show("请输入有效金额。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            bool isIncome = _incomeRadio.Checked;
            string note = _noteText.Text.Trim();
            string selectedCategory = _categoryCombo.Text.Trim();

            if (string.IsNullOrWhiteSpace(note) && string.IsNullOrWhiteSpace(selectedCategory))
            {
                MessageBox.Show("请输入备注或分类，系统才能保存记录。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            string aiCategory = _database.AutoClassifyCategory(string.IsNullOrWhiteSpace(note) ? selectedCategory : note, isIncome);
            string category = ResolveCategory(selectedCategory, aiCategory, isIncome);

            record = new FinanceRecord
            {
                Id = recordId,
                Amount = amount,
                Type = isIncome ? "收入" : "支出",
                Category = category,
                Date = _recordDatePicker.Value.Date,
                Note = string.IsNullOrWhiteSpace(note) ? category : note,
                IsIncome = isIncome
            };

            return true;
        }

        /// <summary>
        /// 在用户选择分类和 AI 推断分类之间做合理取舍。
        /// </summary>
        /// <param name="selectedCategory">用户当前选择或输入的分类。</param>
        /// <param name="aiCategory">AI 推断分类。</param>
        /// <param name="isIncome">是否为收入。</param>
        /// <returns>最终用于保存的分类。</returns>
        private static string ResolveCategory(string selectedCategory, string aiCategory, bool isIncome)
        {
            string fallback = isIncome ? "其他收入" : "其他支出";

            if (string.IsNullOrWhiteSpace(selectedCategory))
            {
                return string.IsNullOrWhiteSpace(aiCategory) ? fallback : aiCategory;
            }

            if (aiCategory != fallback)
            {
                return aiCategory;
            }

            return selectedCategory;
        }

        /// <summary>
        /// 加载选中的收支记录到编辑区。
        /// </summary>
        /// <param name="id">记录主键。</param>
        private void LoadSelectedRecord(int id)
        {
            FinanceRecord record = _database.GetRecordById(id);
            if (record == null)
            {
                return;
            }

            _selectedRecord = record;
            _amountText.Text = record.Amount.ToString("F2", CultureInfo.InvariantCulture);
            _noteText.Text = record.Note;
            _recordDatePicker.Value = record.Date;

            if (record.IsIncome)
            {
                _incomeRadio.Checked = true;
            }
            else
            {
                _expenseRadio.Checked = true;
            }

            LoadRecordCategoryCombo();
            SetComboText(_categoryCombo, record.Category);
        }

        /// <summary>
        /// 保存后清理录入区中的临时内容。
        /// </summary>
        private void ClearRecordInputAfterSave()
        {
            _amountText.Clear();
            _noteText.Clear();
            _recordDatePicker.Value = DateTime.Today;
            LoadRecordCategoryCombo();
        }

        /// <summary>
        /// 刷新全部依赖数据。
        /// </summary>
        private void RefreshAllData()
        {
            LoadCategories();
            LoadRecords();
            LoadBudgets();
            UpdateReport();
        }

        /// <summary>
        /// 保存完成后显示结果，并在超预算时额外提醒。
        /// </summary>
        /// <param name="successMessage">基础成功消息。</param>
        /// <param name="record">刚保存的记录。</param>
        private void ShowSaveResult(string successMessage, FinanceRecord record)
        {
            string warning = BuildBudgetWarningMessage(record);
            if (string.IsNullOrWhiteSpace(warning))
            {
                MessageBox.Show(successMessage, "操作成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(successMessage + "\r\n\r\n" + warning, "预算提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// 根据刚保存的记录生成预算提醒。
        /// </summary>
        /// <param name="record">刚保存的记录。</param>
        /// <returns>提醒文本，无需提醒时返回空字符串。</returns>
        private string BuildBudgetWarningMessage(FinanceRecord record)
        {
            if (record.IsIncome)
            {
                return string.Empty;
            }

            List<FinanceRecord> monthRecords = GetMonthRecords(record.Date);
            List<BudgetItem> budgets = _database.GetBudgets();
            List<string> warnings = AIAnalyzer.GetBudgetWarnings(monthRecords, budgets)
                .Where(w => w.StartsWith(record.Category, StringComparison.Ordinal))
                .ToList();

            return warnings.Count == 0 ? string.Empty : string.Join("\r\n", warnings);
        }

        /// <summary>
        /// 获取指定日期所在自然月的记录。
        /// </summary>
        /// <param name="date">目标日期。</param>
        /// <returns>该自然月内的记录列表。</returns>
        private List<FinanceRecord> GetMonthRecords(DateTime date)
        {
            DateTime start = new DateTime(date.Year, date.Month, 1);
            DateTime end = start.AddMonths(1).AddDays(-1);
            return _database.GetRecords(start, end, null);
        }

        /// <summary>
        /// 当开始日期晚于结束日期时交换两者。
        /// </summary>
        /// <param name="start">开始日期。</param>
        /// <param name="end">结束日期。</param>
        private static void NormalizeDateRange(ref DateTime start, ref DateTime end)
        {
            if (start <= end)
            {
                return;
            }

            DateTime temp = start;
            start = end;
            end = temp;
        }

        /// <summary>
        /// 设置下拉框文本，必要时临时加入选项。
        /// </summary>
        /// <param name="comboBox">目标下拉框。</param>
        /// <param name="text">需要显示的文本。</param>
        private static void SetComboText(ComboBox comboBox, string text)
        {
            if (!comboBox.Items.Contains(text))
            {
                comboBox.Items.Add(text);
            }

            comboBox.SelectedItem = text;
            comboBox.Text = text;
        }

        /// <summary>
        /// 使用中文区域格式化金额。
        /// </summary>
        /// <param name="amount">金额。</param>
        /// <returns>人民币金额文本。</returns>
        private static string FormatMoney(decimal amount)
        {
            return string.Format(CultureInfo.GetCultureInfo("zh-CN"), "{0:C}", amount);
        }
    }
}
