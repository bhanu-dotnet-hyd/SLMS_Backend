using Shared;
using ReportingService.Data;
using ReportingService.Models;
using System.Threading.Tasks;

namespace ReportingService.Consumers;

public class SoftwareInstalledConsumer : MassTransit.IConsumer<SoftwareInstalledEvent>
{
    private readonly ReportingDbContext _db;

    public SoftwareInstalledConsumer(ReportingDbContext db)
    {
        _db = db;
    }

    public async Task Consume(MassTransit.ConsumeContext<SoftwareInstalledEvent> context)
    {
        var m = context.Message;
        // simple allocation stub: create a zero allocation for reporting
        var alloc = new Allocation
        {
            AllocationId = System.Guid.NewGuid(),
            LicenseId = m.LicenseId ?? System.Guid.Empty,
            DepartmentId = "unknown",
            AllocationMethod = "usage_based",
            AllocatedAmount = 0m,
            Currency = "USD",
            PeriodStart = System.DateTime.UtcNow.Date,
            PeriodEnd = System.DateTime.UtcNow.Date.AddMonths(1)
        };

        _db.Allocations.Add(alloc);
        await _db.SaveChangesAsync();
    }
}
