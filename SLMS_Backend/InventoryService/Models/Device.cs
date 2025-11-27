using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryService.Models
{
    public class Device
    {
        [Key]
        public Guid DeviceId { get; set; }
        public string Hostname { get; set; }
        public string OwnerUserId { get; set; }
        public DateTime LastSeen { get; set; }

        public List<InstalledSoftware> InstalledSoftware { get; set; } = new List<InstalledSoftware>();
    }

    public class InstalledSoftware
    {
        [Key]
        public Guid Id { get; set; }
        public string ProductName { get; set; }
        public string Version { get; set; }
        public DateTime InstallDate { get; set; }
        public Guid? LicenseId { get; set; }

        [ForeignKey("DeviceId")]
        public Guid DeviceId { get; set; }
    }
}
