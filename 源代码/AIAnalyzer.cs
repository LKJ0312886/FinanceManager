using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace FinanceManager
{
    /// <summary>
    /// 财务分析工具类，只负责自动分类、统计汇总、预算状态和报告生成。
    /// 聊天决策已经交给 FinanceAgent 处理。
    /// </summary>
    public static class AIAnalyzer
    {
        /// <summary>
        /// 收入分类关键词表，用于根据备注自动识别收入类型。
        /// </summary>
        private static readonly Dictionary<string, string[]> IncomeKeywords = new Dictionary<string, string[]>
        {
            { "工资", new[] { "工资", "薪水", "薪资", "发薪", "工资到账", "月薪" } },
            { "奖金", new[] { "奖金", "绩效", "年终奖", "奖励", "提成" } },
            { "报销", new[] { "报销", "差旅报销", "公司报销", "垫付返还" } },
            { "兼职", new[] { "兼职", "副业", "稿费", "外包", "劳务" } },
            { "投资收益", new[] { "利息", "分红", "基金", "股票", "理财", "投资收益" } }
        };

        /// <summary>
        /// 支出分类关键词表，用于根据备注自动识别消费类型。
        /// </summary>
        private static readonly Dictionary<string, string[]> ExpenseKeywords = new Dictionary<string, string[]>
        {
            { "餐饮", new[] { "饭", "餐", "外卖", "饮料", "奶茶", "咖啡", "早餐", "午餐", "晚餐", "火锅", "食堂" } },
            { "交通", new[] { "公交", "地铁", "打车", "出租", "网约车", "交通", "加油", "油费", "停车", "高铁", "机票" } },
            { "娱乐", new[] { "电影", "游戏", "娱乐", "聚会", "健身", "旅游", "演唱会", "会员", "ktv" } },
            { "购物", new[] { "购物", "超市", "京东", "淘宝", "拼多多", "衣服", "鞋", "数码", "电器", "快递" } },
            { "住房", new[] { "房租", "水电", "物业", "房贷", "租金", "燃气", "宽带" } },
            { "医疗", new[] { "医院", "药", "挂号", "体检", "医保", "牙", "诊所" } },
            { "学习", new[] { "课程", "书", "教材", "培训", "考试", "资料", "网课" } },
            { "日用", new[] { "日用", "生活", "家居", "日常", "日用品", "纸巾", "洗衣", "清洁" } }
        };

        /// <summary>
        /// 根据备注文本和收支方向自动推断分类。
        /// </summary>
        /// <param name="text">备注、商户或用户输入的描述文本。</param>
        /// <param name="isIncome">是否为收入记录。</param>
        /// <returns>推断出的分类名称。</returns>
        public static string AutoCategoryByText(string text, bool isIncome)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return isIncome ? "其他收入" : "其他支出";
            }

            string normalized = NormalizeText(text);
            Dictionary<string, string[]> table = isIncome ? IncomeKeywords : ExpenseKeywords;
            foreach (var pair in table)
            {
                if (ContainsAny(normalized, pair.Value))
                {
                    return pair.Key;
                }
            }

            return isIncome ? "其他收入" : "其他支出";
        }

        /// <summary>
        /// 生成当前自然月财务总结报告。
        /// </summary>
        /// <param name="records">全部收支记录。</param>
        /// <param name="budgets">全部预算设置。</param>
        /// <returns>月度报告文本。</returns>
        public static string GenerateSummaryReport(List<FinanceRecord> records, List<BudgetItem> budgets)
        {
            DateTime today = DateTime.Today;
            DateTime monthStart = new DateTime(today.Year, today.Month, 1);
            return GeneratePeriodReport(
                records,
                budgets,
                monthStart,
                monthStart.AddMonths(1),
                "月度财务总结报告",
                $"统计月份：{monthStart:yyyy年MM月}",
                "本月");
        }

        /// <summary>
        /// 生成当前自然周财政总结报告，周一作为一周开始。
        /// </summary>
        /// <param name="records">全部收支记录。</param>
        /// <param name="budgets">全部预算设置。</param>
        /// <returns>周总结报告文本。</returns>
        public static string GenerateWeeklySummaryReport(List<FinanceRecord> records, List<BudgetItem> budgets)
        {
            DateTime weekStart = GetWeekStart(DateTime.Today);
            DateTime weekEndExclusive = weekStart.AddDays(7);
            return GeneratePeriodReport(
                records,
                budgets,
                weekStart,
                weekEndExclusive,
                "周总结财政报告",
                $"统计周：{weekStart:yyyy-MM-dd} 至 {weekEndExclusive.AddDays(-1):yyyy-MM-dd}",
                "本周");
        }

        /// <summary>
        /// 按月或按季度聚合收入、支出和结余数据，用于统计图表。
        /// </summary>
        /// <param name="records">参与统计的收支记录。</param>
        /// <param name="monthly">true 表示按月，false 表示按季度。</param>
        /// <returns>按周期排序后的统计列表。</returns>
        public static List<PeriodSummary> AggregateByPeriod(List<FinanceRecord> records, bool monthly)
        {
            var result = new Dictionary<string, PeriodSummary>();
            foreach (FinanceRecord record in records ?? new List<FinanceRecord>())
            {
                string key = monthly
                    ? record.Date.ToString("yyyy-MM", CultureInfo.InvariantCulture)
                    : GetQuarterLabel(record.Date);

                if (!result.ContainsKey(key))
                {
                    result[key] = new PeriodSummary { PeriodLabel = key };
                }

                if (record.IsIncome)
                {
                    result[key].Income += record.Amount;
                }
                else
                {
                    result[key].Expense += record.Amount;
                }
            }

            return result.Values.OrderBy(s => s.PeriodLabel).ToList();
        }

        /// <summary>
        /// 根据记录和预算设置计算预算执行状态。
        /// </summary>
        /// <param name="periodRecords">某个统计周期内的记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <returns>预算状态集合。</returns>
        public static List<BudgetStatus> GetBudgetStatuses(List<FinanceRecord> periodRecords, List<BudgetItem> budgets)
        {
            periodRecords = periodRecords ?? new List<FinanceRecord>();
            budgets = budgets ?? new List<BudgetItem>();
            var statuses = new List<BudgetStatus>();

            foreach (BudgetItem budget in budgets.Where(b => !b.IsIncome && b.Limit > 0))
            {
                decimal spent = periodRecords
                    .Where(r => !r.IsIncome && r.Category == budget.Category)
                    .Sum(r => r.Amount);

                statuses.Add(new BudgetStatus
                {
                    Category = budget.Category,
                    Limit = budget.Limit,
                    Spent = spent
                });
            }

            return statuses.OrderByDescending(s => s.UsageRate).ToList();
        }

        /// <summary>
        /// 获取超预算提醒文本，供新增记录后的弹窗使用。
        /// </summary>
        /// <param name="periodRecords">统计周期内记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <returns>提醒文本列表。</returns>
        public static List<string> GetBudgetWarnings(List<FinanceRecord> periodRecords, List<BudgetItem> budgets)
        {
            return GetBudgetStatuses(periodRecords, budgets)
                .Where(status => status.IsOverBudget)
                .Select(status => $"{status.Category} 已超预算：支出 {FormatMoney(status.Spent)}，预算 {FormatMoney(status.Limit)}")
                .ToList();
        }

        /// <summary>
        /// 按任意周期生成财务报告，月报和周报共用该方法。
        /// </summary>
        /// <param name="records">全部收支记录。</param>
        /// <param name="budgets">预算设置。</param>
        /// <param name="start">统计开始日期。</param>
        /// <param name="endExclusive">统计结束日期，不包含该日。</param>
        /// <param name="title">报告标题。</param>
        /// <param name="rangeText">统计范围说明。</param>
        /// <param name="periodLabel">周期口径，例如本月、本周。</param>
        /// <returns>周期报告文本。</returns>
        private static string GeneratePeriodReport(
            List<FinanceRecord> records,
            List<BudgetItem> budgets,
            DateTime start,
            DateTime endExclusive,
            string title,
            string rangeText,
            string periodLabel)
        {
            if (records == null || records.Count == 0)
            {
                return "当前没有收支数据，无法生成财务总结。\r\n建议先录入几条收入和支出记录，再查看 Agent 分析报告。";
            }

            budgets = budgets ?? new List<BudgetItem>();
            List<FinanceRecord> periodRecords = records
                .Where(r => r.Date >= start && r.Date < endExclusive)
                .ToList();

            decimal totalIncome = periodRecords.Where(r => r.IsIncome).Sum(r => r.Amount);
            decimal totalExpense = periodRecords.Where(r => !r.IsIncome).Sum(r => r.Amount);
            decimal balance = totalIncome - totalExpense;
            decimal savingsRate = totalIncome <= 0 ? 0 : balance / totalIncome;

            List<IGrouping<string, FinanceRecord>> expenseGroups = periodRecords
                .Where(r => !r.IsIncome)
                .GroupBy(r => r.Category)
                .OrderByDescending(g => g.Sum(r => r.Amount))
                .ToList();

            List<BudgetStatus> budgetStatuses = GetBudgetStatuses(periodRecords, budgets);
            var report = new StringBuilder();
            report.AppendLine(title);
            report.AppendLine(rangeText);
            report.AppendLine($"记录数量：{periodRecords.Count} 条");
            report.AppendLine();

            report.AppendLine("一、收支概况");
            report.AppendLine($"{periodLabel}总收入：{FormatMoney(totalIncome)}");
            report.AppendLine($"{periodLabel}总支出：{FormatMoney(totalExpense)}");
            report.AppendLine($"{periodLabel}结余：{FormatMoney(balance)}");
            report.AppendLine($"储蓄率：{savingsRate:P1}");
            report.AppendLine(BuildRatioAdvice(totalIncome, totalExpense, balance));
            report.AppendLine();

            report.AppendLine("二、支出结构分析");
            report.Append(BuildCategoryInsight(expenseGroups, totalExpense));
            report.AppendLine();

            report.AppendLine("三、预算提醒");
            report.Append(BuildBudgetInsight(budgetStatuses));
            report.AppendLine();

            report.AppendLine("四、Agent 省钱建议");
            report.Append(BuildSavingsTips(expenseGroups, totalIncome, totalExpense));

            return report.ToString();
        }

        /// <summary>
        /// 生成收入、支出和结余比例的总体建议。
        /// </summary>
        /// <param name="totalIncome">周期总收入。</param>
        /// <param name="totalExpense">周期总支出。</param>
        /// <param name="balance">周期结余。</param>
        /// <returns>收支建议文本。</returns>
        private static string BuildRatioAdvice(decimal totalIncome, decimal totalExpense, decimal balance)
        {
            if (totalIncome <= 0 && totalExpense > 0)
            {
                return "当前周期暂未记录收入，但已有支出，建议补全收入数据以便准确分析。";
            }

            if (totalIncome <= 0)
            {
                return "当前周期暂无收入记录，可以先录入工资、奖金或其他收入。";
            }

            decimal ratio = totalExpense / totalIncome;
            if (balance < 0)
            {
                return "当前周期支出已经超过收入，需要优先压缩非必要消费。";
            }

            if (ratio >= 0.8m)
            {
                return "支出占收入比例偏高，建议把餐饮、购物、娱乐等弹性支出列为重点控制项。";
            }

            if (ratio >= 0.5m)
            {
                return "支出比例处于可控区间，但仍建议继续观察高频消费分类。";
            }

            return "当前收支结构较健康，可以考虑把部分结余转入储蓄或应急金。";
        }

        /// <summary>
        /// 生成分类支出结构分析文本。
        /// </summary>
        /// <param name="expenseGroups">按分类分组后的支出记录。</param>
        /// <param name="totalExpense">周期总支出。</param>
        /// <returns>分类分析文本。</returns>
        private static string BuildCategoryInsight(List<IGrouping<string, FinanceRecord>> expenseGroups, decimal totalExpense)
        {
            var builder = new StringBuilder();
            if (expenseGroups.Count == 0)
            {
                builder.AppendLine("当前周期暂未记录支出，无法形成分类结构。");
                return builder.ToString();
            }

            foreach (IGrouping<string, FinanceRecord> group in expenseGroups.Take(5))
            {
                decimal categoryTotal = group.Sum(r => r.Amount);
                decimal ratio = totalExpense <= 0 ? 0 : categoryTotal / totalExpense;
                builder.AppendLine($"- {group.Key}：{FormatMoney(categoryTotal)}，占支出 {ratio:P1}。");
            }

            string topCategory = expenseGroups.First().Key;
            builder.AppendLine($"Agent 判断：{topCategory} 是当前周期主要支出方向，建议优先复盘该分类。");
            return builder.ToString();
        }

        /// <summary>
        /// 生成预算执行情况文本。
        /// </summary>
        /// <param name="statuses">预算执行状态。</param>
        /// <returns>预算提醒文本。</returns>
        private static string BuildBudgetInsight(List<BudgetStatus> statuses)
        {
            var builder = new StringBuilder();
            if (statuses.Count == 0)
            {
                builder.AppendLine("尚未设置支出预算。建议先为餐饮、交通、娱乐、购物等常用分类设置预算。");
                return builder.ToString();
            }

            foreach (BudgetStatus status in statuses)
            {
                string state = status.IsOverBudget ? "已超预算" : "预算内";
                builder.AppendLine($"- {status.Category}：{state}，已用 {FormatMoney(status.Spent)} / {FormatMoney(status.Limit)}，使用率 {status.UsageRate:P1}。");
            }

            return builder.ToString();
        }

        /// <summary>
        /// 根据最高支出分类和整体收支情况生成节省建议。
        /// </summary>
        /// <param name="expenseGroups">按分类分组后的支出记录。</param>
        /// <param name="totalIncome">周期总收入。</param>
        /// <param name="totalExpense">周期总支出。</param>
        /// <returns>省钱建议文本。</returns>
        private static string BuildSavingsTips(List<IGrouping<string, FinanceRecord>> expenseGroups, decimal totalIncome, decimal totalExpense)
        {
            var builder = new StringBuilder();
            if (expenseGroups.Count == 0)
            {
                builder.AppendLine("当前没有支出数据，建议养成每日记账习惯。");
                return builder.ToString();
            }

            string topCategory = expenseGroups.First().Key;
            switch (topCategory)
            {
                case "餐饮":
                    builder.AppendLine("餐饮支出最高，可尝试减少外卖和饮料频次，把工作日餐费设为固定上限。");
                    break;
                case "交通":
                    builder.AppendLine("交通支出最高，可比较公交地铁、月票、拼车和错峰出行的成本。");
                    break;
                case "娱乐":
                    builder.AppendLine("娱乐支出最高，可先保留最常用的会员或活动，暂停低频付费项目。");
                    break;
                case "购物":
                    builder.AppendLine("购物支出最高，建议使用购物清单和冷静期减少冲动消费。");
                    break;
                case "住房":
                    builder.AppendLine("住房相关支出最高，可检查水电燃气和物业缴费，避免固定成本继续扩大。");
                    break;
                case "医疗":
                    builder.AppendLine("医疗支出最高，建议保留票据并核对医保、商保或学校报销政策。");
                    break;
                case "学习":
                    builder.AppendLine("学习支出最高，可优先选择复用率高的课程和资料，避免重复购买。");
                    break;
                default:
                    builder.AppendLine("建议定期检查高支出分类，优先控制可推迟、可替代的消费。");
                    break;
            }

            if (totalIncome > 0 && totalExpense / totalIncome > 0.7m)
            {
                builder.AppendLine("当前支出占收入比例超过 70%，建议设置一周现金流目标并每天核对。");
            }

            builder.AppendLine("保持预算规划，并在每次大额消费后及时更新记录。");
            return builder.ToString();
        }

        /// <summary>
        /// 统一文本格式，提升关键词匹配稳定性。
        /// </summary>
        /// <param name="text">原始文本。</param>
        /// <returns>规范化后的文本。</returns>
        private static string NormalizeText(string text)
        {
            return text.Trim().ToLowerInvariant().Replace(" ", string.Empty);
        }

        /// <summary>
        /// 判断文本是否包含任意一个关键词。
        /// </summary>
        /// <param name="source">待匹配文本。</param>
        /// <param name="keywords">关键词数组。</param>
        /// <returns>命中任意关键词时返回 true。</returns>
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
        /// 将日期转换为季度标签。
        /// </summary>
        /// <param name="date">需要转换的日期。</param>
        /// <returns>季度标签，例如 2026 Q2。</returns>
        private static string GetQuarterLabel(DateTime date)
        {
            int quarter = (date.Month - 1) / 3 + 1;
            return $"{date.Year} Q{quarter}";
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
        /// 统一金额显示格式。
        /// </summary>
        /// <param name="amount">金额。</param>
        /// <returns>人民币金额文本。</returns>
        private static string FormatMoney(decimal amount)
        {
            return string.Format(CultureInfo.GetCultureInfo("zh-CN"), "{0:C}", amount);
        }
    }
}
