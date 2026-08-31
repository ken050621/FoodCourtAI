using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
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

        // GET: api/payment/return
        // Customer is redirected here after payment
        [HttpGet("return")]
        public IActionResult PaymentReturn([FromQuery] string order_id)
        {
            // Do NOT update payment status here! 
            // Just redirect customer back to the confirmation page.
            // The frontend tracker will poll the backend for the actual status.
            return Redirect($"/customer/confirmation.html");
        }

        // POST: api/payment/callback
        // Server-to-server webhook from ToyyibPay
        [HttpPost("callback")]
        public async Task<IActionResult> PaymentCallback([FromForm] string status_id, [FromForm] string billcode, [FromForm] string order_id, [FromForm] string transaction_id)
        {
            if (string.IsNullOrEmpty(billcode) || string.IsNullOrEmpty(order_id))
            {
                return BadRequest("Missing required fields");
            }

            // Find the order by both ID and BillCode to ensure it's a match
            if (!int.TryParse(order_id, out int parsedOrderId))
            {
                return BadRequest("Invalid order_id");
            }

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == parsedOrderId && o.ToyyibPayBillCode == billcode);
            if (order == null)
            {
                return NotFound("Order not found or billcode mismatch");
            }

            // If it's not marked as successful by the webhook payload, do nothing
            if (status_id != "1")
            {
                return Ok("Payment not successful, ignoring.");
            }

            // SECURE VERIFICATION:
            // Do NOT blindly trust status_id=1. Actively query ToyyibPay to verify.
            bool isActuallyPaid = await _toyyibPayService.VerifyPaymentAsync(billcode);
            
            if (isActuallyPaid)
            {
                order.PaymentStatus = "Paid";
                await _context.SaveChangesAsync();
                return Ok("Payment verified and updated.");
            }
            else
            {
                return BadRequest("Payment verification failed via ToyyibPay API.");
            }
        }
    }
}
