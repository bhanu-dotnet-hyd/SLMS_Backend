using Microsoft.AspNetCore.Mvc;
using InventoryService.Data;
using InventoryService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using InventoryService.Repositories;
using Shared.Repository;

namespace InventoryService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LicensesController : ControllerBase
    {
        private readonly IRepositoryWrapper _repo;

        public LicensesController(IRepositoryWrapper repo)
        {
            _repo = repo;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _repo.Licenses.GetAllAsync();
            return Ok(list);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var item = await _repo.Licenses.GetByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(License license)
        {
            license.LicenseId = Guid.NewGuid();
            await _repo.Licenses.AddAsync(license);
            await _repo.UnitOfWork.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = license.LicenseId }, license);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, License license)
        {
            var existing = await _repo.Licenses.GetByIdAsync(id);
            if (existing == null) return NotFound();

            // update fields
            existing.ProductName = license.ProductName;
            existing.Vendor = license.Vendor;
            existing.LicenseType = license.LicenseType;
            existing.TotalEntitlements = license.TotalEntitlements;
            existing.Assigned = license.Assigned;
            existing.Available = license.Available;
            existing.PurchaseDate = license.PurchaseDate;
            existing.ExpiryDate = license.ExpiryDate;
            existing.Cost = license.Cost;
            existing.Currency = license.Currency;
            existing.Notes = license.Notes;

            _repo.Licenses.Update(existing);
            await _repo.UnitOfWork.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var existing = await _repo.Licenses.GetByIdAsync(id);
            if (existing == null) return NotFound();
            _repo.Licenses.Delete(existing);
            await _repo.UnitOfWork.SaveChangesAsync();
            return NoContent();
        }
    }
}
