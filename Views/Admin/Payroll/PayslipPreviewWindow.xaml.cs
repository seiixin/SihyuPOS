using System.Windows;
using SihyuPOSPayroll.Models;

namespace SihyuPOSPayroll.Views.Admin.Payroll
{
    public partial class PayslipPreviewWindow : Window
    {
        public PayslipPreviewWindow(PayrollModel row, Window owner)
        {
            InitializeComponent();
            Owner = owner;

            // Period labels
            bool isFirstHalf = row.StartDate.Day <= 15;
            SlipPeriodTag.Text = isFirstHalf ? "First Half (1st - 15th)" : "Second Half (16th - 30th)";
            SlipDates.Text     = $"{row.StartDate:yyyy-MM-dd} to {row.EndDate:yyyy-MM-dd}";

            // Employee metadata
            SlipEmpId.Text    = $"#{row.EmployeeId}";
            SlipEmpName.Text  = row.EmployeeFullName;
            SlipPosition.Text = string.IsNullOrWhiteSpace(row.ShiftType) ? "Employee" : row.ShiftType;
            SlipDailyRate.Text = row.TotalDaysWorked > 0 && row.GrossSalary > 0
                ? $"₱{(row.GrossSalary / row.TotalDaysWorked):N2} / day"
                : "—";
            SlipDays.Text     = $"{row.TotalDaysWorked} {(row.TotalDaysWorked == 1 ? "day" : "days")}";

            // Earnings
            SlipBasicFormula.Text = row.TotalDaysWorked > 0 && row.GrossSalary > 0
                ? $"{row.TotalDaysWorked} days × ₱{(row.GrossSalary / row.TotalDaysWorked):N2}"
                : $"{row.TotalDaysWorked} days worked";
            SlipBasicPay.Text    = $"₱{row.GrossSalary:N2}";
            SlipBonus.Text       = $"+₱{row.Bonus:N2}";
            SlipTotalGross.Text  = $"₱{(row.GrossSalary + row.Bonus):N2}";

            // Deductions
            SlipSss.Text              = $"-₱{row.SssDeduction:N2}";
            SlipPhilhealth.Text       = $"-₱{row.PhilhealthDeduction:N2}";
            SlipPagibig.Text          = $"-₱{row.PagibigDeduction:N2}";
            SlipOther.Text            = $"-₱{row.OtherDeductions:N2}";
            SlipTotalDeductions.Text  = $"-₱{row.Deductions:N2}";

            // Net
            SlipNet.Text = $"₱{row.NetSalary:N2}";

            // Signature
            SlipSignEmployee.Text = $"{row.EmployeeFullName} — Employee Signature";
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new System.Windows.Controls.PrintDialog();
            if (dlg.ShowDialog() == true)
            {
                PrintArea.Measure(new System.Windows.Size(dlg.PrintableAreaWidth, double.PositiveInfinity));
                PrintArea.Arrange(new System.Windows.Rect(new System.Windows.Size(dlg.PrintableAreaWidth, PrintArea.DesiredSize.Height)));
                dlg.PrintVisual(PrintArea, "Employee Payslip");
            }
        }
    }
}
