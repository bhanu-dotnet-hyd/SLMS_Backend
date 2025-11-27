using Microsoft.AspNetCore.Mvc;
using ComplianceService.Data;
using ComplianceService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using ComplianceService.Repositories;

namespace ComplianceService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ComplianceController : ControllerBase
    {
        private readonly IRepositoryWrapper _repo;

        public ComplianceController(IRepositoryWrapper repo)
        {
            _repo = repo;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _repo.ComplianceEvents.GetAllAsync();
            return Ok(list);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ComplianceEvent ev)
        {
            ev.EventId = Guid.NewGuid();
            await _repo.ComplianceEvents.AddAsync(ev);
            await _repo.UnitOfWork.SaveChangesAsync();
            return CreatedAtAction(nameof(GetAll), new { id = ev.EventId }, ev);
        }
    }
}
