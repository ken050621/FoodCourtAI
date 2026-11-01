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

        private static bool ValidateImageUpload(Microsoft.AspNetCore.Http.IFormFile? file, out string? errorMessage)
        {
            errorMessage = null;
            if (file == null) return true;

            // 1. Max size: 5MB
            if (file.Length > 5 * 1024 * 1024)
            {
                errorMessage = "Image file size must not exceed 5MB.";
                return false;
            }

            // 2. Extension whitelist
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowedExts.Contains(ext))
            {
                errorMessage = "Invalid image extension. Only .jpg, .jpeg, .png, and .webp are allowed.";
                return false;
            }

            // 3. MIME type whitelist
            var allowedMimes = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!allowedMimes.Contains(file.ContentType.ToLowerInvariant()))
            {
                errorMessage = "Invalid image content type.";
                return false;
            }

            // 4. Magic bytes verification
            try
            {
                using var stream = file.OpenReadStream();
                byte[] header = new byte[12];
                int bytesRead = stream.Read(header, 0, header.Length);
                if (bytesRead < 4)
                {
                    errorMessage = "Corrupt or invalid image file.";
                    return false;
                }

                // JPEG: 0xFF, 0xD8, 0xFF
                bool isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
                // PNG: 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A
                bool isPng = bytesRead >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                             header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
                // WEBP: "RIFF" at offset 0, "WEBP" at offset 8
                bool isWebp = bytesRead >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                              header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

                if (!isJpeg && !isPng && !isWebp)
                {
                    errorMessage = "Uploaded file signature does not match a valid image format.";
                    return false;
                }
            }
            catch
            {
                errorMessage = "Error verifying image file integrity.";
                return false;
            }

            return true;
        }

        // POST: api/vendor/menu
        [HttpPost]
        public async Task<IActionResult> CreateMenuItem([FromForm] MenuItemDto request)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { message = "Item name is required." });
            if (request.Name.Trim().Length > 100)
                return BadRequest(new { message = "Item name cannot exceed 100 characters." });
            if (request.Price < 0 || request.Price > 10000)
                return BadRequest(new { message = "Price must be between 0 and 10,000." });
            if (request.Stock < 0 || request.Stock > 100)
                return BadRequest(new { message = "Stock quantity must be between 0 and 100." });

            if (!ValidateImageUpload(request.Image, out var imgError))
                return BadRequest(new { message = imgError });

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

            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { message = "Item name is required." });
            if (request.Name.Trim().Length > 100)
                return BadRequest(new { message = "Item name cannot exceed 100 characters." });
            if (request.Price < 0 || request.Price > 10000)
                return BadRequest(new { message = "Price must be between 0 and 10,000." });
            if (request.Stock < 0 || request.Stock > 100)
                return BadRequest(new { message = "Stock quantity must be between 0 and 100." });

            if (!ValidateImageUpload(request.Image, out var imgError))
                return BadRequest(new { message = imgError });

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            menuItem.Name = request.Name.Trim();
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
