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

            // Order Overview counts (based on valid actionable Customer Orders)
            var validOrdersData = await _context.Orders
                .Where(o => o.PaymentStatus == "Paid" || o.PaymentMethod == "cash")
                .Select(o => new {
                    VendorStatuses = o.VendorOrders.Select(vo => vo.Status).ToList()
                })
                .ToListAsync();

            int pendingOrders = 0, preparingOrders = 0, readyOrders = 0, completedOrders = 0;
            foreach (var o in validOrdersData)
            {
                var overallStatus = "Pending";
                if (o.VendorStatuses.Any() && o.VendorStatuses.All(s => s == "Completed")) overallStatus = "Completed";
                else if (o.VendorStatuses.Any() && o.VendorStatuses.All(s => s == "Ready" || s == "Completed")) overallStatus = "Ready";
                else if (o.VendorStatuses.Any(s => s == "Preparing" || s == "Ready")) overallStatus = "Preparing";

                if (overallStatus == "Pending") pendingOrders++;
                else if (overallStatus == "Preparing") preparingOrders++;
                else if (overallStatus == "Ready") readyOrders++;
                else if (overallStatus == "Completed") completedOrders++;
            }

            // Recent Orders (Top 10 actual Orders, ordered by newest OrderId)
            var recentOrdersList = await _context.Orders
                .Include(o => o.VendorOrders)
                .Where(o => o.PaymentStatus == "Paid" || o.PaymentMethod == "cash")
                .OrderByDescending(o => o.OrderId)
                .Take(10)
                .ToListAsync();

            var recentOrders = recentOrdersList.Select(o => {
                var allStatuses = o.VendorOrders.Select(vo => vo.Status).ToList();
                var overallStatus = "Pending";
                if (allStatuses.Any() && allStatuses.All(s => s == "Completed")) overallStatus = "Completed";
                else if (allStatuses.Any() && allStatuses.All(s => s == "Ready" || s == "Completed")) overallStatus = "Ready";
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
