using Shared;
using ComplianceService.Data;
using ComplianceService.Models;
using System.Threading.Tasks;

namespace ComplianceService.Consumers;

public class SoftwareInstalledConsumer : MassTransit.IConsumer<SoftwareInstalledEvent>
{
    private readonly ComplianceDbContext _db;

    public SoftwareInstalledConsumer(ComplianceDbContext db)
    {
        _db = db;
    }

    public async Task Consume(MassTransit.ConsumeContext<SoftwareInstalledEvent> context)
    {
        var message = context.Message;

        // rudimentary rule: if no licenseId -> create an overuse event
        if (message.LicenseId == null)
        {
            var ev = new ComplianceEvent
            {
                EventId = System.Guid.NewGuid(),
                LicenseId = System.Guid.Empty,
                Type = "overuse",
                Severity = "medium",
                DetectedAt = System.DateTime.UtcNow,
                Details = $"Product {message.ProductName} installed on device {message.DeviceId} without matching license",
                Resolved = false
            };

            _db.ComplianceEvents.Add(ev);
            await _db.SaveChangesAsync();
        }

        // otherwise ignore for now
    }
}
