using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;
using Microsoft.AspNetCore.Authorization;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/vendors")]
    [Authorize(Roles = "Admin")]
    public class AdminVendorController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminVendorController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetVendors()
        {
            var vendors = await _context.Vendors
                .Include(v => v.SystemUser)
                .OrderBy(v => v.VendorId)
                .Select(v => new
                {
                    id = v.VendorId,
                    username = v.SystemUser!.Username,
                    name = v.VendorName,
                    description = v.Description,
                    isActive = v.IsActive,
                    createdAt = v.SystemUser.CreatedAt
                })
                .ToListAsync();

            return Ok(vendors);
        }

        [HttpPost]
        public async Task<IActionResult> CreateVendor([FromBody] CreateVendorDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Username))
                return BadRequest(new { message = "Username is required." });
            if (string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Password is required." });
            if (request.Password.Length < 6 || request.Password.Length > 100)
                return BadRequest(new { message = "Password must be between 6 and 100 characters." });
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { message = "Stall name is required." });

            if (await _context.SystemUsers.AnyAsync(u => u.Username == request.Username))
            {
                return BadRequest(new { message = "Username already exists." });
            }

            var newUser = new SystemUser
            {
                Username = request.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "Vendor",
                CreatedAt = DateTime.UtcNow
            };

            _context.SystemUsers.Add(newUser);
            await _context.SaveChangesAsync();

            var newVendor = new Vendor
            {
                UserId = newUser.UserId,
                VendorName = request.Name,
                Description = request.Description,
                IsActive = request.IsActive
            };

            _context.Vendors.Add(newVendor);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, vendorId = newVendor.VendorId });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVendor(int id, [FromBody] UpdateVendorDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Username))
                return BadRequest(new { message = "Username is required." });
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { message = "Stall name is required." });

            var vendor = await _context.Vendors
                .Include(v => v.SystemUser)
                .FirstOrDefaultAsync(v => v.VendorId == id);

            if (vendor == null) return NotFound();

            if (vendor.SystemUser != null && vendor.SystemUser.Username != request.Username)
            {
                if (await _context.SystemUsers.AnyAsync(u => u.Username == request.Username))
                {
                    return BadRequest(new { message = "Username already exists." });
                }
                vendor.SystemUser.Username = request.Username;
            }

            vendor.VendorName = request.Name;
            vendor.Description = request.Description;
            Console.WriteLine($"DEBUG: Updating vendor {id} IsActive to {request.IsActive}");
            vendor.IsActive = request.IsActive;

            // Optional password update
            if (!string.IsNullOrWhiteSpace(request.Password) && vendor.SystemUser != null)
            {
                if (request.Password.Length < 6 || request.Password.Length > 100)
                    return BadRequest(new { message = "Password must be between 6 and 100 characters." });
                vendor.SystemUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            }

            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVendor(int id)
        {
            var vendor = await _context.Vendors
                .Include(v => v.SystemUser)
                .FirstOrDefaultAsync(v => v.VendorId == id);

            if (vendor == null) return NotFound();

            // Check if vendor has orders
            var hasOrders = await _context.VendorOrders.AnyAsync(o => o.VendorId == id);
            if (hasOrders)
            {
                return BadRequest(new { message = "Cannot delete a vendor with existing orders. Disable the vendor instead." });
            }

            // Delete menu items
            var menuItems = await _context.MenuItems.Where(m => m.VendorId == id).ToListAsync();
            _context.MenuItems.RemoveRange(menuItems);

            _context.Vendors.Remove(vendor);
            if (vendor.SystemUser != null)
            {
                _context.SystemUsers.Remove(vendor.SystemUser);
            }

            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }

    public class CreateVendorDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateVendorDto
    {
        public string Username { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Password { get; set; } // Optional
        public bool IsActive { get; set; } = true;
    }
}
