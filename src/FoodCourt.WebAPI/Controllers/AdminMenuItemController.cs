using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/menu-items")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminMenuItemController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminMenuItemController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetMenuItems(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] int? vendorId = null,
            [FromQuery] string? category = null,
            [FromQuery] bool? isAvailable = null,
            [FromQuery] string sortBy = "id",
            [FromQuery] bool sortDesc = false)
        {
            if (page < 1) page = 1;
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.MenuItems
                .Include(m => m.Vendor)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                bool isNumeric = int.TryParse(term, out int searchId);

                query = query.Where(m =>
                    (isNumeric && m.MenuItemId == searchId) ||
                    m.Name.ToLower().Contains(term) ||
                    (m.Vendor != null && m.Vendor.VendorName.ToLower().Contains(term)) ||
                    (m.Category != null && m.Category.ToLower().Contains(term)) ||
                    (m.Description != null && m.Description.ToLower().Contains(term))
                );
            }

            if (vendorId.HasValue && vendorId.Value > 0)
            {
                query = query.Where(m => m.VendorId == vendorId.Value);
            }

            if (!string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                var catTrim = category.Trim();
                query = query.Where(m => m.Category == catTrim);
            }

            if (isAvailable.HasValue)
            {
                query = query.Where(m => m.IsAvailable == isAvailable.Value);
            }

            // Global stats across all items in database
            var globalTotal = await _context.MenuItems.CountAsync();
            var globalAvailable = await _context.MenuItems.CountAsync(m => m.IsAvailable);
            var globalUnavailable = await _context.MenuItems.CountAsync(m => !m.IsAvailable);
            var globalLowStock = await _context.MenuItems.CountAsync(m => m.StockQuantity > 0 && m.StockQuantity <= 10);
            var globalOutOfStock = await _context.MenuItems.CountAsync(m => m.StockQuantity <= 0);

            var filteredCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(filteredCount / (double)pageSize);
            if (totalPages == 0) totalPages = 1;

            if (page > totalPages && filteredCount > 0)
            {
                page = totalPages;
            }

            switch (sortBy?.ToLower())
            {
                case "name":
                    query = sortDesc ? query.OrderByDescending(m => m.Name) : query.OrderBy(m => m.Name);
                    break;
                case "vendor":
                    query = sortDesc
                        ? query.OrderByDescending(m => m.Vendor != null ? m.Vendor.VendorName : "")
                        : query.OrderBy(m => m.Vendor != null ? m.Vendor.VendorName : "");
                    break;
                case "category":
                    query = sortDesc ? query.OrderByDescending(m => m.Category) : query.OrderBy(m => m.Category);
                    break;
                case "price":
                    query = sortDesc ? query.OrderByDescending(m => m.Price) : query.OrderBy(m => m.Price);
                    break;
                case "stock":
                    query = sortDesc ? query.OrderByDescending(m => m.StockQuantity) : query.OrderBy(m => m.StockQuantity);
                    break;
                case "status":
                case "available":
                    query = sortDesc ? query.OrderByDescending(m => m.IsAvailable) : query.OrderBy(m => m.IsAvailable);
                    break;
                case "id":
                default:
                    query = sortDesc ? query.OrderByDescending(m => m.MenuItemId) : query.OrderBy(m => m.MenuItemId);
                    break;
            }

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(m => new
                {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    category = m.Category,
                    price = m.Price,
                    imageUrl = m.ImageUrl,
                    isAvailable = m.IsAvailable,
                    stockQuantity = m.StockQuantity,
                    vendorId = m.VendorId,
                    vendorName = m.Vendor != null ? m.Vendor.VendorName : "Unknown Stall"
                })
                .ToListAsync();

            return Ok(new
            {
                items,
                totalItems = filteredCount,
                page,
                pageSize,
                totalPages,
                summary = new
                {
                    total = globalTotal,
                    available = globalAvailable,
                    unavailable = globalUnavailable,
                    lowStock = globalLowStock,
                    outOfStock = globalOutOfStock
                }
            });
        }

        [HttpGet("filters")]
        public async Task<IActionResult> GetFilters()
        {
            var categories = await _context.MenuItems
                .Select(m => m.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var vendors = await _context.Vendors
                .OrderBy(v => v.VendorName)
                .Select(v => new
                {
                    id = v.VendorId,
                    name = v.VendorName,
                    isActive = v.IsActive
                })
                .ToListAsync();

            return Ok(new
            {
                categories,
                vendors
            });
        }
    }
}
