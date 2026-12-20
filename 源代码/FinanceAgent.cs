using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace FinanceManager
{
    /// <summary>
    /// 本地财务 Agent，负责理解用户问题、选择工具并组织最终回答。
    /// </summary>
    public class FinanceAgent
    {
        /// <summary>
        /// 最近一次用户问题，用于承接追问。
        /// </summary>
        private string _lastQuestion = string.Empty;

        /// <summary>
        /// 最近一次 Agent 回答，用于承接追问。
        /// </summary>
        private string _lastAnswer = string.Empty;

        /// <summary>
        /// 回答用户的财务咨询问题。
        /// </summary>
        /// <param name="records">全部收支记录。</param>
        /// <param name="budgets">全部预算设置。</param>
        /// <param name="question">用户自然语言问题。</param>
        /// <returns>Agent 组织后的回答。</returns>
        public string Reply(List<FinanceRecord> records, List<BudgetItem> budgets, string question)
        {
            records = records ?? new List<FinanceRecord>();
            budgets = budgets ?? new List<BudgetItem>();
            question = question?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(question))
            {
                return "可以问我：本周总结、本周和上周对比、预算怎么设、餐饮花了多少、接下来怎么控制。";
            }

            if (records.Count == 0)
            {
                return "我还没有账本数据可以分析。你先添加几条收入和支出，我就能生成周报、月报、预算提醒和消费建议。";
            }

            AgentIntent intent = DetectIntent(question);
            string answer = ExecuteIntent(intent, records, budgets, question);
            _lastQuestion = question;
            _lastAnswer = answer;
            return answer;
        }

        /// <summary>
        /// 判断用户问题属于哪类财务任务。
        /// </summary>
        /// <param name="question">用户问题。</param>
        /// <returns>Agent 意图。</returns>
        private AgentIntent DetectIntent(string question)
        {
            string text = Normalize(question);

            if (ContainsAny(text, "继续", "详细", "展开", "再说", "为什么"))
            {
                return AgentIntent.FollowUp;
            }

            if (ContainsAny(text, "周总结", "周报", "本周报告", "上周报告", "周财政报告", "周财务报告"))
            {
                return AgentIntent.WeeklyReport;
            }

            if (ContainsAny(text, "月总结", "月报", "本月报告", "上月报告", "月度报告"))
            {
                return AgentIntent.MonthlyReport;
            }

            if (ContainsAny(text, "对比", "趋势", "比上周", "比上月", "变化", "增长", "下降"))
            {
                return AgentIntent.Compare;
            }

            if (ContainsAny(text, "预算", "超支", "超预算", "限额", "规划"))
            {
                return AgentIntent.Budget;
            }

            if (ContainsAny(text, "省钱", "怎么控制", "怎么改善", "建议", "优化", "接下来", "下周"))
            {
                return AgentIntent.ActionPlan;
            }

            if (ContainsAny(text, "餐饮", "交通", "娱乐", "购物", "住房", "医疗", "学习", "日用", "工资", "奖金", "收入", "支出", "花了多少", "多少钱"))
            {
                return AgentIntent.Query;
            }

            return AgentIntent.Diagnosis;
        }

        /// <summary>
        /// 根据意图调用对应工具。
        /// </summary>
        /// <param name="intent">识别出的意图。</param>
        /// <param name="records">全部收支记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <param name="question">用户问题。</param>
        /// <returns>回答文本。</returns>
        private string ExecuteIntent(AgentIntent intent, List<FinanceRecord> records, List<BudgetItem> budgets, string question)
        {
            switch (intent)
            {
                case AgentIntent.WeeklyReport:
                    return WithAgentPrefix("我已调用【周总结工具】。", AIAnalyzer.GenerateWeeklySummaryReport(records, budgets));
                case AgentIntent.MonthlyReport:
                    return WithAgentPrefix("我已调用【月度报告工具】。", AIAnalyzer.GenerateSummaryReport(records, budgets));
                case AgentIntent.Compare:
                    return BuildCompareAnswer(records, question);
                case AgentIntent.Budget:
                    return BuildBudgetAnswer(records, budgets, question);
                case AgentIntent.ActionPlan:
                    return BuildActionPlanAnswer(records, budgets, question);
                case AgentIntent.Query:
                    return BuildQueryAnswer(records, budgets, question);
                case AgentIntent.FollowUp:
                    return BuildFollowUpAnswer(records, budgets);
                default:
                    return BuildDiagnosisAnswer(records, budgets, question);
            }
        }

        /// <summary>
        /// 生成账本查询回答，支持收入、支出和具体分类。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <param name="question">用户问题。</param>
        /// <returns>查询回答。</returns>
        private string BuildQueryAnswer(List<FinanceRecord> records, List<BudgetItem> budgets, string question)
        {
            AgentPeriod period = ResolvePeriod(records, question);
            List<FinanceRecord> periodRecords = FilterByPeriod(records, period);
            string category = DetectCategory(question, records, budgets);
            string text = Normalize(question);

            if (!string.IsNullOrWhiteSpace(category))
            {
                decimal income = periodRecords.Where(r => r.IsIncome && r.Category == category).Sum(r => r.Amount);
                decimal expense = periodRecords.Where(r => !r.IsIncome && r.Category == category).Sum(r => r.Amount);
                int count = periodRecords.Count(r => r.Category == category);
                BudgetItem budget = budgets.FirstOrDefault(b => !b.IsIncome && b.Category == category);
                string budgetText = budget == null ? "当前未设置预算" : $"预算 {FormatMoney(budget.Limit)}，使用率 {(budget.Limit <= 0 ? 0 : expense / budget.Limit):P1}";
                return WithAgentPrefix("我已调用【分类查询工具】。", $"{period.Label}{category}：收入 {FormatMoney(income)}，支出 {FormatMoney(expense)}，共 {count} 条记录；{budgetText}。");
            }

            if (ContainsAny(text, "收入", "工资", "奖金", "进账"))
            {
                decimal income = periodRecords.Where(r => r.IsIncome).Sum(r => r.Amount);
                string detail = BuildTopCategoryText(periodRecords, true);
                return WithAgentPrefix("我已调用【收入查询工具】。", $"{period.Label}收入合计 {FormatMoney(income)}。{detail}");
            }

            decimal totalExpense = periodRecords.Where(r => !r.IsIncome).Sum(r => r.Amount);
            string topText = BuildTopCategoryText(periodRecords, false);
            return WithAgentPrefix("我已调用【支出查询工具】。", $"{period.Label}支出合计 {FormatMoney(totalExpense)}。{topText}");
        }

        /// <summary>
        /// 生成周或月趋势对比回答。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="question">用户问题。</param>
        /// <returns>对比回答。</returns>
        private string BuildCompareAnswer(List<FinanceRecord> records, string question)
        {
            string text = Normalize(question);
            bool weekly = ContainsAny(text, "周", "星期", "本周", "上周");
            DateTime currentStart = weekly ? GetWeekStart(DateTime.Today) : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            DateTime currentEnd = weekly ? currentStart.AddDays(7) : currentStart.AddMonths(1);
            DateTime previousStart = weekly ? currentStart.AddDays(-7) : currentStart.AddMonths(-1);
            DateTime previousEnd = currentStart;
            string currentLabel = weekly ? "本周" : "本月";
            string previousLabel = weekly ? "上周" : "上月";

            PeriodSummary current = Summarize(records, currentStart, currentEnd, currentLabel);
            PeriodSummary previous = Summarize(records, previousStart, previousEnd, previousLabel);
            decimal incomeDelta = current.Income - previous.Income;
            decimal expenseDelta = current.Expense - previous.Expense;
            decimal balanceDelta = current.Balance - previous.Balance;
            string topChange = BuildTopChangeText(records, currentStart, currentEnd, previousStart, previousEnd, currentLabel, previousLabel);

            var builder = new StringBuilder();
            builder.AppendLine($"{currentLabel} vs {previousLabel}");
            builder.AppendLine($"收入：{FormatMoney(current.Income)}，较{previousLabel}{FormatDelta(incomeDelta)}。");
            builder.AppendLine($"支出：{FormatMoney(current.Expense)}，较{previousLabel}{FormatDelta(expenseDelta)}。");
            builder.AppendLine($"结余：{FormatMoney(current.Balance)}，较{previousLabel}{FormatDelta(balanceDelta)}。");
            builder.AppendLine(topChange);
            return WithAgentPrefix("我已调用【趋势对比工具】。", builder.ToString());
        }

        /// <summary>
        /// 生成预算检查或预算规划回答。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <param name="question">用户问题。</param>
        /// <returns>预算回答。</returns>
        private string BuildBudgetAnswer(List<FinanceRecord> records, List<BudgetItem> budgets, string question)
        {
            AgentPeriod period = ResolvePeriod(records, question);
            List<FinanceRecord> periodRecords = FilterByPeriod(records, period);
            List<BudgetStatus> statuses = AIAnalyzer.GetBudgetStatuses(periodRecords, budgets);

            if (statuses.Count == 0)
            {
                return WithAgentPrefix("我已调用【预算检查工具】。", "当前还没有支出预算。建议先给餐饮、交通、娱乐、购物设置预算。");
            }

            var builder = new StringBuilder();
            foreach (BudgetStatus status in statuses)
            {
                string state = status.IsOverBudget ? "已超预算" : "预算内";
                builder.AppendLine($"- {status.Category}：{state}，已用 {FormatMoney(status.Spent)} / {FormatMoney(status.Limit)}，使用率 {status.UsageRate:P1}。");
            }

            builder.AppendLine();
            builder.AppendLine("Agent 建议：预算不要只看总额，优先把使用率最高的 1-2 个分类设为管控重点。");
            return WithAgentPrefix("我已调用【预算检查工具】。", builder.ToString());
        }

        /// <summary>
        /// 生成行动计划回答。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <param name="question">用户问题。</param>
        /// <returns>行动建议回答。</returns>
        private string BuildActionPlanAnswer(List<FinanceRecord> records, List<BudgetItem> budgets, string question)
        {
            AgentPeriod period = ResolvePeriod(records, question);
            List<FinanceRecord> periodRecords = FilterByPeriod(records, period);
            List<CategoryTotal> expenses = GetCategoryTotals(periodRecords, false);
            List<BudgetStatus> statuses = AIAnalyzer.GetBudgetStatuses(periodRecords, budgets);
            var overBudgets = statuses.Where(s => s.IsOverBudget).ToList();
            var builder = new StringBuilder();

            if (expenses.Count == 0)
            {
                builder.AppendLine("当前周期还没有支出记录。先保持每日记账，积累数据后我能给出更准建议。");
                return WithAgentPrefix("我已调用【行动计划工具】。", builder.ToString());
            }

            if (overBudgets.Count > 0)
            {
                builder.AppendLine($"1. 先暂停 {string.Join("、", overBudgets.Select(s => s.Category))} 的非必要消费，因为它们已经超预算。");
            }
            else
            {
                builder.AppendLine($"1. 优先控制 {expenses[0].Category}，这是{period.Label}最高支出分类。");
            }

            if (expenses.Count > 1)
            {
                builder.AppendLine($"2. 第二关注 {expenses[1].Category}，可以设置比当前支出低 10%-15% 的小目标。");
            }

            decimal income = periodRecords.Where(r => r.IsIncome).Sum(r => r.Amount);
            decimal expense = periodRecords.Where(r => !r.IsIncome).Sum(r => r.Amount);
            if (income > 0 && expense / income > 0.7m)
            {
                builder.AppendLine("3. 支出占收入偏高，本周先不新增大额消费，把支出控制在必要项目。");
            }
            else
            {
                builder.AppendLine("3. 当前压力可控，可以把结余优先留作储蓄或应急金。");
            }

            return WithAgentPrefix("我已调用【行动计划工具】。", builder.ToString());
        }

        /// <summary>
        /// 生成综合财务诊断回答。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <param name="question">用户问题。</param>
        /// <returns>综合诊断回答。</returns>
        private string BuildDiagnosisAnswer(List<FinanceRecord> records, List<BudgetItem> budgets, string question)
        {
            AgentPeriod period = ResolvePeriod(records, question);
            List<FinanceRecord> periodRecords = FilterByPeriod(records, period);
            decimal income = periodRecords.Where(r => r.IsIncome).Sum(r => r.Amount);
            decimal expense = periodRecords.Where(r => !r.IsIncome).Sum(r => r.Amount);
            decimal balance = income - expense;
            decimal ratio = income <= 0 ? 0 : expense / income;
            List<CategoryTotal> expenses = GetCategoryTotals(periodRecords, false);
            string status = balance < 0 || ratio >= 0.85m ? "偏紧，需要主动控制" : ratio >= 0.6m ? "基本可控，但有优化空间" : "比较健康";

            var builder = new StringBuilder();
            builder.AppendLine($"{period.Label}财务状态：{status}。");
            builder.AppendLine($"收入 {FormatMoney(income)}，支出 {FormatMoney(expense)}，结余 {FormatMoney(balance)}。");
            if (expenses.Count > 0)
            {
                builder.AppendLine($"主要压力来自 {expenses[0].Category}，金额 {FormatMoney(expenses[0].Total)}。");
            }
            builder.AppendLine("可以继续问我“本周总结”“预算怎么设”“继续展开”。");
            return WithAgentPrefix("我已调用【综合诊断工具】。", builder.ToString());
        }

        /// <summary>
        /// 承接上一轮结果生成追问回答。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <returns>追问回答。</returns>
        private string BuildFollowUpAnswer(List<FinanceRecord> records, List<BudgetItem> budgets)
        {
            if (string.IsNullOrWhiteSpace(_lastAnswer))
            {
                return BuildDiagnosisAnswer(records, budgets, "帮我分析一下");
            }

            var builder = new StringBuilder();
            builder.AppendLine("我根据上一轮结果继续展开：");
            builder.AppendLine();
            builder.AppendLine(_lastAnswer);
            builder.AppendLine();
            builder.AppendLine("下一步可以先做三件事：");
            builder.AppendLine("1. 找到最高支出的分类，把它设成预算重点。");
            builder.AppendLine("2. 对比本周和上周，判断支出增加是否来自临时消费。");
            builder.AppendLine("3. 新增记录时备注写清楚，我能给出更准的分类和建议。");
            return builder.ToString().Trim();
        }

        /// <summary>
        /// 根据问题解析统计周期。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="question">用户问题。</param>
        /// <returns>统计周期。</returns>
        private AgentPeriod ResolvePeriod(List<FinanceRecord> records, string question)
        {
            string text = Normalize(question);
            DateTime today = DateTime.Today;
            DateTime monthStart = new DateTime(today.Year, today.Month, 1);
            DateTime weekStart = GetWeekStart(today);

            if (ContainsAny(text, "上周", "上星期"))
            {
                return new AgentPeriod("上周", weekStart.AddDays(-7), weekStart);
            }

            if (ContainsAny(text, "本周", "这周", "周总结", "周报", "下周"))
            {
                return new AgentPeriod("本周", weekStart, weekStart.AddDays(7));
            }

            if (ContainsAny(text, "上月", "上个月"))
            {
                return new AgentPeriod("上月", monthStart.AddMonths(-1), monthStart);
            }

            if (ContainsAny(text, "最近三个月", "近三个月", "三个月"))
            {
                return new AgentPeriod("最近三个月", monthStart.AddMonths(-2), monthStart.AddMonths(1));
            }

            if (ContainsAny(text, "今年", "本年", "年度"))
            {
                DateTime yearStart = new DateTime(today.Year, 1, 1);
                return new AgentPeriod("今年", yearStart, yearStart.AddYears(1));
            }

            if (ContainsAny(text, "全部", "所有", "历史", "累计"))
            {
                DateTime start = records.Min(r => r.Date).Date;
                DateTime end = records.Max(r => r.Date).Date.AddDays(1);
                return new AgentPeriod("全部记录", start, end);
            }

            return new AgentPeriod("本月", monthStart, monthStart.AddMonths(1));
        }

        /// <summary>
        /// 按统计周期过滤记录。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="period">统计周期。</param>
        /// <returns>周期内记录。</returns>
        private static List<FinanceRecord> FilterByPeriod(List<FinanceRecord> records, AgentPeriod period)
        {
            return records.Where(r => r.Date >= period.Start && r.Date < period.EndExclusive).ToList();
        }

        /// <summary>
        /// 汇总一个时间段的收入和支出。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="start">开始日期。</param>
        /// <param name="endExclusive">结束日期，不包含。</param>
        /// <param name="label">周期标签。</param>
        /// <returns>周期汇总。</returns>
        private static PeriodSummary Summarize(List<FinanceRecord> records, DateTime start, DateTime endExclusive, string label)
        {
            List<FinanceRecord> range = records.Where(r => r.Date >= start && r.Date < endExclusive).ToList();
            return new PeriodSummary
            {
                PeriodLabel = label,
                Income = range.Where(r => r.IsIncome).Sum(r => r.Amount),
                Expense = range.Where(r => !r.IsIncome).Sum(r => r.Amount)
            };
        }

        /// <summary>
        /// 检测用户是否问到具体分类。
        /// </summary>
        /// <param name="question">用户问题。</param>
        /// <param name="records">全部记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <returns>分类名称，未识别时为空。</returns>
        private static string DetectCategory(string question, List<FinanceRecord> records, List<BudgetItem> budgets)
        {
            string text = Normalize(question);
            IEnumerable<string> categories = records.Select(r => r.Category)
                .Concat(budgets.Select(b => b.Category))
                .Concat(new[] { "餐饮", "交通", "娱乐", "购物", "住房", "医疗", "学习", "日用", "工资", "奖金" })
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct();

            return categories.FirstOrDefault(c => text.Contains(c.ToLowerInvariant())) ?? string.Empty;
        }

        /// <summary>
        /// 获取收入或支出分类汇总。
        /// </summary>
        /// <param name="records">记录集合。</param>
        /// <param name="isIncome">是否汇总收入。</param>
        /// <returns>分类汇总。</returns>
        private static List<CategoryTotal> GetCategoryTotals(List<FinanceRecord> records, bool isIncome)
        {
            return records
                .Where(r => r.IsIncome == isIncome)
                .GroupBy(r => r.Category)
                .Select(g => new CategoryTotal(g.Key, g.Sum(r => r.Amount)))
                .OrderByDescending(g => g.Total)
                .ToList();
        }

        /// <summary>
        /// 生成最高分类文本。
        /// </summary>
        /// <param name="records">记录集合。</param>
        /// <param name="isIncome">是否收入分类。</param>
        /// <returns>最高分类说明。</returns>
        private static string BuildTopCategoryText(List<FinanceRecord> records, bool isIncome)
        {
            List<CategoryTotal> totals = GetCategoryTotals(records, isIncome);
            if (totals.Count == 0)
            {
                return isIncome ? "当前周期没有收入分类数据。" : "当前周期没有支出分类数据。";
            }

            string label = isIncome ? "最高收入来源" : "最高支出分类";
            return $"{label}是 {totals[0].Category}，金额 {FormatMoney(totals[0].Total)}。";
        }

        /// <summary>
        /// 生成最高支出分类变化文本。
        /// </summary>
        /// <param name="records">全部记录。</param>
        /// <param name="currentStart">当前周期开始。</param>
        /// <param name="currentEnd">当前周期结束，不包含。</param>
        /// <param name="previousStart">上一周期开始。</param>
        /// <param name="previousEnd">上一周期结束，不包含。</param>
        /// <param name="currentLabel">当前周期标签。</param>
        /// <param name="previousLabel">上一周期标签。</param>
        /// <returns>变化说明。</returns>
        private static string BuildTopChangeText(
            List<FinanceRecord> records,
            DateTime currentStart,
            DateTime currentEnd,
            DateTime previousStart,
            DateTime previousEnd,
            string currentLabel,
            string previousLabel)
        {
            CategoryTotal currentTop = GetCategoryTotals(records.Where(r => r.Date >= currentStart && r.Date < currentEnd).ToList(), false).FirstOrDefault();
            CategoryTotal previousTop = GetCategoryTotals(records.Where(r => r.Date >= previousStart && r.Date < previousEnd).ToList(), false).FirstOrDefault();

            if (currentTop == null)
            {
                return $"{currentLabel}还没有支出分类可分析。";
            }

            if (previousTop == null)
            {
                return $"{currentLabel}最高支出分类是 {currentTop.Category}，建议先观察它是否会持续偏高。";
            }

            if (currentTop.Category == previousTop.Category)
            {
                return $"最高支出分类仍是 {currentTop.Category}，说明这个分类是稳定压力点，适合设置专项预算。";
            }

            return $"最高支出分类从{previousLabel}的 {previousTop.Category} 变成了 {currentTop.Category}，建议检查是否由临时大额消费导致。";
        }

        /// <summary>
        /// 给工具输出加上 Agent 的执行说明。
        /// </summary>
        /// <param name="prefix">执行说明。</param>
        /// <param name="body">工具输出。</param>
        /// <returns>最终输出。</returns>
        private static string WithAgentPrefix(string prefix, string body)
        {
            return prefix + "\r\n\r\n" + body.Trim();
        }

        /// <summary>
        /// 规范化文本，便于意图识别。
        /// </summary>
        /// <param name="text">原文本。</param>
        /// <returns>规范化文本。</returns>
        private static string Normalize(string text)
        {
            return (text ?? string.Empty).Trim().ToLowerInvariant().Replace(" ", string.Empty);
        }

        /// <summary>
        /// 判断文本是否包含任意关键词。
        /// </summary>
        /// <param name="source">原文本。</param>
        /// <param name="keywords">关键词列表。</param>
        /// <returns>命中返回 true。</returns>
        private static bool ContainsAny(string source, params string[] keywords)
        {
            foreach (string keyword in keywords)
            {
                if (source.Contains(keyword.ToLowerInvariant()))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 获取当前周的开始日期，按周一作为一周开始。
        /// </summary>
        /// <param name="date">任意日期。</param>
        /// <returns>该日期所在周的周一。</returns>
        private static DateTime GetWeekStart(DateTime date)
        {
            int diff = ((int)date.DayOfWeek + 6) % 7;
            return date.Date.AddDays(-diff);
        }

        /// <summary>
        /// 格式化差额。
        /// </summary>
        /// <param name="delta">差额。</param>
        /// <returns>带方向的文本。</returns>
        private static string FormatDelta(decimal delta)
        {
            if (delta > 0)
            {
                return "增加 " + FormatMoney(delta);
            }

            if (delta < 0)
            {
                return "减少 " + FormatMoney(Math.Abs(delta));
            }

            return "无变化";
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

    /// <summary>
    /// FinanceAgent 支持的任务意图。
    /// </summary>
    public enum AgentIntent
    {
        /// <summary>
        /// 综合诊断。
        /// </summary>
        Diagnosis,

        /// <summary>
        /// 周总结报告。
        /// </summary>
        WeeklyReport,

        /// <summary>
        /// 月度报告。
        /// </summary>
        MonthlyReport,

        /// <summary>
        /// 时间趋势对比。
        /// </summary>
        Compare,

        /// <summary>
        /// 预算检查或规划。
        /// </summary>
        Budget,

        /// <summary>
        /// 行动建议。
        /// </summary>
        ActionPlan,

        /// <summary>
        /// 普通账本查询。
        /// </summary>
        Query,

        /// <summary>
        /// 承接上一轮追问。
        /// </summary>
        FollowUp
    }

    /// <summary>
    /// Agent 使用的统计周期。
    /// </summary>
    internal class AgentPeriod
    {
        /// <summary>
        /// 创建统计周期。
        /// </summary>
        /// <param name="label">周期标签。</param>
        /// <param name="start">开始日期。</param>
        /// <param name="endExclusive">结束日期，不包含。</param>
        public AgentPeriod(string label, DateTime start, DateTime endExclusive)
        {
            Label = label;
            Start = start;
            EndExclusive = endExclusive;
        }

        /// <summary>
        /// 周期标签。
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// 开始日期。
        /// </summary>
        public DateTime Start { get; }

        /// <summary>
        /// 结束日期，不包含。
        /// </summary>
        public DateTime EndExclusive { get; }
    }

    /// <summary>
    /// 分类金额汇总。
    /// </summary>
    internal class CategoryTotal
    {
        /// <summary>
        /// 创建分类汇总。
        /// </summary>
        /// <param name="category">分类名称。</param>
        /// <param name="total">合计金额。</param>
        public CategoryTotal(string category, decimal total)
        {
            Category = category;
            Total = total;
        }

        /// <summary>
        /// 分类名称。
        /// </summary>
        public string Category { get; }

        /// <summary>
        /// 合计金额。
        /// </summary>
        public decimal Total { get; }
    }
}
