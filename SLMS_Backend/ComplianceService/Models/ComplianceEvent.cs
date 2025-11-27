using System.ComponentModel.DataAnnotations;

namespace ComplianceService.Models
{
    public class ComplianceEvent
    {
        [Key]
        public Guid EventId { get; set; }
        public Guid LicenseId { get; set; }
        public string Type { get; set; }
        public string Severity { get; set; }
        public DateTime DetectedAt { get; set; }
        public string Details { get; set; }
        public bool Resolved { get; set; }
        public string? ResolvedBy { get; set; }
        public string? ResolutionNotes { get; set; }
    }
}
