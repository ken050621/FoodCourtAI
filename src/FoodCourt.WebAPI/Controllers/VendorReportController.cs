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

        private static (DateTime start, DateTime end) ParseDateRange(DateTime? startDate, DateTime? endDate, int defaultDays = 30)
        {
            DateTime start;
            DateTime end;

            if (startDate.HasValue)
            {
                // Interpret input as start of day in UTC+8 (Malaysia time: UTC = local - 8h)
                start = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc).AddHours(-8);
            }
            else
            {
                start = DateTime.UtcNow.AddDays(-defaultDays);
            }

            if (endDate.HasValue)
            {
                // Include entire end day up to 23:59:59.999 in UTC+8
                end = DateTime.SpecifyKind(endDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc).AddHours(-8);
            }
            else
            {
                end = DateTime.UtcNow;
            }

            return (start, end);
        }

        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var (start, end) = ParseDateRange(startDate, endDate, 30);

            var rawOrders = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => vo.VendorId == vendorId && (vo.Order!.PaymentStatus == "Paid" || (vo.Order.PaymentMethod == "cash" && vo.Order.PaymentStatus != "Cancelled")) && vo.Order.CreatedAt >= start && vo.Order.CreatedAt <= end)
                .ToListAsync();

            var dailyData = rawOrders
                .GroupBy(vo => vo.Order!.CreatedAt.Date)
                .OrderBy(g => g.Key)
                .Select(g => {
                    var gross = g.Sum(vo => vo.VendorTotal);
                    var disc = g.Where(vo => vo.Order!.CustomerId != null).Sum(vo => Math.Round(vo.VendorTotal * 0.10m, 2));
                    return new
                    {
                        Date = g.Key.ToString("yyyy-MM-dd"),
                        TotalOrders = g.Select(vo => vo.OrderId).Distinct().Count(),
                        Revenue = gross,
                        GrossEarnings = gross,
                        AbsorbedDiscount = disc,
                        CustomerPaid = gross - disc
                    };
                })
                .ToList();

            return Ok(dailyData);
        }

        [HttpGet("monthly")]
        public async Task<IActionResult> GetMonthlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var (start, end) = ParseDateRange(startDate, endDate, 365);

            var rawOrders = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => vo.VendorId == vendorId && (vo.Order!.PaymentStatus == "Paid" || (vo.Order.PaymentMethod == "cash" && vo.Order.PaymentStatus != "Cancelled")) && vo.Order.CreatedAt >= start && vo.Order.CreatedAt <= end)
                .ToListAsync();

            var monthlyData = rawOrders
                .GroupBy(vo => new { vo.Order!.CreatedAt.Year, vo.Order!.CreatedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => {
                    var gross = g.Sum(vo => vo.VendorTotal);
                    var disc = g.Where(vo => vo.Order!.CustomerId != null).Sum(vo => Math.Round(vo.VendorTotal * 0.10m, 2));
                    return new
                    {
                        Month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("yyyy-MMM"),
                        TotalOrders = g.Select(vo => vo.OrderId).Distinct().Count(),
                        Revenue = gross,
                        GrossEarnings = gross,
                        AbsorbedDiscount = disc,
                        CustomerPaid = gross - disc
                    };
                })
                .ToList();

            return Ok(monthlyData);
        }

        [HttpGet("top-items")]
        public async Task<IActionResult> GetTopItems([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var (start, end) = ParseDateRange(startDate, endDate, 30);

            var topItems = await _context.OrderItems
                .Include(oi => oi.VendorOrder).ThenInclude(vo => vo!.Order)
                .Include(oi => oi.MenuItem)
                .Where(oi => oi.VendorOrder!.VendorId == vendorId && (oi.VendorOrder!.Order!.PaymentStatus == "Paid" || oi.VendorOrder.Order.PaymentMethod == "cash") && oi.VendorOrder.Order.CreatedAt >= start && oi.VendorOrder.Order.CreatedAt <= end)
                .GroupBy(oi => new { oi.MenuItemId, oi.MenuItem!.Name })
                .Select(g => new
                {
                    MenuItemId = g.Key.MenuItemId,
                    Name = g.Key.Name,
                    ItemName = g.Key.Name,
                    QuantitySold = g.Sum(oi => oi.Quantity),
                    Revenue = g.Sum(oi => oi.Subtotal)
                })
                .OrderByDescending(i => i.QuantitySold)
                .Take(10)
                .ToListAsync();

            return Ok(topItems);
        }
    }
}
