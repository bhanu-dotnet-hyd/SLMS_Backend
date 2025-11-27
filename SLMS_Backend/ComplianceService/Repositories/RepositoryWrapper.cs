using Shared.Repository;
using ComplianceService.Data;
using ComplianceService.Models;

namespace ComplianceService.Repositories
{
    public class RepositoryWrapper : IRepositoryWrapper
    {
        private readonly ComplianceDbContext _db;
        private IRepository<ComplianceEvent>? _events;
        private IUnitOfWork? _unitOfWork;

        public RepositoryWrapper(ComplianceDbContext db)
        {
            _db = db;
        }

        public IRepository<ComplianceEvent> ComplianceEvents => _events ??= new Shared.Repository.EfRepository<ComplianceEvent>(_db);
        public IUnitOfWork UnitOfWork => _unitOfWork ??= new Shared.Repository.UnitOfWork(_db);
    }
}
