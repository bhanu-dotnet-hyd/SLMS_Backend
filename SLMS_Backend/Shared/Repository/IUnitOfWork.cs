using System.Threading.Tasks;

namespace Shared.Repository
{
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync();
    }
}
