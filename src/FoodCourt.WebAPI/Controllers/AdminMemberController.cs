using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using System.Linq;
using System.Threading.Tasks;

namespace FoodCourt.WebAPI.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/admin/members")]
    public class AdminMemberController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminMemberController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetMembers()
        {
            var members = await _context.SystemUsers
                .Where(u => u.Role == "Customer")
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new
                {
                    UserId = u.UserId,
                    Username = u.Username,
                    CreatedAt = u.CreatedAt,
                    TotalOrders = _context.Orders.Count(o => o.CustomerId == u.UserId),
                    TotalSpending = _context.Orders.Where(o => o.CustomerId == u.UserId).Sum(o => (decimal?)o.TotalAmount) ?? 0m
                })
                .ToListAsync();

            return Ok(members);
        }

        [HttpGet("{id}/orders")]
        public async Task<IActionResult> GetMemberOrders(int id)
        {
            var user = await _context.SystemUsers.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Customer");
            if (user == null) return NotFound("Member not found");

            var orders = await _context.Orders
                .Where(o => o.CustomerId == id)
                .OrderByDescending(o => o.CreatedAt)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.Vendor)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.OrderItems)
                        .ThenInclude(oi => oi.MenuItem)
                .ToListAsync();

            var result = orders.Select(o => new
            {
                id = o.OrderId,
                table = o.Table?.TableNumber,
                total = o.TotalAmount,
                createdAt = o.CreatedAt,
                paymentMethod = o.PaymentMethod,
                paymentStatus = o.PaymentStatus,
                items = o.VendorOrders.SelectMany(vo => vo.OrderItems.Select(oi => new {
                    vendorName = vo.Vendor?.VendorName,
                    name = oi.MenuItem?.Name,
                    qty = oi.Quantity,
                    price = oi.UnitPrice,
                    subtotal = oi.Subtotal
                }))
            });

            return Ok(result);
        }
    }
}
