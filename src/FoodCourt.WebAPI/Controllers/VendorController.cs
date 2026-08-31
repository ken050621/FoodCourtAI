using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VendorController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public VendorController(FoodCourtDbContext context)
        {
            _context = context;
        }

        // GET: api/vendor
        // Public endpoint to list active vendors for the customer UI
        [HttpGet]
        public async Task<IActionResult> GetVendors()
        {
            var vendors = await _context.Vendors
                .Where(v => v.IsActive)
                .Select(v => new {
                    id = v.VendorId,
                    name = v.VendorName,
                    rating = "4.5", // Hardcoded to match UI without DB schema changes
                    category = "Local" // Hardcoded to match UI without DB schema changes
                })
                .ToListAsync();

            return Ok(vendors);
        }
    }
}
