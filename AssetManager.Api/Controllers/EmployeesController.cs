using AssetManager.Api.Data;
using AssetManager.Api.DTOs;
using AssetManager.Api.Models;
using AssetManager.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Controllers
{
    public class EmployeesController : ApiControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IActivityLogger _activityLogger;

        public EmployeesController(AppDbContext context, IActivityLogger activityLogger)
        {
            _context = context;
            _activityLogger = activityLogger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Employee>>> GetAll()
        {
            return await _context.Employees.Include(e => e.AssignedAssets).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Employee>> GetById(int id)
        {
            var employee = await _context.Employees
                .Include(e => e.AssignedAssets)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null) return NotFound();
            return employee;
        }

        [HttpPost]
        public async Task<ActionResult<Employee>> Create(EmployeeRequest request)
        {
            var employee = new Employee
            {
                FullName = request.FullName,
                Email = request.Email,
                Department = request.Department,
                Position = request.Position,
                HireDate = request.HireDate
            };

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            await _activityLogger.LogAsync(CurrentUserName, "created", "Employee", employee.FullName);

            return CreatedAtAction(nameof(GetById), new { id = employee.Id }, employee);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, EmployeeRequest request)
        {
            var existing = await _context.Employees.FindAsync(id);
            if (existing == null) return NotFound();

            existing.FullName = request.FullName;
            existing.Email = request.Email;
            existing.Department = request.Department;
            existing.Position = request.Position;
            existing.HireDate = request.HireDate;

            await _context.SaveChangesAsync();
            await _activityLogger.LogAsync(CurrentUserName, "updated", "Employee", existing.FullName);

            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = DeleteRoles)]
        public async Task<IActionResult> Delete(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();

            if (await _context.Assets.AnyAsync(a => a.AssignedToEmployeeId == id))
                return Conflict("Return the employee's assets before deleting the employee.");

            if (await _context.AssignmentHistories.AnyAsync(h => h.EmployeeId == id))
                return Conflict("This employee has an assignment history and cannot be deleted.");

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();

            await _activityLogger.LogAsync(CurrentUserName, "deleted", "Employee", employee.FullName);

            return NoContent();
        }
    }
}
