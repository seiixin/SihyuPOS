#nullable enable
using System;

namespace SihyuPOSPayroll.Models
{
    public class InventoryMovementModel
    {
        public int Id { get; set; }
        public int InventoryItemId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int QuantityDelta { get; set; }
        public int QuantityAfter { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalCost { get; set; }
        public string MovementType { get; set; } = "Adjustment";
        public string Supplier { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; }
    }
}
