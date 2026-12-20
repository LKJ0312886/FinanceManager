using System;

namespace FinanceManager
{
    /// <summary>
    /// 表示一条收支流水记录。
    /// </summary>
    public class FinanceRecord
    {
        /// <summary>
        /// 数据库主键编号。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 收入或支出的金额，统一保存为正数。
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// 记录类型，界面显示为“收入”或“支出”。
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// 业务分类，例如餐饮、交通、工资等。
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// 交易发生日期。
        /// </summary>
        public DateTime Date { get; set; }

        /// <summary>
        /// 用户输入的备注，AI 自动分类会优先分析此文本。
        /// </summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>
        /// 是否为收入记录，true 表示收入，false 表示支出。
        /// </summary>
        public bool IsIncome { get; set; }
    }

    /// <summary>
    /// 表示一个分类预算设置。
    /// </summary>
    public class BudgetItem
    {
        /// <summary>
        /// 数据库主键编号。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 预算对应的分类名称。
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// 该分类每月允许使用的预算上限。
        /// </summary>
        public decimal Limit { get; set; }

        /// <summary>
        /// 是否为收入预算；本系统主要使用支出预算。
        /// </summary>
        public bool IsIncome { get; set; }
    }

    /// <summary>
    /// 表示一个收入或支出分类。
    /// </summary>
    public class CategoryItem
    {
        /// <summary>
        /// 数据库主键编号。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 分类名称。
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 是否属于收入分类。
        /// </summary>
        public bool IsIncome { get; set; }
    }

    /// <summary>
    /// 表示一个月度或季度统计周期的汇总数据。
    /// </summary>
    public class PeriodSummary
    {
        /// <summary>
        /// 周期标签，例如 2026-06 或 2026 Q2。
        /// </summary>
        public string PeriodLabel { get; set; } = string.Empty;

        /// <summary>
        /// 周期内收入合计。
        /// </summary>
        public decimal Income { get; set; }

        /// <summary>
        /// 周期内支出合计。
        /// </summary>
        public decimal Expense { get; set; }

        /// <summary>
        /// 周期结余，等于收入减支出。
        /// </summary>
        public decimal Balance => Income - Expense;
    }

    /// <summary>
    /// 表示预算执行情况，用于报告和超预算提醒。
    /// </summary>
    public class BudgetStatus
    {
        /// <summary>
        /// 预算分类名称。
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// 预算上限。
        /// </summary>
        public decimal Limit { get; set; }

        /// <summary>
        /// 当前周期已支出金额。
        /// </summary>
        public decimal Spent { get; set; }

        /// <summary>
        /// 剩余预算金额，超预算时为负数。
        /// </summary>
        public decimal Remaining => Limit - Spent;

        /// <summary>
        /// 预算使用比例，Limit 为 0 时返回 0。
        /// </summary>
        public decimal UsageRate => Limit <= 0 ? 0 : Spent / Limit;

        /// <summary>
        /// 是否已经达到或超过预算上限。
        /// </summary>
        public bool IsOverBudget => Limit > 0 && Spent >= Limit;
    }
}
