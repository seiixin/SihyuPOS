using System;

namespace SihyuPOSPayroll.Models
{
    public enum ReportPeriod { Daily, Weekly, Last15Days, Monthly, Quarterly, Yearly }

    public sealed class SalesMonthOption
    {
        public string Label { get; }
        public string? MonthKey { get; }
        public SalesMonthOption(string label, string? monthKey) { Label = label; MonthKey = monthKey; }
        public override string ToString() => Label;
    }

    public class SalesRow
    {
        public string Period { get; set; } = "";      // e.g., "2025-08-31", "2025 W35", "2025-08", "2025 Q3", "2025"
        public DateTime StartDate { get; set; }       // period start
        public DateTime EndDate { get; set; }         // period end
        public int ReceiptCount { get; set; }         // number of receipts
        public decimal TotalAmount { get; set; }      // sum of amount_paid
        public decimal CostAmount { get; set; }       // inventory cost of items sold
        public int UnitsSold { get; set; }
        public decimal GrossProfit => TotalAmount - CostAmount;
        public decimal GrossMargin => TotalAmount == 0 ? 0m : GrossProfit / TotalAmount;
        public decimal Aov => ReceiptCount == 0 ? 0m : TotalAmount / ReceiptCount;
        public List<ReceiptDetailsModel> ReceiptDetails { get; set; } = new();
        public List<ReceiptsModel> Receipts { get; set; } = new();
    }
}
