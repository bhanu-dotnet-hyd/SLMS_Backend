using System.ComponentModel.DataAnnotations;

namespace InventoryService.Models
{
    public class License
    {
        [Key]
        public Guid LicenseId { get; set; }
        public string ProductName { get; set; }
        public string Vendor { get; set; }
        public string LicenseType { get; set; }
        public int TotalEntitlements { get; set; }
        public int Assigned { get; set; }
        public int Available { get; set; }
        public DateTime PurchaseDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public decimal Cost { get; set; }
        public string Currency { get; set; }
        public string Notes { get; set; }
    }
}
