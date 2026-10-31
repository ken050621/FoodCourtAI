using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;
using FoodCourt.WebAPI.Services;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;
        private readonly ToyyibPayService _toyyibPayService;

        public PaymentController(FoodCourtDbContext context, ToyyibPayService toyyibPayService)
        {
            _context = context;
            _toyyibPayService = toyyibPayService;
        }

        private async Task RestoreStockAsync(Order order)
        {
            var vendorOrders = await _context.VendorOrders
                .Include(vo => vo.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Where(vo => vo.OrderId == order.OrderId)
                .ToListAsync();

            foreach (var vo in vendorOrders)
            {
                vo.Status = "Cancelled";
                foreach (var oi in vo.OrderItems)
                {
                    if (oi.MenuItem != null)
                    {
                        oi.MenuItem.StockQuantity += oi.Quantity;
                        oi.MenuItem.IsAvailable = true;
                    }
                }
            }
        }

        // GET: api/payment/return
        // Customer browser is redirected here from ToyyibPay after payment/cancellation
        [HttpGet("return")]
        public async Task<IActionResult> PaymentReturn([FromQuery] string? order_id, [FromQuery] string? billcode, [FromQuery] string? status_id)
        {
            if (string.IsNullOrEmpty(order_id) || !int.TryParse(order_id, out int parsedOrderId))
            {
                return Redirect("/customer/confirmation.html?status=error");
            }

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == parsedOrderId);
            if (order == null)
            {
                return Redirect("/customer/confirmation.html?status=not_found");
            }

            // 1. Idempotency Check: Already marked as Paid?
            if (order.PaymentStatus == "Paid")
            {
                return Redirect($"/customer/confirmation.html?order_id={order.OrderId}&status=success");
            }

            // 2. Idempotency Check: Already marked as Cancelled?
            if (order.PaymentStatus == "Cancelled")
            {
                return Redirect($"/customer/confirmation.html?order_id={order.OrderId}&status=cancelled");
            }

            string activeBillCode = order.ToyyibPayBillCode ?? billcode ?? string.Empty;

            // 3. ZERO-TRUST: Never trust URL query parameters alone.
            // Actively verify payment status directly with ToyyibPay's server API.
            bool isActuallyPaid = false;
            if (!string.IsNullOrEmpty(activeBillCode))
            {
                isActuallyPaid = await _toyyibPayService.VerifyPaymentAsync(activeBillCode);
            }

            if (isActuallyPaid)
            {
                order.PaymentStatus = "Paid";
                await _context.SaveChangesAsync();
                return Redirect($"/customer/confirmation.html?order_id={order.OrderId}&status=success");
            }

            // 4. Handle Explicit Cancellation from Gateway (status_id == "3")
            // Customer clicked Cancel / Batal on ToyyibPay and direct API confirms unpaid:
            if (status_id == "3" && !isActuallyPaid)
            {
                order.PaymentStatus = "Cancelled";
                await RestoreStockAsync(order);
                await _context.SaveChangesAsync();
                return Redirect($"/customer/confirmation.html?order_id={order.OrderId}&status=cancelled");
            }

            // 5. Interrupted or Pending Bank Processing (status_id == "2" or unverified):
            // Keep order as "Pending" (Do NOT mark as Cancelled or Failed; allows webhook to confirm later).
            return Redirect($"/customer/confirmation.html?order_id={order.OrderId}&status=pending");
        }

        // POST: api/payment/callback
        // Server-to-server webhook from ToyyibPay
        [HttpPost("callback")]
        public async Task<IActionResult> PaymentCallback([FromForm] string? status_id, [FromForm] string? billcode, [FromForm] string? order_id, [FromForm] string? transaction_id)
        {
            if (string.IsNullOrEmpty(billcode) || string.IsNullOrEmpty(order_id) || !int.TryParse(order_id, out int parsedOrderId))
            {
                return BadRequest("Missing or invalid required fields");
            }

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == parsedOrderId && o.ToyyibPayBillCode == billcode);
            if (order == null)
            {
                return NotFound("Order not found or billcode mismatch");
            }

            // 1. Idempotency Check: Already processed?
            if (order.PaymentStatus == "Paid")
            {
                return Ok("Already processed (Paid).");
            }

            if (order.PaymentStatus == "Cancelled")
            {
                return Ok("Already processed (Cancelled).");
            }

            // 2. Direct server-to-server verification via ToyyibPay API
            bool isActuallyPaid = await _toyyibPayService.VerifyPaymentAsync(billcode);

            if (isActuallyPaid)
            {
                order.PaymentStatus = "Paid";
                await _context.SaveChangesAsync();
                return Ok("Payment verified and updated to Paid.");
            }

            if (status_id == "3" && !isActuallyPaid)
            {
                order.PaymentStatus = "Cancelled";
                await RestoreStockAsync(order);
                await _context.SaveChangesAsync();
                return Ok("Payment marked as cancelled and stock restored.");
            }

            return Ok("Payment status recorded as pending.");
        }
    }
}
