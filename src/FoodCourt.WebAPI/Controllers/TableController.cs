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
                    qrCodeImage = t.QRCodeImage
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
                return BadRequest("Table number is required.");

            // 1. Ensure Table exists in database
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == tableNumber);
            if (table == null)
            {
                table = new Table { TableNumber = tableNumber };
                _context.Tables.Add(table);
            }

            // 2. Generate dynamic URL based on current host
            string baseUrl = $"{Request.Scheme}://{Request.Host}";
            string qrUrl = $"{baseUrl}/customer/home.html?table={Uri.EscapeDataString(tableNumber)}";

            // 3. Generate QR Code using QRCoder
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
    }
}
