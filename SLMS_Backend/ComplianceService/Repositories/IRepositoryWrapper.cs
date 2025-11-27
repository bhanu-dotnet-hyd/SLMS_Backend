using Shared.Repository;
using ComplianceService.Models;

namespace ComplianceService.Repositories
{
    public interface IRepositoryWrapper
    {
        IRepository<ComplianceEvent> ComplianceEvents { get; }
        IUnitOfWork UnitOfWork { get; }
    }
}
