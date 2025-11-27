using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Shared.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly DbContext _db;
        public UnitOfWork(DbContext db)
        {
            _db = db;
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _db.SaveChangesAsync();
        }
    }
}
