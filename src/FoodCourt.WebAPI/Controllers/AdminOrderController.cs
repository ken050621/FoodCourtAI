using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/orders")]
    [Authorize(Roles = "Admin")]
    public class AdminOrderController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminOrderController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? paymentStatus = null, [FromQuery] string? orderStatus = null, [FromQuery] string sortBy = "date", [FromQuery] bool sortDesc = true)
        {
            var query = _context.Orders
                .Include(o => o.VendorOrders)
                .Include(o => o.Table)
                .Where(o => o.PaymentStatus == "Paid" || o.PaymentMethod == "cash")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchLower = search.ToLower();
                bool isNumeric = int.TryParse(search, out int orderId);

                query = query.Where(o => 
                    (isNumeric && o.OrderId == orderId) ||
                    (o.Table != null && o.Table.TableNumber.ToLower().Contains(searchLower)) ||
                    (o.PaymentMethod != null && o.PaymentMethod.ToLower().Contains(searchLower)) ||
                    (o.PaymentStatus != null && o.PaymentStatus.ToLower().Contains(searchLower)) ||
                    o.VendorOrders.Any(vo => vo.Vendor != null && vo.Vendor.VendorName.ToLower().Contains(searchLower)) ||
                    o.VendorOrders.Any(vo => vo.OrderItems.Any(oi => oi.MenuItem != null && oi.MenuItem.Name.ToLower().Contains(searchLower)))
                );
            }

            if (!string.IsNullOrWhiteSpace(paymentStatus))
            {
                query = query.Where(o => o.PaymentStatus == paymentStatus);
            }

            if (!string.IsNullOrWhiteSpace(orderStatus))
            {
                if (orderStatus == "Completed")
                    query = query.Where(o => o.VendorOrders.Any() && o.VendorOrders.All(vo => vo.Status == "Completed"));
                else if (orderStatus == "Ready")
                    query = query.Where(o => o.VendorOrders.Any() && o.VendorOrders.All(vo => vo.Status == "Ready" || vo.Status == "Completed") && o.VendorOrders.Any(vo => vo.Status == "Ready"));
                else if (orderStatus == "Preparing")
                    query = query.Where(o => o.VendorOrders.Any(vo => vo.Status == "Preparing" || vo.Status == "Ready") && !o.VendorOrders.All(vo => vo.Status == "Ready" || vo.Status == "Completed"));
                else if (orderStatus == "Pending")
                    query = query.Where(o => !o.VendorOrders.Any(vo => vo.Status == "Preparing" || vo.Status == "Ready" || vo.Status == "Completed"));
            }

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            if (sortBy == "id")
            {
                query = sortDesc ? query.OrderByDescending(o => o.OrderId) : query.OrderBy(o => o.OrderId);
            }
            else
            {
                query = sortDesc ? query.OrderByDescending(o => o.CreatedAt) : query.OrderBy(o => o.CreatedAt);
            }

            var orders = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new {
                    id = o.OrderId,
                    table = o.Table != null ? o.Table.TableNumber : "?",
                    total = o.TotalAmount,
                    customerPaid = o.TotalAmount,
                    isMember = o.CustomerId != null,
                    grossTotal = o.VendorOrders.Sum(vo => vo.VendorTotal),
                    discountAmount = o.CustomerId != null ? Math.Round(o.VendorOrders.Sum(vo => vo.VendorTotal) * 0.10m, 2) : 0m,
                    absorbedDiscount = o.CustomerId != null ? Math.Round(o.VendorOrders.Sum(vo => vo.VendorTotal) * 0.10m, 2) : 0m,
                    vendorEarnings = o.VendorOrders.Sum(vo => vo.VendorTotal),
                    paymentStatus = o.PaymentStatus,
                    paymentMethod = o.PaymentMethod,
                    createdAt = o.CreatedAt,
                    vendorStatuses = o.VendorOrders.Select(vo => vo.Status).ToList(),
                    vendors = o.VendorOrders.Select(vo => vo.Vendor!.VendorName).ToList()
                })
                .ToListAsync();

            var result = orders.Select(o => {
                var overallStatus = "Pending";
                if (o.vendorStatuses.Any() && o.vendorStatuses.All(s => s == "Completed")) overallStatus = "Completed";
                else if (o.vendorStatuses.Any() && o.vendorStatuses.All(s => s == "Ready" || s == "Completed")) overallStatus = "Ready";
                else if (o.vendorStatuses.Any(s => s == "Preparing" || s == "Ready")) overallStatus = "Preparing";

                return new {
                    id = o.id,
                    table = o.table,
                    total = o.total,
                    customerPaid = o.customerPaid,
                    isMember = o.isMember,
                    grossTotal = o.grossTotal,
                    discountAmount = o.discountAmount,
                    absorbedDiscount = o.absorbedDiscount,
                    vendorEarnings = o.vendorEarnings,
                    paymentStatus = o.paymentStatus,
                    paymentMethod = o.paymentMethod,
                    date = o.createdAt.ToLocalTime().ToString("MMM dd, yyyy HH:mm"),
                    status = overallStatus,
                    vendors = string.Join(", ", o.vendors.Distinct())
                };
            }).ToList();

            return Ok(new {
                data = result,
                pagination = new {
                    page,
                    pageSize,
                    totalItems,
                    totalPages
                }
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.Vendor)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.OrderItems)
                        .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return NotFound(new { message = "Order not found" });

            var allStatuses = order.VendorOrders.Select(vo => vo.Status).ToList();
            var overallStatus = "Pending";
            if (allStatuses.Any() && allStatuses.All(s => s == "Completed")) overallStatus = "Completed";
            else if (allStatuses.Any() && allStatuses.All(s => s == "Ready" || s == "Completed")) overallStatus = "Ready";
            else if (allStatuses.Any(s => s == "Preparing" || s == "Ready")) overallStatus = "Preparing";

            var isMember = order.CustomerId != null;
            var grossTotal = order.VendorOrders.Sum(vo => vo.VendorTotal);
            var discountAmount = isMember ? Math.Round(grossTotal * 0.10m, 2) : 0m;
            var customerPaid = order.TotalAmount;
            var absorbedDiscount = discountAmount;
            var vendorEarningsTotal = grossTotal;

            var result = new {
                id = order.OrderId,
                table = order.Table?.TableNumber ?? "?",
                total = order.TotalAmount,
                customerPaid,
                isMember,
                grossTotal,
                discountAmount,
                absorbedDiscount,
                vendorEarningsTotal,
                paymentStatus = order.PaymentStatus,
                paymentMethod = order.PaymentMethod,
                billCode = order.ToyyibPayBillCode,
                date = order.CreatedAt.ToLocalTime().ToString("MMM dd, yyyy HH:mm:ss"),
                status = overallStatus,
                vendorOrders = order.VendorOrders.Select(vo => new {
                    id = vo.VendorOrderId,
                    vendorName = vo.Vendor?.VendorName ?? "Unknown",
                    status = vo.Status,
                    total = vo.VendorTotal,
                    grossTotal = vo.VendorTotal,
                    vendorEarnings = vo.VendorTotal,
                    discountAmount = isMember ? Math.Round(vo.VendorTotal * 0.10m, 2) : 0m,
                    customerPays = isMember ? (vo.VendorTotal - Math.Round(vo.VendorTotal * 0.10m, 2)) : vo.VendorTotal,
                    items = vo.OrderItems.Select(oi => new {
                        name = oi.MenuItem?.Name ?? "Unknown",
                        qty = oi.Quantity,
                        price = oi.UnitPrice,
                        subtotal = oi.Subtotal
                    }).ToList()
                }).ToList()
            };

            return Ok(result);
        }
    }
}
