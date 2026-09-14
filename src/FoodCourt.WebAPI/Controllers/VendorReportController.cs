using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using System.Security.Claims;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/vendor/reports")]
    [Authorize(Roles = "Vendor")]
    public class VendorReportController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public VendorReportController(FoodCourtDbContext context)
        {
            _context = context;
        }

        private async Task<int?> GetVendorId()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) return null;

            var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserId == userId);
            return vendor?.VendorId;
        }

        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;

            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var rawData = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => vo.VendorId == vendorId && (vo.Order!.PaymentStatus == "Paid" || vo.Order.PaymentMethod == "cash") && vo.Order.CreatedAt >= start && vo.Order.CreatedAt <= end)
                .GroupBy(vo => vo.Order!.CreatedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalOrders = g.Select(vo => vo.OrderId).Distinct().Count(),
                    Revenue = g.Sum(vo => vo.VendorTotal)
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            var dailyData = rawData.Select(d => new
            {
                Date = d.Date.ToString("yyyy-MM-dd"),
                d.TotalOrders,
                d.Revenue
            }).ToList();

            if (!dailyData.Any()) return BadRequest(new { message = "No data found for the selected dates." });

            return Ok(dailyData);
        }

        [HttpGet("monthly")]
        public async Task<IActionResult> GetMonthlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-365);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;

            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var rawData = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => vo.VendorId == vendorId && (vo.Order!.PaymentStatus == "Paid" || vo.Order.PaymentMethod == "cash") && vo.Order.CreatedAt >= start && vo.Order.CreatedAt <= end)
                .GroupBy(vo => new { vo.Order!.CreatedAt.Year, vo.Order!.CreatedAt.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalOrders = g.Select(vo => vo.OrderId).Distinct().Count(),
                    Revenue = g.Sum(vo => vo.VendorTotal)
                })
                .OrderBy(m => m.Year).ThenBy(m => m.Month)
                .ToListAsync();

            var monthlyData = rawData.Select(d => new
            {
                Month = new DateTime(d.Year, d.Month, 1).ToString("yyyy-MMM"),
                d.TotalOrders,
                d.Revenue
            }).ToList();

            if (!monthlyData.Any()) return BadRequest(new { message = "No data found for the selected dates." });

            return Ok(monthlyData);
        }

        [HttpGet("top-items")]
        public async Task<IActionResult> GetTopItems([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;

            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var topItems = await _context.OrderItems
                .Include(oi => oi.VendorOrder).ThenInclude(vo => vo!.Order)
                .Include(oi => oi.MenuItem)
                .Where(oi => oi.VendorOrder!.VendorId == vendorId && (oi.VendorOrder!.Order!.PaymentStatus == "Paid" || oi.VendorOrder.Order.PaymentMethod == "cash") && oi.VendorOrder.Order.CreatedAt >= start && oi.VendorOrder.Order.CreatedAt <= end)
                .GroupBy(oi => new { oi.MenuItemId, oi.MenuItem!.Name })
                .Select(g => new
                {
                    MenuItemId = g.Key.MenuItemId,
                    Name = g.Key.Name,
                    QuantitySold = g.Sum(oi => oi.Quantity),
                    Revenue = g.Sum(oi => oi.Subtotal)
                })
                .OrderByDescending(i => i.QuantitySold)
                .Take(10)
                .ToListAsync();

            if (!topItems.Any()) return BadRequest(new { message = "No data found for the selected dates." });

            return Ok(topItems);
        }
    }
}
