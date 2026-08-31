using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MenuItemController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public MenuItemController(FoodCourtDbContext context)
        {
            _context = context;
        }

        // GET: api/menuitem/vendor/1
        // Public endpoint for customers to get a vendor's menu
        [HttpGet("vendor/{vendorId}")]
        public async Task<IActionResult> GetVendorMenu(int vendorId)
        {
            var menuItems = await _context.MenuItems
                .Where(m => m.VendorId == vendorId && m.IsAvailable)
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    img = m.ImageUrl ?? "https://images.unsplash.com/photo-1626804475297-41609ea004eb?w=300&q=80",
                    category = "Mains", // Simplified for now since Category isn't in DB yet
                    stock = m.StockQuantity
                })
                .ToListAsync();

            return Ok(menuItems);
        }

        // POST: api/menuitem/recommendations
        [HttpPost("recommendations")]
        public async Task<IActionResult> GetRecommendations([FromBody] List<int> cartItemIds)
        {
            if (cartItemIds == null || !cartItemIds.Any())
            {
                return Ok(new List<object>());
            }

            var recommendedItemIds = await _context.AssociationRules
                .Where(ar => cartItemIds.Contains(ar.AntecedentItemId) && !cartItemIds.Contains(ar.ConsequentItemId))
                .OrderByDescending(ar => ar.Lift)
                .ThenByDescending(ar => ar.Confidence)
                .Select(ar => ar.ConsequentItemId)
                .Distinct()
                .Take(3)
                .ToListAsync();

            if (!recommendedItemIds.Any())
            {
                return Ok(new List<object>());
            }

            var recommendedItems = await _context.MenuItems
                .Where(m => recommendedItemIds.Contains(m.MenuItemId) && m.IsAvailable)
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    img = m.ImageUrl ?? "https://images.unsplash.com/photo-1626804475297-41609ea004eb?w=300&q=80",
                    category = "Mains",
                    stock = m.StockQuantity
                })
                .ToListAsync();

            return Ok(recommendedItems);
        }

        // GET: api/menuitem
        // Protected endpoint for vendors to get their own menu
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetMyMenu()
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

            var menuItems = await _context.MenuItems
                .Where(m => m.VendorId == vendorId)
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    img = m.ImageUrl ?? "https://images.unsplash.com/photo-1626804475297-41609ea004eb?w=300&q=80",
                    category = "Mains",
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable
                })
                .ToListAsync();

            return Ok(menuItems);
        }

        // POST: api/menuitem
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddMenuItem([FromBody] MenuItemDto request)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

            var menuItem = new MenuItem
            {
                VendorId = vendorId.Value,
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                StockQuantity = request.Stock,
                IsAvailable = request.IsAvailable,
                ImageUrl = "https://images.unsplash.com/photo-1626804475297-41609ea004eb?w=300&q=80"
            };

            _context.MenuItems.Add(menuItem);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetMyMenu), new { id = menuItem.MenuItemId }, new {
                id = menuItem.MenuItemId,
                name = menuItem.Name,
                description = menuItem.Description,
                price = menuItem.Price,
                stock = menuItem.StockQuantity,
                isAvailable = menuItem.IsAvailable,
                category = "Mains",
                img = menuItem.ImageUrl
            });
        }

        // PUT: api/menuitem/{id}/toggle
        [Authorize]
        [HttpPut("{id}/toggle")]
        public async Task<IActionResult> ToggleAvailability(int id)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

            var menuItem = await _context.MenuItems.FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            menuItem.IsAvailable = !menuItem.IsAvailable;
            await _context.SaveChangesAsync();

            return Ok(new { success = true, isAvailable = menuItem.IsAvailable });
        }

        private async Task<int?> GetCurrentVendorId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId)) return null;

            var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserId == userId);
            return vendor?.VendorId;
        }
    }

    public class MenuItemDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsAvailable { get; set; }
    }
}
