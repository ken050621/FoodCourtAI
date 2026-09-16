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
        private readonly IWebHostEnvironment _env;

        public MenuItemController(FoodCourtDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet("vendor/{vendorId}")]
        public async Task<IActionResult> GetVendorMenu(int vendorId)
        {
            var menuItems = await _context.MenuItems
                .Where(m => m.VendorId == vendorId)
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    img = m.ImageUrl,
                    category = m.Category,
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable,
                    modifiers = m.ModifierSections.Select(s => new {
                        id = s.Id,
                        name = s.Name,
                        options = s.Options.Select(o => new {
                            id = o.Id,
                            name = o.Name
                        })
                    })
                })
                .ToListAsync();

            return Ok(menuItems);
        }




                [HttpPost("recommendations")]
        public async Task<IActionResult> GetRecommendations([FromBody] List<int> cartItemIds)
        {
            var antecedents = new List<int>();
            if (cartItemIds != null) antecedents.AddRange(cartItemIds);

            if (User.Identity.IsAuthenticated && User.IsInRole("Customer"))
            {
                var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(idClaim, out int cid))
                {
                    var pastItems = await _context.OrderItems
                        .Where(oi => oi.VendorOrder.Order.CustomerId == cid)
                        .GroupBy(oi => oi.MenuItemId)
                        .OrderByDescending(g => g.Count())
                        .Select(g => g.Key)
                        .Take(3)
                        .ToListAsync();
                    
                    antecedents.AddRange(pastItems);
                }
            }

            antecedents = antecedents.Distinct().ToList();

            if (!antecedents.Any())
                return Ok(new List<object>());

            var recommendedItemIds = await _context.AssociationRules
                .Where(ar => antecedents.Contains(ar.AntecedentItemId) && !antecedents.Contains(ar.ConsequentItemId))
                .OrderByDescending(ar => ar.Lift)
                .ThenByDescending(ar => ar.Confidence)
                .Select(ar => ar.ConsequentItemId)
                .Distinct()
                .Take(3)
                .ToListAsync();

            if (!recommendedItemIds.Any())
                return Ok(new List<object>());

            var recommendedItems = await _context.MenuItems
                .Where(m => recommendedItemIds.Contains(m.MenuItemId) && m.IsAvailable)
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    img = m.ImageUrl,
                    category = m.Category,
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable,
                    modifiers = m.ModifierSections.Select(s => new {
                        id = s.Id,
                        name = s.Name,
                        options = s.Options.Select(o => new {
                            id = o.Id,
                            name = o.Name
                        })
                    })
                })
                .ToListAsync();

            return Ok(recommendedItems);
        }

        [Authorize(Roles = "Vendor")]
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
                    img = m.ImageUrl,
                    category = m.Category,
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable,
                    modifiers = m.ModifierSections.Select(s => new {
                        id = s.Id,
                        name = s.Name,
                        options = s.Options.Select(o => new {
                            id = o.Id,
                            name = o.Name
                        })
                    })
                })
                .ToListAsync();

            return Ok(menuItems);
        }

        [Authorize(Roles = "Vendor")]
        [HttpPost]
        public async Task<IActionResult> AddMenuItem([FromForm] MenuItemDto request)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

            var menuItem = new MenuItem
            {
                VendorId = vendorId.Value,
                Name = request.Name,
                Description = request.Description,
                Category = string.IsNullOrWhiteSpace(request.Category) ? "Main" : request.Category,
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
                    // Ignore or handle parsing error
                    System.Console.WriteLine("Failed to parse CustomizationConfig: " + ex.Message);
                }
            }

            if (request.Image != null)
            {
                menuItem.ImageUrl = await SaveImageAsync(request.Image);
            }

            _context.MenuItems.Add(menuItem);
            await _context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        [Authorize(Roles = "Vendor")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMenuItem(int id, [FromForm] MenuItemDto request)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized();

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            menuItem.Name = request.Name;
            menuItem.Description = request.Description;
            menuItem.Category = string.IsNullOrWhiteSpace(request.Category) ? "Main" : request.Category;
            menuItem.Price = request.Price;
            menuItem.StockQuantity = request.Stock;
            menuItem.IsAvailable = request.IsAvailable;

            if (request.Image != null)
            {
                menuItem.ImageUrl = await SaveImageAsync(request.Image);
            }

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

            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized();

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            _context.MenuItems.Remove(menuItem);
            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [Authorize]
        [HttpPut("{id}/toggle")]
        public async Task<IActionResult> ToggleAvailability(int id)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized();

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            menuItem.IsAvailable = !menuItem.IsAvailable;
            await _context.SaveChangesAsync();
            return Ok(new { success = true, isAvailable = menuItem.IsAvailable });
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_env.WebRootPath, "images", "menu");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }
            return "/images/menu/" + uniqueFileName;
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
        public IFormFile? Image { get; set; }
        public string? CustomizationConfig { get; set; }
    }
}
