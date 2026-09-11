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
        public async Task<IActionResult> GetOrders()
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var orders = await _context.VendorOrders
                .Where(o => o.VendorId == vendorId)
                .Include(o => o.Order)
                    .ThenInclude(o => o!.Table)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Select(o => new
                {
                    id = o.VendorOrderId,
                    status = o.Status,
                    created = o.Order!.CreatedAt,
                    total = o.VendorTotal,
                    tableRef = o.Order.Table != null ? "Table " + o.Order.Table.TableNumber : "Table ?",
                    items = o.OrderItems.Select(oi => new
                    {
                        name = oi.MenuItem!.Name,
                        qty = oi.Quantity,
                        price = oi.UnitPrice
                    })
                })
                .ToListAsync();
            return Ok(orders);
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
                          (order.Status == "Preparing" && dto.Status == "Ready");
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
