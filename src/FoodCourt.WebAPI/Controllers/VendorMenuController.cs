using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/vendor/menu")]
    [Authorize(Roles = "Vendor")]
    public class VendorMenuController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;
        public VendorMenuController(FoodCourtDbContext context)
        {
            _context = context;
        }

        private async Task<int?> GetVendorId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId))
                return null;
            var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserId == userId);
            return vendor?.VendorId;
        }

        // GET: api/vendor/menu
        
        [HttpGet]
        public async Task<IActionResult> GetMenu()
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var items = await _context.MenuItems
                .Where(m => m.VendorId == vendorId)
                .Select(m => new
                {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    category = m.Category,
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable,
                    img = m.ImageUrl,
                    modifiers = m.ModifierSections.Select(s => new {
                        name = s.Name,
                        options = s.Options.Select(o => new { name = o.Name })
                    })
                })
                .ToListAsync();
            return Ok(items);
        }

        // POST: api/vendor/menu
        [HttpPost]
        public async Task<IActionResult> CreateMenuItem([FromForm] MenuItemDto request)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var menuItem = new MenuItem
            {
                VendorId = vendorId.Value,
                Name = request.Name,
                Description = request.Description,
                Category = request.Category ?? "",
                Price = request.Price,
                StockQuantity = request.Stock,
                IsAvailable = request.IsAvailable
            };

            if (!string.IsNullOrWhiteSpace(request.CustomizationConfig))
            {
                try
                {
                    var sections = System.Text.Json.JsonSerializer.Deserialize<List<FoodCourt.WebAPI.Models.ModifierSection>>(request.CustomizationConfig, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (sections != null)
                    {
                        foreach (var s in sections)
                        {
                            menuItem.ModifierSections.Add(s);
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    System.Console.WriteLine("Failed to parse CustomizationConfig: " + ex.Message);
                }
            }

            if (request.Image != null)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "menu");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(request.Image.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await request.Image.CopyToAsync(stream);
                menuItem.ImageUrl = "/images/menu/" + fileName;
            }

            _context.MenuItems.Add(menuItem);
            await _context.SaveChangesAsync();
            return Ok(new { success = true, id = menuItem.MenuItemId });
        }

        // PUT: api/vendor/menu/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMenuItem(int id, [FromForm] MenuItemDto request)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            menuItem.Name = request.Name;
            menuItem.Description = request.Description;
            menuItem.Category = request.Category ?? "";
            menuItem.Price = request.Price;
            menuItem.StockQuantity = request.Stock;
            menuItem.IsAvailable = request.IsAvailable;

            if (request.CustomizationConfig != null)
            {
                _context.ModifierSections.RemoveRange(menuItem.ModifierSections);
                
                if (!string.IsNullOrWhiteSpace(request.CustomizationConfig))
                {
                    try
                    {
                        var sections = System.Text.Json.JsonSerializer.Deserialize<List<FoodCourt.WebAPI.Models.ModifierSection>>(request.CustomizationConfig, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (sections != null)
                        {
                            foreach (var s in sections)
                            {
                                menuItem.ModifierSections.Add(s);
                            }
                        }
                    }
                    catch (System.Exception ex)
                    {
                        System.Console.WriteLine("Failed to parse CustomizationConfig: " + ex.Message);
                    }
                }
            }

            if (request.Image != null)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "menu");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(request.Image.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await request.Image.CopyToAsync(stream);
                menuItem.ImageUrl = "/images/menu/" + fileName;
            }

            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }

        // DELETE: api/vendor/menu/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var menuItem = await _context.MenuItems.FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            // Soft delete: disable availability
            menuItem.IsAvailable = false;
            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }

}
