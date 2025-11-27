using Shared.Repository;
using ReportingService.Models;

namespace ReportingService.Repositories
{
    public interface IRepositoryWrapper
    {
        IRepository<Allocation> Allocations { get; }
        IUnitOfWork UnitOfWork { get; }
    }
}
