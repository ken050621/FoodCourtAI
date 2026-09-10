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

        public TableController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetTables()
        {
            var tables = await _context.Tables
                .Select(t => new {
                    id = t.TableId,
                    tableNumber = t.TableNumber,
                    qrCodeImage = t.QRCodeImage,
                    isActive = t.IsActive
                })
                .OrderBy(t => t.tableNumber)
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

            string baseUrl = $"{Request.Scheme}://{Request.Host}";
            string qrUrl = $"{baseUrl}/customer/home.html?table={Uri.EscapeDataString(tableNumber)}";

            using (var qrGenerator = new QRCodeGenerator())
            {
                var qrCodeData = qrGenerator.CreateQrCode(qrUrl, QRCodeGenerator.ECCLevel.Q);
                using (var qrCode = new PngByteQRCode(qrCodeData))
                {
                    byte[] qrCodeImageBytes = qrCode.GetGraphic(20);
                    string base64Image = $"data:image/png;base64,{Convert.ToBase64String(qrCodeImageBytes)}";
                    
                    table.QRCodeImage = base64Image;
                    await _context.SaveChangesAsync();
                    
                    return Ok(new 
                    { 
                        tableNumber = table.TableNumber, 
                        qrCodeImage = base64Image, 
                        url = qrUrl 
                    });
                }
            }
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
                string baseUrl = $"{Request.Scheme}://{Request.Host}";
                string qrUrl = $"{baseUrl}/customer/home.html?table={Uri.EscapeDataString(request.TableNumber)}";
                using (var qrGenerator = new QRCodeGenerator())
                {
                    var qrCodeData = qrGenerator.CreateQrCode(qrUrl, QRCodeGenerator.ECCLevel.Q);
                    using (var qrCode = new PngByteQRCode(qrCodeData))
                    {
                        byte[] qrCodeImageBytes = qrCode.GetGraphic(20);
                        table.QRCodeImage = $"data:image/png;base64,{Convert.ToBase64String(qrCodeImageBytes)}";
                    }
                }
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
