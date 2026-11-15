using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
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
        private readonly Services.ToyyibPayService _toyyibPayService;
        private readonly ILogger<OrderController> _logger;
        private readonly IConfiguration _configuration;

        public OrderController(FoodCourtDbContext context, Services.ToyyibPayService toyyibPayService, ILogger<OrderController> logger, IConfiguration configuration)
        {
            _context = context;
            _toyyibPayService = toyyibPayService;
            _logger = logger;
            _configuration = configuration;
        }

        private byte[] GetTrackingKey()
        {
            var secretHex = _configuration["OrderSecurity:TrackingSecret"];
            if (string.IsNullOrWhiteSpace(secretHex))
            {
                throw new InvalidOperationException("OrderSecurity:TrackingSecret is not configured. A 64-hex-character secret key is required.");
            }

            var trimmed = secretHex.Trim();
            if (trimmed.Length != 64)
            {
                throw new InvalidOperationException("OrderSecurity:TrackingSecret must be exactly 64 hexadecimal characters (32 bytes).");
            }

            try
            {
                return Convert.FromHexString(trimmed);
            }
            catch (FormatException)
            {
                throw new InvalidOperationException("OrderSecurity:TrackingSecret is not a valid hexadecimal string.");
            }
        }

        private string ComputeOrderTrackingToken(int orderId)
        {
            var keyBytes = GetTrackingKey();
            var message = $"FoodCourtAI:OrderTracking:v1:{orderId}";
            var messageBytes = Encoding.UTF8.GetBytes(message);

            var hash = HMACSHA256.HashData(keyBytes, messageBytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private bool VerifyTrackingToken(string? providedToken, string expectedToken)
        {
            if (string.IsNullOrWhiteSpace(providedToken) || string.IsNullOrWhiteSpace(expectedToken))
                return false;

            var trimmedProvided = providedToken.Trim().ToLowerInvariant();
            var trimmedExpected = expectedToken.Trim().ToLowerInvariant();

            if (trimmedProvided.Length != 64 || trimmedExpected.Length != 64)
                return false;

            for (int i = 0; i < 64; i++)
            {
                char c = trimmedProvided[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')))
                    return false;
            }

            var providedBytes = Encoding.UTF8.GetBytes(trimmedProvided);
            var expectedBytes = Encoding.UTF8.GetBytes(trimmedExpected);

            return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
        }

        // POST: api/order
        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
        {
            // Validate tracking security secret configuration before processing order
            GetTrackingKey();
            if (request.Items == null || !request.Items.Any())
                return BadRequest("Order must contain items");

            // 1. Validate Table against existing tables / OrderType
            bool isTakeaway = string.Equals(request.OrderType, "takeaway", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(request.TableNo?.Trim(), "takeaway", StringComparison.OrdinalIgnoreCase);

            Table? table = null;
            if (isTakeaway)
            {
                table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == "Takeaway");
                if (table == null)
                {
                    table = new Table { TableNumber = "Takeaway", IsActive = true };
                    _context.Tables.Add(table);
                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                var trimmedTableNo = request.TableNo?.Trim();
                if (string.IsNullOrWhiteSpace(trimmedTableNo) || trimmedTableNo.Length > 20)
                    return BadRequest(new { message = "Valid table number is required for Dine-in (maximum 20 characters)." });

                table = await _context.Tables.FirstOrDefaultAsync(t =>
                    (t.TableNumber.ToLower() == trimmedTableNo.ToLower() ||
                     t.TableNumber.ToLower() == "table " + trimmedTableNo.ToLower()) &&
                     t.TableNumber != "Takeaway");

                if (table == null && int.TryParse(trimmedTableNo, out int num))
                {
                    table = await _context.Tables.FirstOrDefaultAsync(t =>
                        (t.TableNumber == num.ToString() || t.TableNumber == $"Table {num}") &&
                        t.TableNumber != "Takeaway");
                }

                if (table == null)
                {
                    return BadRequest(new { message = $"Table '{trimmedTableNo}' is not a recognized table. Please check your table number, scan a table QR code, or select Takeaway." });
                }

                if (!table.IsActive)
                {
                    return BadRequest(new { message = $"Table '{table.TableNumber}' is currently inactive. Please choose Takeaway or ask staff for assistance." });
                }
            }

            // Validate item request constraints
            foreach (var item in request.Items)
            {
                if (item.Qty <= 0 || item.Qty > 100)
                    return BadRequest(new { message = "Item quantity must be between 1 and 100." });
                if (!string.IsNullOrEmpty(item.Notes) && item.Notes.Length > 200)
                    return BadRequest(new { message = "Item notes cannot exceed 200 characters." });
                if (!string.IsNullOrEmpty(item.Customizations) && item.Customizations.Length > 500)
                    return BadRequest(new { message = "Item customizations cannot exceed 500 characters." });
            }

            // 2. Fetch all requested MenuItems to calculate secure prices
            var distinctItemIds = request.Items.Select(i => i.Id).Distinct().ToList();
            var menuItems = await _context.MenuItems.Where(m => distinctItemIds.Contains(m.MenuItemId)).ToListAsync();

            if (menuItems.Count != distinctItemIds.Count)
                return BadRequest(new { message = "One or more invalid menu items." });

            if (menuItems.Any(m => !m.IsAvailable))
                return BadRequest(new { message = "One or more menu items are currently unavailable." });

            // 2.1 Calculate totals per menu item to check stock
            var itemQuantities = request.Items.GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.Sum(i => i.Qty));

            foreach(var mi in menuItems)
            {
                if (itemQuantities.ContainsKey(mi.MenuItemId))
                {
                    if (itemQuantities[mi.MenuItemId] > mi.StockQuantity)
                    {
                        return BadRequest(new { message = $"Not enough stock for {mi.Name}. Only {mi.StockQuantity} remaining." });
                    }
                }
            }

            // 3. Determine initial payment status based on method
            string paymentMethod = string.IsNullOrEmpty(request.PaymentMethod) ? "cash" : request.PaymentMethod.ToLower();
            string initialPaymentStatus = paymentMethod == "cash" ? "Pending" : "Pending"; // FPX starts as Pending. User requested Cash to become appropriate cash state (we'll keep it Pending for vendor to collect). Actually, let's keep it "Pending" for both to start, but for cash we won't call ToyyibPay. Wait, let's use "Paid" for cash if requested, but "Pending" is safer. The user said: "PaymentStatus can become Paid/appropriate cash state". I'll use "Pending".

            int? customerId = null;
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Customer"))
            {
                var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(idClaim, out int cid)) customerId = cid;
            }

            // 4. Create Main Order inside transactional scope
            using var dbTransaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = new Order
                {
                    TableId = table.TableId,
                    Table = table,
                    CustomerId = customerId,
                    CreatedAt = DateTime.UtcNow,
                    PaymentMethod = paymentMethod,
                    PaymentStatus = initialPaymentStatus
                };
                if (customerId.HasValue)
                {
                    order.Customer = await _context.SystemUsers.FindAsync(customerId.Value);
                }
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

            // 5. Group items by Vendor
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
                        Subtotal = item.MenuItem.Price * item.RequestItem.Qty,
                        Notes = item.RequestItem.Notes,
                        Customizations = item.RequestItem.Customizations
                    };
                    _context.OrderItems.Add(orderItem);
                }
            }

            if (customerId.HasValue)
            {
                // Member Offer: 10% discount
                grandTotal = grandTotal * 0.90m;
            }
            order.TotalAmount = grandTotal;

            // Deduct stock and update availability
            foreach(var mi in menuItems)
            {
                if (itemQuantities.ContainsKey(mi.MenuItemId))
                {
                    mi.StockQuantity -= itemQuantities[mi.MenuItemId];
                    if (mi.StockQuantity <= 0)
                    {
                        mi.StockQuantity = 0;
                        mi.IsAvailable = false;
                    }
                }
            }

            await _context.SaveChangesAsync();

            // 6. Handle ToyyibPay if FPX
                string? paymentUrl = null;
                if (paymentMethod == "fpx")
                {
                    string baseUrl = !string.IsNullOrWhiteSpace(_configuration["PublicBaseUrl"])
                        ? _configuration["PublicBaseUrl"]!.TrimEnd('/')
                        : (Request.Headers.TryGetValue("X-Forwarded-Host", out var fHost) && !string.IsNullOrWhiteSpace(fHost)
                            ? $"{(Request.Headers.TryGetValue("X-Forwarded-Proto", out var fProto) && !string.IsNullOrWhiteSpace(fProto) ? fProto.ToString() : Request.Scheme)}://{fHost}".TrimEnd('/')
                            : $"{Request.Scheme}://{Request.Host}".TrimEnd('/'));
                    string returnUrl = $"{baseUrl}/api/payment/return?order_id={order.OrderId}";
                    string callbackUrl = $"{baseUrl}/api/payment/callback";

                    var (success, billCode, url, errorMessage) = await _toyyibPayService.CreateBillAsync(order, returnUrl, callbackUrl);

                    if (success)
                    {
                        order.ToyyibPayBillCode = billCode;
                        paymentUrl = url;
                        await _context.SaveChangesAsync();
                    }
                    else
                    {
                        // Gateway rejected bill creation or keys unconfigured:
                        // Rollback entire transaction so no order is saved and stock is restored.
                        await dbTransaction.RollbackAsync();
                        _logger.LogWarning("ToyyibPay bill creation failed for Order #{OrderId}: {Error}", order.OrderId, errorMessage);
                        return StatusCode(500, new { message = $"Failed to initialize payment with ToyyibPay: {errorMessage}" });
                    }
                }

                // Commit transaction for cash or successful FPX
                await dbTransaction.CommitAsync();

                var trackingToken = ComputeOrderTrackingToken(order.OrderId);

                return Ok(new
                {
                    orderId = order.OrderId,
                    total = grandTotal,
                    status = order.PaymentStatus,
                    paymentUrl = paymentUrl,
                    trackingToken = trackingToken
                });
            }
            catch (Exception ex)
            {
                await dbTransaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred while placing the order.", error = ex.Message });
            }
        }

        // GET: api/order/{orderId}
        // Public endpoint for Customer tracking
        [Authorize(Roles = "Customer")]
        [HttpGet("history")]
        public async Task<IActionResult> GetOrderHistory()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var orders = await _context.Orders
                .Where(o => o.CustomerId == userId)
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

        [HttpGet("{orderId}")]
        public async Task<IActionResult> GetOrder(int orderId, [FromQuery] string? token)
        {
            if (orderId <= 0) return NotFound();

            var order = await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.Vendor)
                .Include(o => o.VendorOrders)
                    .ThenInclude(vo => vo.OrderItems)
                        .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return NotFound();

            // Authorization & IDOR Protection:
            // 1. Admin Override (Admins can inspect any order)
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Admin"))
            {
                // Authorized
            }
            // 2. Authenticated Customer Ownership Check
            else if (User.Identity?.IsAuthenticated == true && User.IsInRole("Customer"))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                bool isOwner = int.TryParse(userIdClaim, out int currentUserId) &&
                               order.CustomerId.HasValue &&
                               order.CustomerId.Value == currentUserId;

                if (!isOwner)
                {
                    var expectedToken = ComputeOrderTrackingToken(order.OrderId);
                    if (!VerifyTrackingToken(token, expectedToken))
                    {
                        return NotFound();
                    }
                }
            }
            // 3. Anonymous Guest / Unauthenticated
            else
            {
                var expectedToken = ComputeOrderTrackingToken(order.OrderId);
                if (!VerifyTrackingToken(token, expectedToken))
                {
                    return NotFound();
                }
            }

            // Determine overall status for UI (worst case logic)
            var allStatuses = order.VendorOrders.Select(vo => vo.Status).ToList();
            var overallStatus = "Pending";
            if (allStatuses.Any() && allStatuses.All(s => s == "Completed")) overallStatus = "Completed";
            else if (allStatuses.Any() && allStatuses.All(s => s == "Ready" || s == "Completed")) overallStatus = "Ready";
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
                    items = vo.OrderItems.Select(oi => new {
                        name = oi.MenuItem?.Name,
                        qty = oi.Quantity,
                        price = oi.UnitPrice,
                        notes = oi.Notes,
                        customizations = oi.Customizations,
                        subtotal = oi.Subtotal
                    })
                })
            };

            return Ok(result);
        }

        // GET: api/order/vendor
        // Protected endpoint for Vendor to fetch active orders
        [Authorize(Roles = "Vendor")]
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
                .Where(vo => vo.VendorId == vendorId &&
                            (vo.Order!.PaymentMethod == "cash" || vo.Order!.PaymentStatus == "Paid"))
                .OrderByDescending(vo => vo.Order!.CreatedAt)
                .ToListAsync();

            var result = orders.Select(vo => new
            {
                id = vo.VendorOrderId,
                orderId = vo.OrderId,
                time = vo.Order?.CreatedAt.ToLocalTime().ToString("hh:mm tt"),
                @ref = vo.Order?.Table?.TableNumber ?? "?",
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
        [Authorize(Roles = "Vendor")]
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
        public string? OrderType { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public List<CartItemRequest> Items { get; set; } = new List<CartItemRequest>();
    }

    public class CartItemRequest
    {
        public int Id { get; set; }
        public int Qty { get; set; }
        public string? Notes { get; set; }
        public string? Customizations { get; set; }
    }

    public class UpdateStatusRequest
    {
        public string Status { get; set; } = string.Empty;
    }
}
