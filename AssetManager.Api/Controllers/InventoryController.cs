using AssetManager.Api.Data;
using AssetManager.Api.DTOs;
using AssetManager.Api.Models;
using AssetManager.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Controllers
{
    public class InventoryController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IActivityLogger _activityLogger;

        public InventoryController(AppDbContext context, IActivityLogger activityLogger)
        {
            _context = context;
            _activityLogger = activityLogger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<InventoryItem>>> GetAll()
        {
            return await _context.InventoryItems.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<InventoryItem>> GetById(int id)
        {
            var item = await _context.InventoryItems.FindAsync(id);
            if (item == null) return NotFound();
            return item;
        }

        [HttpPost]
        public async Task<ActionResult<InventoryItem>> Create(InventoryItemRequest request)
        {
            var item = new InventoryItem
            {
                Name = request.Name,
                Sku = request.Sku,
                Quantity = request.Quantity,
                Category = request.Category,
                Location = request.Location
            };

            _context.InventoryItems.Add(item);
            await _context.SaveChangesAsync();

            await _activityLogger.LogAsync(CurrentUserName, "created", "Inventory item", item.Name);

            return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, InventoryItemRequest request)
        {
            var existing = await _context.InventoryItems.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Name = request.Name;
            existing.Sku = request.Sku;
            existing.Category = request.Category;
            existing.Location = request.Location;
            existing.Quantity = request.Quantity;

            await _context.SaveChangesAsync();
            await _activityLogger.LogAsync(CurrentUserName, "updated", "Inventory item", existing.Name);

            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = DeleteRoles)]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.InventoryItems.FindAsync(id);
            if (item == null) return NotFound();

            _context.InventoryItems.Remove(item);
            await _context.SaveChangesAsync();

            await _activityLogger.LogAsync(CurrentUserName, "deleted", "Inventory item", item.Name);

            return NoContent();
        }

        [HttpPost("{id}/adjust")]
        public async Task<IActionResult> AdjustQuantity(int id, AdjustRequest request)
        {
            var item = await _context.InventoryItems.FindAsync(id);
            if (item == null) return NotFound();

            var newQuantity = item.Quantity + request.Amount;
            if (newQuantity < 0)
                return BadRequest("Not enough quantity in stock.");

            item.Quantity = newQuantity;
            await _context.SaveChangesAsync();
            await _activityLogger.LogAsync(CurrentUserName, "updated", "Inventory item", $"{item.Name} ({request.Amount:+#;-#;0})");

            return Ok(item);
        }
    }
}
