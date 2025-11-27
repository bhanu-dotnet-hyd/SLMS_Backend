using Microsoft.EntityFrameworkCore;
using ComplianceService.Models;

namespace ComplianceService.Data
{
    public class ComplianceDbContext : DbContext
    {
        public ComplianceDbContext(DbContextOptions<ComplianceDbContext> options) : base(options)
        {
        }

        public DbSet<ComplianceEvent> ComplianceEvents { get; set; }
    }
}
