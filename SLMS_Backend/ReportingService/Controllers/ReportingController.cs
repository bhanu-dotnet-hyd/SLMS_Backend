using Microsoft.AspNetCore.Mvc;
using ReportingService.Data;
using ReportingService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using ReportingService.Repositories;

namespace ReportingService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportingController : ControllerBase
    {
        private readonly IRepositoryWrapper _repo;

        public ReportingController(IRepositoryWrapper repo)
        {
            _repo = repo;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _repo.Allocations.GetAllAsync();
            return Ok(list);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Allocation a)
        {
            a.AllocationId = Guid.NewGuid();
            await _repo.Allocations.AddAsync(a);
            await _repo.UnitOfWork.SaveChangesAsync();
            return CreatedAtAction(nameof(GetAll), new { id = a.AllocationId }, a);
        }
    }
}
