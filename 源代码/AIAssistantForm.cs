using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FinanceManager
{
    /// <summary>
    /// 独立 AI 财务助手窗口，用于承载 DeepSeek / 本地 Agent 咨询对话。
    /// </summary>
    public class AIAssistantForm : Form
    {
        /// <summary>
        /// 数据库访问对象，每次发送问题时读取最新账本数据。
        /// </summary>
        private readonly FinanceDatabase _database;

        /// <summary>
        /// 本地兜底 Agent。
        /// </summary>
        private readonly FinanceAgent _financeAgent;

        /// <summary>
        /// DeepSeek 在线助手。
        /// </summary>
        private readonly DeepSeekFinanceAssistant _deepSeekAssistant;

        /// <summary>
        /// 聊天记录气泡容器。
        /// </summary>
        private readonly FlowLayoutPanel _chatHistoryPanel;

        /// <summary>
        /// 用户问题输入框。
        /// </summary>
        private readonly TextBox _chatInputText;

        /// <summary>
        /// 助手模式选择框。
        /// </summary>
        private readonly ComboBox _assistantModeCombo;

        /// <summary>
        /// 设置 DeepSeek API Key 按钮。
        /// </summary>
        private readonly Button _setDeepSeekKeyButton;

        /// <summary>
        /// 发送按钮。
        /// </summary>
        private readonly Button _sendChatButton;

        /// <summary>
        /// 当前助手状态提示。
        /// </summary>
        private readonly Label _assistantStatusLabel;

        /// <summary>
        /// 用户本次运行中输入的 DeepSeek API Key，只保存在当前窗口内存。
        /// </summary>
        private string _deepSeekApiKey = string.Empty;

        /// <summary>
        /// 发送保护开关，避免重复请求。
        /// </summary>
        private bool _chatSending;

        /// <summary>
        /// 创建独立 AI 咨询窗口。
        /// </summary>
        /// <param name="database">数据库对象。</param>
        /// <param name="financeAgent">本地 Agent。</param>
        /// <param name="deepSeekAssistant">DeepSeek 助手。</param>
        public AIAssistantForm(FinanceDatabase database, FinanceAgent financeAgent, DeepSeekFinanceAssistant deepSeekAssistant)
        {
            _database = database;
            _financeAgent = financeAgent;
            _deepSeekAssistant = deepSeekAssistant;

            Text = "AI 财务助手咨询";
            Size = new Size(920, 680);
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(239, 244, 249);

            _chatHistoryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(252, 253, 255),
                Padding = new Padding(12)
            };
            _chatInputText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 10F), PlaceholderText = "输入你的财务问题，例如：帮我分析这个月哪里能省钱" };
            _assistantModeCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 132 };
            _setDeepSeekKeyButton = CreateButton("设置Key", Color.FromArgb(75, 85, 99), 86);
            _sendChatButton = CreateButton("发送", Color.FromArgb(130, 80, 223), 92);
            _assistantStatusLabel = new Label { AutoSize = false, Width = 340, Height = 28, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(75, 85, 99) };

            BuildUI();
            BindEvents();
            UpdateAssistantStatus();
            AppendChatMessage("本地 Agent", "你好，我是独立 AI 财务助手。你可以直接使用本地 Agent，也可以切换 DeepSeek 并输入自己的 API Key。");
        }

        /// <summary>
        /// 搭建窗口布局。
        /// </summary>
        private void BuildUI()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(14) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            var modePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Padding = new Padding(10, 8, 10, 6) };
            _assistantModeCombo.Items.Add("本地 Agent");
            _assistantModeCombo.Items.Add("DeepSeek");
            _assistantModeCombo.SelectedIndex = 0;
            modePanel.Controls.Add(new Label { Text = "AI模式：", AutoSize = false, Width = 68, Height = 28, TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(55, 65, 81) });
            modePanel.Controls.Add(_assistantModeCombo);
            modePanel.Controls.Add(_setDeepSeekKeyButton);
            modePanel.Controls.Add(_assistantStatusLabel);

            var chatPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 8), BackColor = Color.FromArgb(239, 244, 249) };
            chatPanel.Controls.Add(_chatHistoryPanel);

            var quickPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
            foreach (string question in new[] { "本周总结", "本周和上周对比", "我这个月花得多吗？", "预算怎么设？", "下个月怎么省钱？" })
            {
                Button button = CreateQuickQuestionButton(question);
                button.Click += (sender, e) =>
                {
                    _chatInputText.Text = question;
                    AskFinanceChat();
                };
                quickPanel.Controls.Add(button);
            }

            var inputLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            inputLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            inputLayout.Controls.Add(_chatInputText, 0, 0);
            inputLayout.Controls.Add(_sendChatButton, 1, 0);

            root.Controls.Add(modePanel, 0, 0);
            root.Controls.Add(chatPanel, 0, 1);
            root.Controls.Add(quickPanel, 0, 2);
            root.Controls.Add(inputLayout, 0, 3);
            Controls.Add(root);
        }

        /// <summary>
        /// 绑定窗口事件。
        /// </summary>
        private void BindEvents()
        {
            _assistantModeCombo.SelectedIndexChanged += AssistantModeCombo_SelectedIndexChanged;
            _setDeepSeekKeyButton.Click += SetDeepSeekKeyButton_Click;
            _sendChatButton.Click += SendChatButton_Click;
            _chatInputText.KeyDown += ChatInputText_KeyDown;
            _chatHistoryPanel.Resize += ChatHistoryPanel_Resize;
        }

        /// <summary>
        /// 创建统一按钮。
        /// </summary>
        /// <param name="text">按钮文本。</param>
        /// <param name="color">背景色。</param>
        /// <param name="width">按钮宽度。</param>
        /// <returns>按钮。</returns>
        private static Button CreateButton(string text, Color color, int width)
        {
            return new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                Margin = new Padding(4, 0, 4, 0),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
        }

        /// <summary>
        /// 创建快捷问题按钮。
        /// </summary>
        /// <param name="text">问题文本。</param>
        /// <returns>按钮。</returns>
        private static Button CreateQuickQuestionButton(string text)
        {
            return new Button
            {
                Text = text,
                Height = 30,
                Width = 142,
                Margin = new Padding(0, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(238, 242, 255),
                ForeColor = Color.FromArgb(67, 56, 202)
            };
        }

        /// <summary>
        /// AI 模式切换事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void AssistantModeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsDeepSeekMode() && string.IsNullOrWhiteSpace(_deepSeekApiKey))
            {
                if (!PromptForDeepSeekKey())
                {
                    _assistantModeCombo.SelectedItem = "本地 Agent";
                    MessageBox.Show("未输入 DeepSeek API Key，已切换为本地 Agent。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }

            UpdateAssistantStatus();
        }

        /// <summary>
        /// 设置 DeepSeek Key 按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void SetDeepSeekKeyButton_Click(object sender, EventArgs e)
        {
            if (PromptForDeepSeekKey())
            {
                _assistantModeCombo.SelectedItem = "DeepSeek";
                UpdateAssistantStatus();
                MessageBox.Show("DeepSeek API Key 已在本次运行中启用，不会写入代码、数据库或配置文件。", "设置成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// 发送按钮事件。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void SendChatButton_Click(object sender, EventArgs e)
        {
            AskFinanceChat();
        }

        /// <summary>
        /// 输入框键盘事件，按 Enter 发送。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">键盘事件参数。</param>
        private void ChatInputText_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.SuppressKeyPress = true;
            AskFinanceChat();
        }

        /// <summary>
        /// 聊天区尺寸变化时重新布局气泡。
        /// </summary>
        /// <param name="sender">事件来源。</param>
        /// <param name="e">事件参数。</param>
        private void ChatHistoryPanel_Resize(object sender, EventArgs e)
        {
            foreach (Control control in _chatHistoryPanel.Controls)
            {
                if (control is Panel row && row.Controls.Count > 0 && row.Tag is bool isUser)
                {
                    LayoutChatBubbleRow(row, row.Controls[0], isUser);
                }
            }
        }

        /// <summary>
        /// 发送问题并追加 AI 回答。
        /// </summary>
        private async void AskFinanceChat()
        {
            if (_chatSending)
            {
                return;
            }

            string question = _chatInputText.Text.Trim();
            if (string.IsNullOrWhiteSpace(question))
            {
                MessageBox.Show("请输入要咨询的问题。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<FinanceRecord> records = _database.GetRecords(null, null, null);
            List<BudgetItem> budgets = _database.GetBudgets();
            bool useDeepSeek = IsDeepSeekMode() && EnsureDeepSeekKeyForChat();

            AppendChatMessage("我", question);
            _chatInputText.Clear();

            _chatSending = true;
            _sendChatButton.Enabled = false;
            _chatInputText.Enabled = false;
            _sendChatButton.Text = "思考中";

            try
            {
                if (useDeepSeek)
                {
                    DeepSeekAssistantResult result = await _deepSeekAssistant.ReplyAsync(records, budgets, question, _deepSeekApiKey);
                    if (result.Succeeded)
                    {
                        AppendChatMessage("DeepSeek", result.Answer);
                    }
                    else
                    {
                        string localAnswer = _financeAgent.Reply(records, budgets, question);
                        AppendChatMessage("本地 Agent", "DeepSeek 暂时不可用，已自动切换为本地 Agent。\r\n原因：" + result.ErrorMessage + "\r\n\r\n" + localAnswer);
                    }
                }
                else
                {
                    AppendChatMessage("本地 Agent", _financeAgent.Reply(records, budgets, question));
                }
            }
            finally
            {
                _chatSending = false;
                _sendChatButton.Enabled = true;
                _chatInputText.Enabled = true;
                _sendChatButton.Text = "发送";
                _chatInputText.Focus();
                UpdateAssistantStatus();
            }
        }

        /// <summary>
        /// 判断当前是否为 DeepSeek 模式。
        /// </summary>
        /// <returns>DeepSeek 模式返回 true。</returns>
        private bool IsDeepSeekMode()
        {
            return _assistantModeCombo.SelectedItem?.ToString() == "DeepSeek";
        }

        /// <summary>
        /// 确保 DeepSeek Key 可用，不可用时回退本地 Agent。
        /// </summary>
        /// <returns>可以调用 DeepSeek 时返回 true。</returns>
        private bool EnsureDeepSeekKeyForChat()
        {
            if (!IsDeepSeekMode())
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(_deepSeekApiKey))
            {
                return true;
            }

            if (PromptForDeepSeekKey())
            {
                UpdateAssistantStatus();
                return true;
            }

            _assistantModeCombo.SelectedItem = "本地 Agent";
            UpdateAssistantStatus();
            return false;
        }

        /// <summary>
        /// 弹出 DeepSeek API Key 输入窗口。
        /// </summary>
        /// <returns>输入有效 Key 时返回 true。</returns>
        private bool PromptForDeepSeekKey()
        {
            using (var dialog = new Form())
            {
                dialog.Text = "设置 DeepSeek API Key";
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.ClientSize = new Size(520, 178);
                dialog.Font = Font;

                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(14) };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

                var infoLabel = new Label
                {
                    Text = "请输入你自己的 DeepSeek API Key。Key 只保存在本次程序运行内存中，不会写入代码、数据库或文档。",
                    Dock = DockStyle.Fill,
                    ForeColor = Color.FromArgb(55, 65, 81),
                    TextAlign = ContentAlignment.MiddleLeft
                };
                layout.Controls.Add(infoLabel, 0, 0);
                layout.SetColumnSpan(infoLabel, 2);

                var keyBox = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true, Text = _deepSeekApiKey };
                layout.Controls.Add(keyBox, 0, 1);
                layout.SetColumnSpan(keyBox, 2);

                var tipLabel = new Label
                {
                    Text = "取消或留空时，系统会继续使用本地 Agent。",
                    Dock = DockStyle.Fill,
                    ForeColor = Color.FromArgb(107, 114, 128),
                    TextAlign = ContentAlignment.MiddleLeft
                };
                layout.Controls.Add(tipLabel, 0, 2);
                layout.SetColumnSpan(tipLabel, 2);

                var cancelButton = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill };
                var okButton = new Button
                {
                    Text = "确定",
                    DialogResult = DialogResult.OK,
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(33, 126, 201),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                layout.Controls.Add(cancelButton, 0, 3);
                layout.Controls.Add(okButton, 1, 3);

                dialog.AcceptButton = okButton;
                dialog.CancelButton = cancelButton;
                dialog.Controls.Add(layout);

                DialogResult result = dialog.ShowDialog(this);
                string key = keyBox.Text.Trim();
                if (result != DialogResult.OK || string.IsNullOrWhiteSpace(key))
                {
                    return false;
                }

                _deepSeekApiKey = key;
                return true;
            }
        }

        /// <summary>
        /// 刷新助手模式状态。
        /// </summary>
        private void UpdateAssistantStatus()
        {
            if (IsDeepSeekMode())
            {
                _assistantStatusLabel.Text = string.IsNullOrWhiteSpace(_deepSeekApiKey)
                    ? "DeepSeek：未设置 Key"
                    : "DeepSeek：Key 已在本次运行中启用";
                return;
            }

            _assistantStatusLabel.Text = "本地 Agent：无需 Key，离线可用";
        }

        /// <summary>
        /// 追加一条聊天消息。
        /// </summary>
        /// <param name="speaker">发言人。</param>
        /// <param name="message">消息内容。</param>
        private void AppendChatMessage(string speaker, string message)
        {
            bool isUser = speaker == "我";
            string bubbleText = $"[{DateTime.Now:HH:mm}] {(isUser ? "我" : speaker)}\r\n{message}";

            var row = new Panel
            {
                BackColor = _chatHistoryPanel.BackColor,
                Margin = new Padding(0, 0, 0, 8),
                Tag = isUser
            };

            var bubble = new Label
            {
                Text = bubbleText,
                AutoSize = false,
                Padding = new Padding(12, 9, 12, 9),
                Font = new Font("Microsoft YaHei UI", 9.5F),
                BackColor = isUser ? Color.FromArgb(59, 130, 246) : Color.FromArgb(238, 242, 255),
                ForeColor = isUser ? Color.White : Color.FromArgb(31, 41, 55)
            };

            row.Controls.Add(bubble);
            _chatHistoryPanel.Controls.Add(row);
            LayoutChatBubbleRow(row, bubble, isUser);
            _chatHistoryPanel.ScrollControlIntoView(row);
        }

        /// <summary>
        /// 根据窗口宽度布局左右气泡。
        /// </summary>
        /// <param name="row">气泡行。</param>
        /// <param name="bubble">气泡控件。</param>
        /// <param name="isUser">是否为用户。</param>
        private void LayoutChatBubbleRow(Panel row, Control bubble, bool isUser)
        {
            int rowWidth = Math.Max(280, _chatHistoryPanel.ClientSize.Width - 30);
            int maxBubbleWidth = Math.Max(230, (int)(rowWidth * 0.72));
            Size measured = TextRenderer.MeasureText(
                bubble.Text,
                bubble.Font,
                new Size(maxBubbleWidth - 24, int.MaxValue),
                TextFormatFlags.WordBreak);

            int bubbleWidth = Math.Min(maxBubbleWidth, Math.Max(190, measured.Width + 30));
            int bubbleHeight = measured.Height + 26;

            row.Width = rowWidth;
            row.Height = bubbleHeight + 16;
            bubble.Size = new Size(bubbleWidth, bubbleHeight);
            bubble.Location = isUser
                ? new Point(rowWidth - bubbleWidth - 8, 8)
                : new Point(8, 8);
        }
    }
}
