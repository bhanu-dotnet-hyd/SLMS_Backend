using System.ComponentModel.DataAnnotations;

namespace ReportingService.Models
{
    public class Allocation
    {
        [Key]
        public Guid AllocationId { get; set; }
        public Guid LicenseId { get; set; }
        public string DepartmentId { get; set; }
        public string AllocationMethod { get; set; }
        public decimal AllocatedAmount { get; set; }
        public string Currency { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
    }
}
