using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TableController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;
        private readonly IConfiguration _configuration;

        public TableController(FoodCourtDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        private string GetBaseUrl()
        {
            var publicUrl = _configuration["PublicBaseUrl"];
            if (!string.IsNullOrWhiteSpace(publicUrl))
            {
                return publicUrl.Trim().TrimEnd('/');
            }

            if (Request.Headers.TryGetValue("X-Forwarded-Host", out var forwardedHost) && !string.IsNullOrWhiteSpace(forwardedHost))
            {
                var scheme = Request.Headers.TryGetValue("X-Forwarded-Proto", out var forwardedProto) && !string.IsNullOrWhiteSpace(forwardedProto)
                    ? forwardedProto.ToString()
                    : Request.Scheme;
                return $"{scheme}://{forwardedHost}".TrimEnd('/');
            }

            return $"{Request.Scheme}://{Request.Host}".TrimEnd('/');
        }

        private string GenerateQrCodeDataUri(string tableNumber, out string qrUrl)
        {
            string baseUrl = GetBaseUrl();
            qrUrl = $"{baseUrl}/customer/home.html?table={Uri.EscapeDataString(tableNumber)}";

            using var qrGenerator = new QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(qrUrl, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeImageBytes = qrCode.GetGraphic(20);
            return $"data:image/png;base64,{Convert.ToBase64String(qrCodeImageBytes)}";
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("config")]
        public IActionResult GetConfig()
        {
            string baseUrl = GetBaseUrl();
            bool isCustom = !string.IsNullOrWhiteSpace(_configuration["PublicBaseUrl"]);
            return Ok(new
            {
                publicBaseUrl = baseUrl,
                isCustomPublicUrl = isCustom
            });
        }

        [HttpGet("validate/{tableNumber}")]
        public async Task<IActionResult> ValidateTable(string tableNumber)
        {
            if (string.IsNullOrWhiteSpace(tableNumber))
                return BadRequest(new { valid = false, message = "Table number is required." });

            var trimmed = tableNumber.Trim();
            var table = await _context.Tables.FirstOrDefaultAsync(t =>
                (t.TableNumber.ToLower() == trimmed.ToLower() ||
                 t.TableNumber.ToLower() == "table " + trimmed.ToLower()) &&
                 t.TableNumber != "Takeaway");

            if (table == null && int.TryParse(trimmed, out int num))
            {
                table = await _context.Tables.FirstOrDefaultAsync(t =>
                    (t.TableNumber == num.ToString() || t.TableNumber == $"Table {num}") &&
                    t.TableNumber != "Takeaway");
            }

            if (table == null)
            {
                return Ok(new { valid = false, exists = false, isActive = false, message = $"Table '{trimmed}' does not exist." });
            }

            if (!table.IsActive)
            {
                return Ok(new { valid = false, exists = true, isActive = false, message = $"Table '{table.TableNumber}' is currently inactive." });
            }

            return Ok(new { valid = true, exists = true, isActive = true, tableNumber = table.TableNumber, tableId = table.TableId });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetTables()
        {
            var tables = await _context.Tables
                .Where(t => t.TableNumber != "Takeaway")
                .Select(t => new {
                    id = t.TableId,
                    tableNumber = t.TableNumber,
                    qrCodeImage = t.QRCodeImage,
                    isActive = t.IsActive
                })
                .OrderBy(t => t.id)
                .ToListAsync();
            return Ok(tables);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{tableNumber}/generate-qr")]
        public async Task<IActionResult> GenerateQrCode(string tableNumber)
        {
            if (string.IsNullOrWhiteSpace(tableNumber))
                return BadRequest(new { message = "Table number is required." });

            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == tableNumber);
            if (table == null)
            {
                table = new Table { TableNumber = tableNumber };
                _context.Tables.Add(table);
            }

            string base64Image = GenerateQrCodeDataUri(tableNumber, out string qrUrl);
            table.QRCodeImage = base64Image;
            await _context.SaveChangesAsync();
            
            return Ok(new 
            { 
                tableNumber = table.TableNumber, 
                qrCodeImage = base64Image, 
                url = qrUrl 
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("regenerate-all-qr")]
        public async Task<IActionResult> RegenerateAllQrCodes()
        {
            var tables = await _context.Tables.ToListAsync();
            string baseUrl = GetBaseUrl();

            foreach (var table in tables)
            {
                table.QRCodeImage = GenerateQrCodeDataUri(table.TableNumber, out _);
            }

            await _context.SaveChangesAsync();

            return Ok(new 
            { 
                success = true, 
                count = tables.Count, 
                baseUrl = baseUrl,
                message = $"Successfully regenerated QR codes for {tables.Count} tables using base URL: {baseUrl}" 
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTable(int id, [FromBody] UpdateTableDto request)
        {
            if (string.IsNullOrWhiteSpace(request.TableNumber))
                return BadRequest(new { message = "Table number is required." });

            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableId == id);
            if (table == null) return NotFound();

            // If table number changed, need to regenerate QR
            bool numberChanged = table.TableNumber != request.TableNumber;
            table.TableNumber = request.TableNumber;
            table.IsActive = request.IsActive;

            if (numberChanged)
            {
                table.QRCodeImage = GenerateQrCodeDataUri(request.TableNumber, out _);
            }

            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTable(int id)
        {
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableId == id);
            if (table == null) return NotFound();

            var hasOrders = await _context.Orders.AnyAsync(o => o.TableId == id);
            if (hasOrders)
            {
                return BadRequest(new { message = "Cannot delete a table with existing orders. Disable the table instead." });
            }

            _context.Tables.Remove(table);
            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }

    public class UpdateTableDto
    {
        public string TableNumber { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
