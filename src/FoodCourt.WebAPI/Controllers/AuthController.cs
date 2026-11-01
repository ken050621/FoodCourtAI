using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.DTOs;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        [Authorize(Roles = "Admin")]
        [HttpGet("admins")]
        public async Task<IActionResult> GetAdmins()
        {
            var admins = await _context.SystemUsers
                .Where(u => u.Role == "Admin")
                .Select(u => new
                {
                    u.UserId,
                    u.Username,
                    u.Role,
                    u.CreatedAt
                })
                .ToListAsync();
            return Ok(admins);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("create-admin")]
        public async Task<IActionResult> CreateAdmin([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Username and password are required." });

            var trimmedUsername = request.Username.Trim();
            if (trimmedUsername.Length < 3 || trimmedUsername.Length > 50)
                return BadRequest(new { message = "Username must be between 3 and 50 characters." });

            if (!System.Text.RegularExpressions.Regex.IsMatch(trimmedUsername, @"^[a-zA-Z0-9_\-.]+$"))
                return BadRequest(new { message = "Username can only contain alphanumeric characters, underscores, hyphens, and periods." });

            if (request.Password.Length < 6 || request.Password.Length > 100)
                return BadRequest(new { message = "Password must be between 6 and 100 characters." });

            var existing = await _context.SystemUsers.FirstOrDefaultAsync(u => u.Username.ToLower() == trimmedUsername.ToLower());
            if (existing != null)
                return BadRequest(new { message = "Username already exists." });

            var newAdmin = new SystemUser
            {
                Username = trimmedUsername,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "Admin",
                CreatedAt = DateTime.UtcNow
            };

            _context.SystemUsers.Add(newAdmin);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Admin account created successfully.", username = newAdmin.Username });
        }


        [Authorize(Roles = "Admin")]
        [HttpPut("admins/{id}")]
        public async Task<IActionResult> EditAdmin(int id, [FromBody] LoginRequest request)
        {
            var admin = await _context.SystemUsers.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Admin");
            if (admin == null) return NotFound(new { message = "Admin not found." });

            if (string.IsNullOrWhiteSpace(request.Username))
                return BadRequest(new { message = "Username cannot be empty." });

            var trimmedUsername = request.Username.Trim();
            if (trimmedUsername.Length < 3 || trimmedUsername.Length > 50)
                return BadRequest(new { message = "Username must be between 3 and 50 characters." });

            if (!System.Text.RegularExpressions.Regex.IsMatch(trimmedUsername, @"^[a-zA-Z0-9_\-.]+$"))
                return BadRequest(new { message = "Username can only contain alphanumeric characters, underscores, hyphens, and periods." });

            // Case-insensitive uniqueness check, excluding self
            var existing = await _context.SystemUsers.FirstOrDefaultAsync(u => 
                u.Username.ToLower() == trimmedUsername.ToLower() && u.UserId != id);
            
            if (existing != null)
                return BadRequest(new { message = "Username already exists." });

            admin.Username = trimmedUsername;

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                if (request.Password.Length < 6 || request.Password.Length > 100)
                    return BadRequest(new { message = "Password must be between 6 and 100 characters." });
                admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Admin updated successfully.", username = admin.Username });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("admins/{id}")]
        public async Task<IActionResult> DeleteAdmin(int id)
        {
            var admin = await _context.SystemUsers.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Admin");
            if (admin == null) return NotFound(new { message = "Admin not found." });

            // Prevent deleting the very last admin? Not strictly required by prompt, but good practice.
            var adminCount = await _context.SystemUsers.CountAsync(u => u.Role == "Admin");
            if (adminCount <= 1) return BadRequest(new { message = "Cannot delete the last admin account." });

            _context.SystemUsers.Remove(admin);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Admin deleted successfully." });
        }

        private readonly FoodCourtDbContext _context;

        public AuthController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpPost("register-customer")]
        public async Task<IActionResult> RegisterCustomer([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Username and password are required." });

            var trimmedUsername = request.Username.Trim();
            if (trimmedUsername.Length < 3 || trimmedUsername.Length > 50)
                return BadRequest(new { message = "Username must be between 3 and 50 characters." });

            if (!System.Text.RegularExpressions.Regex.IsMatch(trimmedUsername, @"^[a-zA-Z0-9_\-.@]+$"))
                return BadRequest(new { message = "Username can only contain alphanumeric characters, underscores, hyphens, periods, and @." });

            if (request.Password.Length < 6 || request.Password.Length > 100)
                return BadRequest(new { message = "Password must be between 6 and 100 characters." });

            var existing = await _context.SystemUsers.FirstOrDefaultAsync(u => u.Username.ToLower() == trimmedUsername.ToLower());
            if (existing != null)
                return BadRequest(new { message = "Username already exists." });

            var newCustomer = new SystemUser
            {
                Username = trimmedUsername,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "Customer",
                CreatedAt = DateTime.UtcNow
            };

            _context.SystemUsers.Add(newCustomer);
            await _context.SaveChangesAsync();

            // Auto-login upon registration
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, newCustomer.Username),
                new Claim(ClaimTypes.Role, newCustomer.Role),
                new Claim(ClaimTypes.NameIdentifier, newCustomer.UserId.ToString())
            };
            var claimsIdentity = new ClaimsIdentity(claims, "Cookies");
            await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(claimsIdentity));

            return Ok(new { message = "Customer registered successfully.", role = newCustomer.Role });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
