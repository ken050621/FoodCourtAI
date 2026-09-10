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

            // Order Overview counts (based on VendorOrders since that's where states are tracked)
            var vendorOrders = await _context.VendorOrders.ToListAsync();
            var pendingOrders = vendorOrders.Count(vo => vo.Status == "Pending");
            var preparingOrders = vendorOrders.Count(vo => vo.Status == "Preparing");
            var readyOrders = vendorOrders.Count(vo => vo.Status == "Ready");
            var completedOrders = vendorOrders.Count(vo => vo.Status == "Completed");

            // Recent Orders (Top 5 actual Orders)
            var recentOrdersList = await _context.Orders
                .Include(o => o.VendorOrders)
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .ToListAsync();

            var recentOrders = recentOrdersList.Select(o => {
                var allStatuses = o.VendorOrders.Select(vo => vo.Status).ToList();
                var overallStatus = "Pending";
                if (allStatuses.Any() && allStatuses.All(s => s == "Ready" || s == "Completed")) overallStatus = "Ready";
                else if (allStatuses.Any(s => s == "Preparing" || s == "Ready")) overallStatus = "Preparing";

                return new {
                    id = o.OrderId,
                    status = overallStatus,
                    paymentStatus = o.PaymentStatus,
                    total = o.TotalAmount,
                    date = o.CreatedAt.ToLocalTime().ToString("MMM dd, yyyy HH:mm")
                };
            }).ToList();

            return Ok(new
            {
                totalVendors,
                totalTables,
                totalAiRules,
                totalRevenue,
                orderOverview = new {
                    pending = pendingOrders,
                    preparing = preparingOrders,
                    ready = readyOrders,
                    completed = completedOrders
                },
                recentOrders
            });
        }
    }
}
