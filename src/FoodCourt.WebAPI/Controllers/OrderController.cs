using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrderController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public OrderController(FoodCourtDbContext context)
        {
            _context = context;
        }

        // POST: api/order
        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
        {
            if (request.Items == null || !request.Items.Any())
                return BadRequest("Order must contain items");

            // 1. Get or Create Table
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == request.TableNo);
            if (table == null)
            {
                table = new Table { TableNumber = request.TableNo };
                _context.Tables.Add(table);
                await _context.SaveChangesAsync();
            }

            // 2. Fetch all requested MenuItems to calculate secure prices
            var distinctItemIds = request.Items.Select(i => i.Id).Distinct().ToList();
            var menuItems = await _context.MenuItems.Where(m => distinctItemIds.Contains(m.MenuItemId)).ToListAsync();

            if (menuItems.Count != distinctItemIds.Count)
                return BadRequest(new { message = "One or more invalid menu items." });

            if (menuItems.Any(m => !m.IsAvailable))
                return BadRequest(new { message = "One or more menu items are currently unavailable." });

            // 3. Create Main Order
            var order = new Order
            {
                TableId = table.TableId,
                CreatedAt = DateTime.UtcNow,
                PaymentStatus = "Pending" // Will be updated by ToyyibPay later
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // 4. Group items by Vendor
            var itemsWithVendor = request.Items.Select(reqItem => new
            {
                RequestItem = reqItem,
                MenuItem = menuItems.First(m => m.MenuItemId == reqItem.Id)
            });

            var vendorGroups = itemsWithVendor.GroupBy(x => x.MenuItem.VendorId);
            decimal grandTotal = 0;

            foreach (var group in vendorGroups)
            {
                var vendorTotal = group.Sum(x => x.MenuItem.Price * x.RequestItem.Qty);
                grandTotal += vendorTotal;

                var vendorOrder = new VendorOrder
                {
                    OrderId = order.OrderId,
                    VendorId = group.Key,
                    VendorTotal = vendorTotal,
                    Status = "Pending"
                };
                _context.VendorOrders.Add(vendorOrder);
                await _context.SaveChangesAsync();

                foreach (var item in group)
                {
                    var orderItem = new OrderItem
                    {
                        VendorOrderId = vendorOrder.VendorOrderId,
                        MenuItemId = item.MenuItem.MenuItemId,
                        Quantity = item.RequestItem.Qty,
                        UnitPrice = item.MenuItem.Price,
                        Subtotal = item.MenuItem.Price * item.RequestItem.Qty
                    };
                    _context.OrderItems.Add(orderItem);
                }
            }

            order.TotalAmount = grandTotal;
            await _context.SaveChangesAsync();

            return Ok(new { orderId = order.OrderId, total = grandTotal, status = "Pending" });
        }

        // GET: api/order/{orderId}
        // Public endpoint for Customer tracking
        [HttpGet("{orderId}")]
        public async Task<IActionResult> GetOrder(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.Vendor)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.OrderItems)
                        .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return NotFound();

            // Determine overall status for UI (worst case logic)
            var allStatuses = order.VendorOrders.Select(vo => vo.Status).ToList();
            var overallStatus = "Pending";
            if (allStatuses.All(s => s == "Ready")) overallStatus = "Ready";
            else if (allStatuses.Any(s => s == "Preparing" || s == "Ready")) overallStatus = "Preparing";

            var result = new
            {
                id = order.OrderId,
                table = order.Table?.TableNumber,
                status = overallStatus,
                total = order.TotalAmount,
                createdAt = order.CreatedAt,
                vendorOrders = order.VendorOrders.Select(vo => new
                {
                    vendorOrderId = vo.VendorOrderId,
                    vendorName = vo.Vendor?.VendorName,
                    status = vo.Status,
                    items = vo.OrderItems.Select(oi => new { name = oi.MenuItem?.Name, qty = oi.Quantity })
                })
            };

            return Ok(result);
        }

        // GET: api/order/vendor
        // Protected endpoint for Vendor to fetch active orders
        [Authorize]
        [HttpGet("vendor")]
        public async Task<IActionResult> GetVendorOrders()
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

            var orders = await _context.VendorOrders
                .Include(vo => vo.Order)
                    .ThenInclude(o => o!.Table)
                .Include(vo => vo.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Where(vo => vo.VendorId == vendorId)
                .OrderByDescending(vo => vo.Order!.CreatedAt)
                .ToListAsync();

            var result = orders.Select(vo => new
            {
                id = vo.VendorOrderId,
                orderId = vo.OrderId,
                time = vo.Order?.CreatedAt.ToLocalTime().ToString("hh:mm tt"),
                @ref = "Table " + vo.Order?.Table?.TableNumber,
                total = vo.VendorTotal,
                status = vo.Status,
                items = vo.OrderItems.Select(oi => new
                {
                    name = oi.MenuItem?.Name,
                    qty = oi.Quantity,
                    price = oi.UnitPrice
                })
            });

            return Ok(result);
        }

        // PUT: api/order/vendor/{vendorOrderId}/status
        [Authorize]
        [HttpPut("vendor/{vendorOrderId}/status")]
        public async Task<IActionResult> UpdateVendorOrderStatus(int vendorOrderId, [FromBody] UpdateStatusRequest request)
        {
            var validStatuses = new[] { "Pending", "Preparing", "Ready" };
            if (!validStatuses.Contains(request.Status))
                return BadRequest(new { message = "Invalid status. Allowed values: Pending, Preparing, Ready." });

            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

            var vendorOrder = await _context.VendorOrders.FirstOrDefaultAsync(vo => vo.VendorOrderId == vendorOrderId && vo.VendorId == vendorId);
            if (vendorOrder == null) return NotFound();

            vendorOrder.Status = request.Status;
            await _context.SaveChangesAsync();

            return Ok(new { success = true, status = vendorOrder.Status });
        }

        private async Task<int?> GetCurrentVendorId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId)) return null;

            var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserId == userId);
            return vendor?.VendorId;
        }
    }

    public class CreateOrderRequest
    {
        public string TableNo { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public List<CartItemRequest> Items { get; set; } = new List<CartItemRequest>();
    }

    public class CartItemRequest
    {
        public int Id { get; set; }
        public int Qty { get; set; }
    }

    public class UpdateStatusRequest
    {
        public string Status { get; set; } = string.Empty;
    }
}
