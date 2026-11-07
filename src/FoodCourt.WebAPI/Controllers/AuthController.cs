using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.DTOs;
using FoodCourt.WebAPI.Models;
using FoodCourt.WebAPI.Services;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            FoodCourtDbContext context,
            IEmailService emailService,
            ILogger<AuthController> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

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

            var adminCount = await _context.SystemUsers.CountAsync(u => u.Role == "Admin");
            if (adminCount <= 1) return BadRequest(new { message = "Cannot delete the last admin account." });

            _context.SystemUsers.Remove(admin);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Admin deleted successfully." });
        }

        [HttpPost("register-customer")]
        public async Task<IActionResult> RegisterCustomer([FromBody] RegisterCustomerRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new { message = "Username, email, and password are required." });

            var trimmedUsername = request.Username.Trim();
            if (trimmedUsername.Length < 3 || trimmedUsername.Length > 50)
                return BadRequest(new { message = "Username must be between 3 and 50 characters." });

            if (!System.Text.RegularExpressions.Regex.IsMatch(trimmedUsername, @"^[a-zA-Z0-9_\-.@]+$"))
                return BadRequest(new { message = "Username can only contain alphanumeric characters, underscores, hyphens, periods, and @." });

            var trimmedEmail = request.Email.Trim().ToLowerInvariant();
            var emailValidator = new System.ComponentModel.DataAnnotations.EmailAddressAttribute();
            if (!emailValidator.IsValid(trimmedEmail) || trimmedEmail.Length > 100)
                return BadRequest(new { message = "A valid email address is required." });

            if (request.Password.Length < 6 || request.Password.Length > 100)
                return BadRequest(new { message = "Password must be between 6 and 100 characters." });

            var existingUsername = await _context.SystemUsers.FirstOrDefaultAsync(u => u.Username.ToLower() == trimmedUsername.ToLower());
            if (existingUsername != null)
                return BadRequest(new { message = "Username already exists." });

            var existingEmail = await _context.SystemUsers.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == trimmedEmail);
            if (existingEmail != null)
                return BadRequest(new { message = "Email address is already in use." });

            var newCustomer = new SystemUser
            {
                Username = trimmedUsername,
                Email = trimmedEmail,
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

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            var genericResponse = Ok(new { message = "If an account with that email address exists, a password reset link has been sent." });

            if (string.IsNullOrWhiteSpace(request.Email))
                return genericResponse;

            var trimmedEmail = request.Email.Trim().ToLowerInvariant();

            // Only registered Customer accounts can use forgot password.
            // Admin and Vendor accounts are explicitly excluded from password reset.
            var customer = await _context.SystemUsers
                .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == trimmedEmail && u.Role == "Customer");

            if (customer == null)
            {
                // Return generic response without revealing existence or account role
                return genericResponse;
            }

            // Invalidate any existing unused reset tokens for this customer
            var activeTokens = await _context.PasswordResetTokens
                .Where(t => t.UserId == customer.UserId && t.UsedAt == null && t.ExpiresAt > DateTime.UtcNow)
                .ToListAsync();

            foreach (var activeToken in activeTokens)
            {
                activeToken.UsedAt = DateTime.UtcNow;
            }

            // Generate cryptographically secure random token (32 bytes = 256 bits)
            var tokenBytes = RandomNumberGenerator.GetBytes(32);
            var rawToken = Convert.ToHexString(tokenBytes).ToLowerInvariant();

            // Store SHA-256 hash of token in database
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
            var tokenHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

            var resetToken = new PasswordResetToken
            {
                UserId = customer.UserId,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                CreatedAt = DateTime.UtcNow,
                UsedAt = null
            };

            _context.PasswordResetTokens.Add(resetToken);
            await _context.SaveChangesAsync();

            // Construct reset link using current request host or configured public url
            var resetLink = $"{Request.Scheme}://{Request.Host}/customer/reset-password.html?token={rawToken}";

            // Send password reset email
            await _emailService.SendPasswordResetEmailAsync(customer.Email!, customer.Username, resetLink);

            return genericResponse;
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { message = "Token and new password are required." });

            if (request.NewPassword.Length < 6 || request.NewPassword.Length > 100)
                return BadRequest(new { message = "Password must be between 6 and 100 characters." });

            // Hash the incoming raw token with SHA-256
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(request.Token.Trim().ToLowerInvariant()));
            var tokenHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

            var tokenRecord = await _context.PasswordResetTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

            if (tokenRecord == null || tokenRecord.UsedAt != null || tokenRecord.ExpiresAt < DateTime.UtcNow)
            {
                return BadRequest(new { message = "Invalid or expired password reset link." });
            }

            if (tokenRecord.User == null || tokenRecord.User.Role != "Customer")
            {
                return BadRequest(new { message = "Invalid password reset request." });
            }

            // Update password hash and mark token as used
            tokenRecord.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            tokenRecord.UsedAt = DateTime.UtcNow;

            // Invalidate any other active tokens for this user
            var otherTokens = await _context.PasswordResetTokens
                .Where(t => t.UserId == tokenRecord.UserId && t.TokenId != tokenRecord.TokenId && t.UsedAt == null)
                .ToListAsync();

            foreach (var ot in otherTokens)
            {
                ot.UsedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Password has been reset successfully. You can now log in with your new password." });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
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
