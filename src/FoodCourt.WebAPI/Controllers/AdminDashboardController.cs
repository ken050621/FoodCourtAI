using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/dashboard")]
    [Authorize(Roles = "Admin")]
    public class AdminDashboardController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminDashboardController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet("metrics")]
        public async Task<IActionResult> GetMetrics()
        {
            var totalVendors = await _context.Vendors.CountAsync(v => v.IsActive);
            var totalTables = await _context.Tables.CountAsync();
            var totalAiRules = await _context.AssociationRules.CountAsync();
            
            var totalRevenue = await _context.Orders
                .Where(o => o.PaymentStatus == "Paid" || o.PaymentMethod == "cash")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

            return Ok(new
            {
                totalVendors,
                totalTables,
                totalAiRules,
                totalRevenue
            });
        }
    }
}
