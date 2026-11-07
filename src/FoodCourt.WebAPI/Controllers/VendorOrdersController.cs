using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/vendor/orders")]
    [Authorize(Roles = "Vendor")]
    public class VendorOrdersController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;
        public VendorOrdersController(FoodCourtDbContext context)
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

        // GET: api/vendor/orders
        [HttpGet]
        public async Task<IActionResult> GetOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? status = null, [FromQuery] string sortBy = "id", [FromQuery] bool sortDesc = true)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var query = _context.VendorOrders
                .Include(o => o.Order)
                    .ThenInclude(o => o!.Table)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Where(o => o.VendorId == vendorId && (o.Order!.PaymentStatus == "Paid" || o.Order!.PaymentMethod == "cash"))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchTrimmed = search.Trim();
                var searchLower = searchTrimmed.ToLower();
                var numericPart = searchTrimmed.StartsWith("#") ? searchTrimmed.Substring(1) : searchTrimmed;
                bool isNumeric = int.TryParse(numericPart, out int orderId);
                query = query.Where(o => 
                    (isNumeric && (o.OrderId == orderId || o.VendorOrderId == orderId)) ||
                    (o.Order != null && o.Order.Table != null && o.Order.Table.TableNumber != null && o.Order.Table.TableNumber.ToLower().Contains(searchLower)) ||
                    o.OrderItems.Any(oi => oi.MenuItem != null && oi.MenuItem.Name != null && oi.MenuItem.Name.ToLower().Contains(searchLower))
                );
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "Active")
                {
                    query = query.Where(o => o.Status == "Pending" || o.Status == "Preparing" || o.Status == "Ready");
                }
                else
                {
                    query = query.Where(o => o.Status == status);
                }
            }

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            if (sortBy == "id")
            {
                query = sortDesc ? query.OrderByDescending(o => o.OrderId) : query.OrderBy(o => o.OrderId);
            }
            else
            {
                query = sortDesc ? query.OrderByDescending(o => o.Order!.CreatedAt) : query.OrderBy(o => o.Order!.CreatedAt);
            }

            var orders = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new
                {
                    id = o.VendorOrderId,
                    orderId = o.OrderId,
                    status = o.Status,
                    created = o.Order!.CreatedAt,
                    time = o.Order.CreatedAt.ToLocalTime().ToString("hh:mm tt"),
                    vendorTotal = o.VendorTotal,
                    grossTotal = o.VendorTotal,
                    isMember = o.Order.CustomerId != null,
                    discountAmount = o.Order.CustomerId != null ? Math.Round(o.VendorTotal * 0.10m, 2) : 0m,
                    customerPays = o.VendorTotal - (o.Order.CustomerId != null ? Math.Round(o.VendorTotal * 0.10m, 2) : 0m),
                    vendorEarnings = o.VendorTotal,
                    paymentMethod = o.Order.PaymentMethod ?? "online",
                    paymentStatus = o.Order.PaymentStatus,
                    tableNumber = o.Order.Table != null ? o.Order.Table.TableNumber : "?",
                    items = o.OrderItems.Select(oi => new
                    {
                        name = oi.MenuItem!.Name,
                        quantity = oi.Quantity,
                        subtotal = oi.UnitPrice * oi.Quantity,
                        notes = oi.Notes,
                        customizations = oi.Customizations
                    })
                })
                .ToListAsync();

            return Ok(new
            {
                data = orders,
                page,
                pageSize,
                totalItems,
                totalPages,
                pagination = new
                {
                    currentPage = page,
                    pageSize,
                    totalItems,
                    totalPages
                }
            });
        }

        // GET: api/vendor/orders/dashboard
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });
            var vendor = await _context.Vendors.FindAsync(vendorId);

            // Valid orders for the vendor
            var validOrdersQuery = _context.VendorOrders
                .Where(o => o.VendorId == vendorId && (o.Order!.PaymentStatus == "Paid" || o.Order!.PaymentMethod == "cash"));

            var allStatuses = await validOrdersQuery.Select(o => o.Status).ToListAsync();
            
            // Get today's revenue based on Malaysia Time (UTC+8)
            var startOfTodayUtc = DateTime.UtcNow.AddHours(8).Date.AddHours(-8);
            var todayRevenue = await validOrdersQuery
                .Where(o => o.Order!.CreatedAt >= startOfTodayUtc)
                .SumAsync(o => (decimal?)o.VendorTotal) ?? 0m;

            var recentOrders = await validOrdersQuery
                .Include(o => o.Order).ThenInclude(o => o!.Table)
                .OrderByDescending(o => o.Order!.CreatedAt)
                .Take(10)
                .Select(o => new {
                    id = o.VendorOrderId,
                    orderId = o.OrderId,
                    status = o.Status,
                    time = o.Order!.CreatedAt.ToLocalTime().ToString("hh:mm tt"),
                    tableNumber = o.Order.Table != null ? o.Order.Table.TableNumber : "?",
                    vendorTotal = o.VendorTotal,
                    grossTotal = o.VendorTotal,
                    isMember = o.Order.CustomerId != null,
                    discountAmount = o.Order.CustomerId != null ? Math.Round(o.VendorTotal * 0.10m, 2) : 0m,
                    customerPays = o.VendorTotal - (o.Order.CustomerId != null ? Math.Round(o.VendorTotal * 0.10m, 2) : 0m),
                    vendorEarnings = o.VendorTotal,
                    paymentMethod = o.Order.PaymentMethod ?? "online",
                    paymentStatus = o.Order.PaymentStatus
                })
                .ToListAsync();

            return Ok(new {
                vendorName = vendor?.VendorName ?? "Vendor",
                totalOrders = allStatuses.Count,
                pendingCount = allStatuses.Count(s => s == "Pending"),
                preparingCount = allStatuses.Count(s => s == "Preparing"),
                readyCount = allStatuses.Count(s => s == "Ready"),
                completedCount = allStatuses.Count(s => s == "Completed"),
                todayRevenue = todayRevenue,
                recentOrders = recentOrders
            });
        }

        // PUT: api/vendor/orders/{id}/status
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] StatusUpdateDto dto)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var order = await _context.VendorOrders.FirstOrDefaultAsync(o => o.VendorOrderId == id && o.VendorId == vendorId);
            if (order == null) return NotFound();

            // Simple validation of state transitions
            var allowed = (order.Status == "Pending" && dto.Status == "Preparing") ||
                          (order.Status == "Preparing" && dto.Status == "Ready") ||
                          (order.Status == "Ready" && dto.Status == "Completed");
            if (!allowed) return BadRequest(new { message = "Invalid status transition" });

            order.Status = dto.Status;
            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }

    public class StatusUpdateDto
    {
        public string Status { get; set; } = string.Empty;
    }
}
