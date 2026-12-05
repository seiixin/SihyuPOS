#nullable enable
using System;

namespace SihyuPOSPayroll.Models
{
    public class CustomerModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public decimal CreditLimit { get; set; }
        public decimal Balance { get; set; }
    }

    public class CashSessionModel
    {
        public int Id { get; set; }
        public DateTime OpenedAt { get; set; }
        public decimal OpeningCash { get; set; }
        public decimal ExpectedCash { get; set; }
        public decimal CountedCash { get; set; }
        public decimal Variance => CountedCash - ExpectedCash;
        public DateTime? ClosedAt { get; set; }
        public string Remarks { get; set; } = string.Empty;
    }
}
