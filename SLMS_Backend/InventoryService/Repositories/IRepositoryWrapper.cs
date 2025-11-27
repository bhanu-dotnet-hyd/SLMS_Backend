using Shared.Repository;
using InventoryService.Models;

namespace InventoryService.Repositories
{
    public interface IRepositoryWrapper
    {
        IRepository<License> Licenses { get; }
        IRepository<Device> Devices { get; }
        IUnitOfWork UnitOfWork { get; }
    }
}
