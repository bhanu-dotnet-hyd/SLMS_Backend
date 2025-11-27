using Shared.Repository;
using Microsoft.EntityFrameworkCore;
using InventoryService.Data;
using InventoryService.Models;

namespace InventoryService.Repositories
{
    public class RepositoryWrapper : IRepositoryWrapper
    {
        private readonly InventoryDbContext _db;
        private IRepository<License>? _licenses;
        private IRepository<Device>? _devices;
        private IUnitOfWork? _unitOfWork;

        public RepositoryWrapper(InventoryDbContext db)
        {
            _db = db;
        }

        public IRepository<License> Licenses => _licenses ??= new Shared.Repository.EfRepository<License>(_db);
        public IRepository<Device> Devices => _devices ??= new Shared.Repository.EfRepository<Device>(_db);
        public IUnitOfWork UnitOfWork => _unitOfWork ??= new Shared.Repository.UnitOfWork(_db);
    }
}
