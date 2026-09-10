using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/reports")]
    [Authorize(Roles = "Admin")]
    public class AdminReportController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminReportController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;

            // Ensure end date includes the whole day
            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var rawData = await _context.Orders
                .Where(o => (o.PaymentStatus == "Paid" || o.PaymentMethod == "cash") && o.CreatedAt >= start && o.CreatedAt <= end)
                .GroupBy(o => o.CreatedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(o => o.TotalAmount)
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
            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-365);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;

            // Ensure end date includes the whole day
            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var rawData = await _context.Orders
                .Where(o => (o.PaymentStatus == "Paid" || o.PaymentMethod == "cash") && o.CreatedAt >= start && o.CreatedAt <= end)
                .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(o => o.TotalAmount)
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

        [HttpGet("vendor-performance")]
        public async Task<IActionResult> GetVendorPerformance([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;
            
            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var vendorData = await _context.VendorOrders
                .Include(vo => vo.Vendor)
                .Where(vo => (vo.Order!.PaymentStatus == "Paid" || vo.Order.PaymentMethod == "cash") && vo.Order.CreatedAt >= start && vo.Order.CreatedAt <= end)
                .GroupBy(vo => new { vo.VendorId, vo.Vendor!.VendorName })
                .Select(g => new
                {
                    VendorId = g.Key.VendorId,
                    VendorName = g.Key.VendorName,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(vo => vo.VendorTotal)
                })
                .OrderByDescending(v => v.Revenue)
                .ToListAsync();

            if (!vendorData.Any()) return BadRequest(new { message = "No data found for the selected dates." });

            return Ok(vendorData);
        }
    }
}
