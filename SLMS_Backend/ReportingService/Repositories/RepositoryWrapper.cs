using Shared.Repository;
using ReportingService.Data;
using ReportingService.Models;

namespace ReportingService.Repositories
{
    public class RepositoryWrapper : IRepositoryWrapper
    {
        private readonly ReportingDbContext _db;
        private IRepository<Allocation>? _allocations;
        private IUnitOfWork? _unitOfWork;

        public RepositoryWrapper(ReportingDbContext db)
        {
            _db = db;
        }

        public IRepository<Allocation> Allocations => _allocations ??= new Shared.Repository.EfRepository<Allocation>(_db);
        public IUnitOfWork UnitOfWork => _unitOfWork ??= new Shared.Repository.UnitOfWork(_db);
    }
}
