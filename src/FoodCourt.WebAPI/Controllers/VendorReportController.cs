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

        private static (DateTime startUtc, DateTime endUtc, DateTime startLocal, DateTime endLocal) ParseDateRange(DateTime? startDate, DateTime? endDate, int defaultDays = 30)
        {
            var nowMyt = DateTime.UtcNow.AddHours(8);
            var todayMyt = nowMyt.Date;

            DateTime startLocal;
            DateTime endLocal;

            if (startDate.HasValue)
            {
                startLocal = startDate.Value.Date;
            }
            else
            {
                startLocal = defaultDays == 365 
                    ? new DateTime(todayMyt.Year, 1, 1) 
                    : (defaultDays >= 365 * 4 ? new DateTime(todayMyt.Year - 4, 1, 1) : todayMyt.AddDays(-defaultDays));
            }

            if (endDate.HasValue)
            {
                endLocal = endDate.Value.Date;
            }
            else
            {
                endLocal = defaultDays >= 365 ? new DateTime(todayMyt.Year, 12, 31) : todayMyt;
            }

            var startUtc = DateTime.SpecifyKind(startLocal, DateTimeKind.Utc).AddHours(-8);
            var endUtc = DateTime.SpecifyKind(endLocal.AddDays(1), DateTimeKind.Utc).AddHours(-8);

            return (startUtc, endUtc, startLocal, endLocal);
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

            var (startUtc, endUtc, startLocal, endLocal) = ParseDateRange(startDate, endDate, 30);

            var rawOrders = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => vo.VendorId == vendorId && (vo.Order!.PaymentStatus == "Paid" || (vo.Order.PaymentMethod == "cash" && vo.Order.PaymentStatus != "Cancelled")) && vo.Order.CreatedAt >= startUtc && vo.Order.CreatedAt < endUtc)
                .ToListAsync();

            var ordersByLocalDate = rawOrders
                .GroupBy(vo => vo.Order!.CreatedAt.AddHours(8).Date)
                .ToDictionary(g => g.Key, g => g.ToList());

            var dailyData = new List<object>();
            for (var d = startLocal; d <= endLocal; d = d.AddDays(1))
            {
                if (ordersByLocalDate.TryGetValue(d, out var group))
                {
                    var gross = group.Sum(vo => vo.VendorTotal);
                    var disc = group.Where(vo => vo.Order!.CustomerId != null).Sum(vo => Math.Round(vo.VendorTotal * 0.10m, 2));
                    dailyData.Add(new
                    {
                        Date = d.ToString("yyyy-MM-dd"),
                        TotalOrders = group.Select(vo => vo.OrderId).Distinct().Count(),
                        Revenue = gross,
                        GrossEarnings = gross,
                        AbsorbedDiscount = disc,
                        CustomerPaid = gross - disc
                    });
                }
                else
                {
                    dailyData.Add(new
                    {
                        Date = d.ToString("yyyy-MM-dd"),
                        TotalOrders = 0,
                        Revenue = 0m,
                        GrossEarnings = 0m,
                        AbsorbedDiscount = 0m,
                        CustomerPaid = 0m
                    });
                }
            }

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

            var (startUtc, endUtc, startLocal, endLocal) = ParseDateRange(startDate, endDate, 365);

            var rawOrders = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => vo.VendorId == vendorId && (vo.Order!.PaymentStatus == "Paid" || (vo.Order.PaymentMethod == "cash" && vo.Order.PaymentStatus != "Cancelled")) && vo.Order.CreatedAt >= startUtc && vo.Order.CreatedAt < endUtc)
                .ToListAsync();

            var ordersByLocalMonth = rawOrders
                .GroupBy(vo => {
                    var local = vo.Order!.CreatedAt.AddHours(8);
                    return (local.Year, local.Month);
                })
                .ToDictionary(g => g.Key, g => g.ToList());

            var monthlyData = new List<object>();
            var curMonth = new DateTime(startLocal.Year, startLocal.Month, 1);
            var endMonthLimit = new DateTime(endLocal.Year, endLocal.Month, 1);

            while (curMonth <= endMonthLimit)
            {
                var key = (curMonth.Year, curMonth.Month);
                if (ordersByLocalMonth.TryGetValue(key, out var group))
                {
                    var gross = group.Sum(vo => vo.VendorTotal);
                    var disc = group.Where(vo => vo.Order!.CustomerId != null).Sum(vo => Math.Round(vo.VendorTotal * 0.10m, 2));
                    monthlyData.Add(new
                    {
                        Month = curMonth.ToString("yyyy-MMM"),
                        TotalOrders = group.Select(vo => vo.OrderId).Distinct().Count(),
                        Revenue = gross,
                        GrossEarnings = gross,
                        AbsorbedDiscount = disc,
                        CustomerPaid = gross - disc
                    });
                }
                else
                {
                    monthlyData.Add(new
                    {
                        Month = curMonth.ToString("yyyy-MMM"),
                        TotalOrders = 0,
                        Revenue = 0m,
                        GrossEarnings = 0m,
                        AbsorbedDiscount = 0m,
                        CustomerPaid = 0m
                    });
                }

                curMonth = curMonth.AddMonths(1);
            }

            return Ok(monthlyData);
        }

        [HttpGet("yearly")]
        public async Task<IActionResult> GetYearlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var vendorId = await GetVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor not found" });

            var (startUtc, endUtc, startLocal, endLocal) = ParseDateRange(startDate, endDate, 365 * 5);

            var rawOrders = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => vo.VendorId == vendorId && (vo.Order!.PaymentStatus == "Paid" || (vo.Order.PaymentMethod == "cash" && vo.Order.PaymentStatus != "Cancelled")) && vo.Order.CreatedAt >= startUtc && vo.Order.CreatedAt < endUtc)
                .ToListAsync();

            var ordersByLocalYear = rawOrders
                .GroupBy(vo => vo.Order!.CreatedAt.AddHours(8).Year)
                .ToDictionary(g => g.Key, g => g.ToList());

            var yearlyData = new List<object>();
            for (int y = startLocal.Year; y <= endLocal.Year; y++)
            {
                if (ordersByLocalYear.TryGetValue(y, out var group))
                {
                    var gross = group.Sum(vo => vo.VendorTotal);
                    var disc = group.Where(vo => vo.Order!.CustomerId != null).Sum(vo => Math.Round(vo.VendorTotal * 0.10m, 2));
                    yearlyData.Add(new
                    {
                        Year = y.ToString(),
                        TotalOrders = group.Select(vo => vo.OrderId).Distinct().Count(),
                        Revenue = gross,
                        GrossEarnings = gross,
                        AbsorbedDiscount = disc,
                        CustomerPaid = gross - disc
                    });
                }
                else
                {
                    yearlyData.Add(new
                    {
                        Year = y.ToString(),
                        TotalOrders = 0,
                        Revenue = 0m,
                        GrossEarnings = 0m,
                        AbsorbedDiscount = 0m,
                        CustomerPaid = 0m
                    });
                }
            }

            return Ok(yearlyData);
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

            var (startUtc, endUtc, _, _) = ParseDateRange(startDate, endDate, 30);

            var topItems = await _context.OrderItems
                .Include(oi => oi.VendorOrder).ThenInclude(vo => vo!.Order)
                .Include(oi => oi.MenuItem)
                .Where(oi => oi.VendorOrder!.VendorId == vendorId && (oi.VendorOrder!.Order!.PaymentStatus == "Paid" || oi.VendorOrder.Order.PaymentMethod == "cash") && oi.VendorOrder.Order.CreatedAt >= startUtc && oi.VendorOrder.Order.CreatedAt < endUtc)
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