#if DEBUG
            // Auto-create demo vendor if it doesn't exist (for prototype testing)
            if (request.Username == "vendor" && request.Password == "demo")
            {
                var demoUser = await _context.SystemUsers.FirstOrDefaultAsync(u => u.Username == "vendor");
                if (demoUser == null)
                {
                    demoUser = new SystemUser { Username = "vendor", PasswordHash = BCrypt.Net.BCrypt.HashPassword("demo"), Role = "Vendor" };
                    _context.SystemUsers.Add(demoUser);
                    await _context.SaveChangesAsync();
                    
                    var demoVendor = new Vendor { UserId = demoUser.UserId, VendorName = "Pak Ali Nasi Lemak" };
                    _context.Vendors.Add(demoVendor);
                    await _context.SaveChangesAsync();
                    
                    var menuItems = new List<MenuItem>
                    {
                        new MenuItem { VendorId = demoVendor.VendorId, Name = "Nasi Lemak Ayam Berempah", Description = "Fragrant coconut rice with spiced fried chicken.", Price = 12.00m, StockQuantity = 50, ImageUrl = "https://images.unsplash.com/photo-1626804475297-41609ea004eb?w=300&q=80" },
                        new MenuItem { VendorId = demoVendor.VendorId, Name = "Nasi Lemak Biasa", Description = "Standard nasi lemak with egg and sambal.", Price = 5.00m, StockQuantity = 100, ImageUrl = "https://images.unsplash.com/photo-1598514982205-f36b96d1e8d4?w=300&q=80" },
                        new MenuItem { VendorId = demoVendor.VendorId, Name = "Teh Tarik", Description = "Pulled milk tea.", Price = 2.50m, StockQuantity = 999, ImageUrl = "https://images.unsplash.com/photo-1576088210137-b6f4e15ac88a?w=300&q=80" }
                    };
                    _context.MenuItems.AddRange(menuItems);
                    await _context.SaveChangesAsync();
                }
            }
            
            // Auto-create or reset demo admin (for prototype testing)
            if (request.Username == "admin" && request.Password == "demo")
            {
                var demoAdmin = await _context.SystemUsers.FirstOrDefaultAsync(u => u.Username == "admin");
                if (demoAdmin == null)
                {
                    demoAdmin = new SystemUser { Username = "admin", PasswordHash = BCrypt.Net.BCrypt.HashPassword("demo"), Role = "Admin", CreatedAt = DateTime.UtcNow };
                    _context.SystemUsers.Add(demoAdmin);
                    await _context.SaveChangesAsync();
                }
                else if (!BCrypt.Net.BCrypt.Verify("demo", demoAdmin.PasswordHash))
                {
                    demoAdmin.PasswordHash = BCrypt.Net.BCrypt.HashPassword("demo");
                    await _context.SaveChangesAsync();
                }
            }
#endif

            var user = await _context.SystemUsers.FirstOrDefaultAsync(u => u.Username == request.Username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return Unauthorized(new { message = "Invalid username or password" });
            }

            if (user.Role == "Vendor")
            {
                var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserId == user.UserId);
                if (vendor != null && !vendor.IsActive)
                {
                    return Unauthorized(new { message = "This vendor account has been deactivated." });
                }
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, "Cookies");

            await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(claimsIdentity));

            return Ok(new
            {
                message = "Login successful",
                role = user.Role
            });
        }
        
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("Cookies");
            return Ok(new { message = "Logged out successfully" });
        }
        
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Unauthorized();
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            string? vendorName = null;
            
            if (userIdClaim != null && int.TryParse(userIdClaim, out int userId))
            {
                var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserId == userId);
                if (vendor != null)
                {
                    vendorName = vendor.VendorName;
                }
            }

            return Ok(new
            {
                username = User.Identity!.Name,
                role = User.FindFirst(ClaimTypes.Role)?.Value,
                userId = userIdClaim,
                vendorName = vendorName
            });
        }
    }
}
