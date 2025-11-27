using Microsoft.AspNetCore.Mvc;
using InventoryService.Data;
using InventoryService.Models;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using Shared;
using Microsoft.AspNetCore.Authorization;
using InventoryService.Repositories;

namespace InventoryService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DevicesController : ControllerBase
    {
        private readonly IRepositoryWrapper _repo;
        private readonly IPublishEndpoint _publisher;

        public DevicesController(IRepositoryWrapper repo, IPublishEndpoint publisher)
        {
            _repo = repo;
            _publisher = publisher;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _repo.Devices.GetAllAsync();
            return Ok(list);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var item = await _repo.Devices.GetByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Device device)
        {
            device.DeviceId = Guid.NewGuid();
            await _repo.Devices.AddAsync(device);
            await _repo.UnitOfWork.SaveChangesAsync();

            // publish installed software events
            foreach (var s in device.InstalledSoftware)
            {
                var ev = new SoftwareInstalledEvent(device.DeviceId, s.LicenseId, s.ProductName, s.Version, s.InstallDate);
                await _publisher.Publish(ev);
            }

            return CreatedAtAction(nameof(Get), new { id = device.DeviceId }, device);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, Device device)
        {
            var existing = await _repo.Devices.GetByIdAsync(id);
            if (existing == null) return NotFound();

            existing.Hostname = device.Hostname;
            existing.OwnerUserId = device.OwnerUserId;
            existing.LastSeen = device.LastSeen;
            // For simplicity replace installed software
            existing.InstalledSoftware = device.InstalledSoftware;

            _repo.Devices.Update(existing);
            await _repo.UnitOfWork.SaveChangesAsync();

            foreach (var s in device.InstalledSoftware)
            {
                var ev = new SoftwareInstalledEvent(device.DeviceId, s.LicenseId, s.ProductName, s.Version, s.InstallDate);
                await _publisher.Publish(ev);
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var existing = await _repo.Devices.GetByIdAsync(id);
            if (existing == null) return NotFound();
            _repo.Devices.Delete(existing);
            await _repo.UnitOfWork.SaveChangesAsync();
            return NoContent();
        }
    }
}
