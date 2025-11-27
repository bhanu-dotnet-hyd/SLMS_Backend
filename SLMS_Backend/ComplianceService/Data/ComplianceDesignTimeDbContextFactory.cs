using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace ComplianceService.Data
{
    public class ComplianceDesignTimeDbContextFactory : IDesignTimeDbContextFactory<ComplianceDbContext>
    {
        public ComplianceDbContext CreateDbContext(string[] args)
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddEnvironmentVariables();

            var config = builder.Build();
            var conn = config.GetConnectionString("ComplianceConnection") ?? "";

            var optionsBuilder = new DbContextOptionsBuilder<ComplianceDbContext>();
            optionsBuilder.UseSqlServer(conn);
            return new ComplianceDbContext(optionsBuilder.Options);
        }
    }
}
