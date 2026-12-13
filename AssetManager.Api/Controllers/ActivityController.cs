using AssetManager.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Controllers
{
    public class ActivityController : ApiControllerBase
    {
        private const int MaxTake = 100;

        private readonly AppDbContext _context;

        public ActivityController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetRecent([FromQuery] int take = 30)
        {
            var logs = await _context.ActivityLogs
                .OrderByDescending(l => l.Timestamp)
                .Take(Math.Clamp(take, 1, MaxTake))
                .ToListAsync();

            return Ok(logs);
        }
    }
}
