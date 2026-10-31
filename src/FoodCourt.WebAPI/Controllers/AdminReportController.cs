using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/reports")]
    [Authorize(Roles = "Admin")]
    public class AdminReportController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminReportController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;

            // Ensure end date includes the whole day
            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var rawData = await _context.Orders
                .Where(o => (o.PaymentStatus == "Paid" || o.PaymentMethod == "cash") && o.CreatedAt >= start && o.CreatedAt <= end)
                .GroupBy(o => o.CreatedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(o => o.TotalAmount)
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            var dailyData = rawData.Select(d => new
            {
                Date = d.Date.ToString("yyyy-MM-dd"),
                d.TotalOrders,
                d.Revenue
            }).ToList();

            if (!dailyData.Any()) return BadRequest(new { message = "No data found for the selected dates." });

            return Ok(dailyData);
        }

        [HttpGet("monthly")]
        public async Task<IActionResult> GetMonthlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-365);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;

            // Ensure end date includes the whole day
            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var rawData = await _context.Orders
                .Where(o => (o.PaymentStatus == "Paid" || o.PaymentMethod == "cash") && o.CreatedAt >= start && o.CreatedAt <= end)
                .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(o => o.TotalAmount)
                })
                .OrderBy(m => m.Year).ThenBy(m => m.Month)
                .ToListAsync();

            var monthlyData = rawData.Select(d => new
            {
                Month = new DateTime(d.Year, d.Month, 1).ToString("yyyy-MMM"),
                d.TotalOrders,
                d.Revenue
            }).ToList();

            if (!monthlyData.Any()) return BadRequest(new { message = "No data found for the selected dates." });

            return Ok(monthlyData);
        }

        [HttpGet("vendor-performance")]
        public async Task<IActionResult> GetVendorPerformance([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var start = startDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);
            var end = endDate?.ToUniversalTime() ?? DateTime.UtcNow;
            
            end = end.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            start = start.Date.ToUniversalTime();

            var vendorData = await _context.VendorOrders
                .Include(vo => vo.Vendor)
                .Where(vo => (vo.Order!.PaymentStatus == "Paid" || vo.Order.PaymentMethod == "cash") && vo.Order.CreatedAt >= start && vo.Order.CreatedAt <= end)
                .GroupBy(vo => new { vo.VendorId, vo.Vendor!.VendorName })
                .Select(g => new
                {
                    VendorId = g.Key.VendorId,
                    VendorName = g.Key.VendorName,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(vo => vo.VendorTotal)
                })
                .OrderByDescending(v => v.Revenue)
                .ToListAsync();

            if (!vendorData.Any()) return BadRequest(new { message = "No data found for the selected dates." });

            return Ok(vendorData);
        }

        [HttpGet("association-analytics")]
        public async Task<IActionResult> GetAssociationAnalytics()
        {
            var rawRules = await _context.AssociationRules
                .Include(r => r.AntecedentItem)
                    .ThenInclude(a => a!.Vendor)
                .Include(r => r.ConsequentItem)
                    .ThenInclude(c => c!.Vendor)
                .OrderByDescending(r => r.Lift)
                .ThenByDescending(r => r.Confidence)
                .ToListAsync();

            if (!rawRules.Any())
            {
                return Ok(new
                {
                    totalRules = 0,
                    summary = new
                    {
                        totalRules = 0,
                        strongestRule = (object?)null,
                        averageLift = 0.0,
                        averageConfidence = 0.0,
                        modelLastTrained = (DateTime?)null
                    },
                    rules = Array.Empty<object>()
                });
            }

            var rules = rawRules.Select(r =>
            {
                var antecedentName = r.AntecedentItem?.Name ?? "Unknown Item";
                var consequentName = r.ConsequentItem?.Name ?? "Unknown Item";
                var antecedentCat = r.AntecedentItem?.Category ?? "General";
                var consequentCat = r.ConsequentItem?.Category ?? "General";
                var antecedentPrice = r.AntecedentItem?.Price ?? 0m;
                var consequentPrice = r.ConsequentItem?.Price ?? 0m;
                var antecedentVendor = r.AntecedentItem?.Vendor?.VendorName ?? "Unknown Vendor";
                var consequentVendor = r.ConsequentItem?.Vendor?.VendorName ?? "Unknown Vendor";

                var supportPercent = Math.Round((double)r.Support * 100, 2);
                var confidencePercent = Math.Round((double)r.Confidence * 100, 2);
                var liftVal = Math.Round((double)r.Lift, 2);

                // Plain-English Interpretation
                string interpretation;
                if (liftVal > 1.0)
                {
                    interpretation = $"Customers who buy '{antecedentName}' are {liftVal:F2}x more likely to also purchase '{consequentName}' ({confidencePercent:F1}% confidence).";
                }
                else if (Math.Abs(liftVal - 1.0) < 0.05)
                {
                    interpretation = $"Purchasing '{antecedentName}' has an independent co-occurrence with '{consequentName}' (baseline purchase frequency).";
                }
                else
                {
                    interpretation = $"Customers who buy '{antecedentName}' are less likely to purchase '{consequentName}' ({liftVal:F2}x lift).";
                }

                // Suggested Combo Opportunity
                string comboSuggestion;
                var isAntecedentDrink = antecedentCat.Equals("Drink", StringComparison.OrdinalIgnoreCase) || antecedentCat.Equals("Beverage", StringComparison.OrdinalIgnoreCase);
                var isConsequentDrink = consequentCat.Equals("Drink", StringComparison.OrdinalIgnoreCase) || consequentCat.Equals("Beverage", StringComparison.OrdinalIgnoreCase);

                if (isAntecedentDrink || isConsequentDrink)
                {
                    comboSuggestion = $"Value Beverage Combo: Bundle '{antecedentName}' and '{consequentName}' with a meal discount to drive drink attachment.";
                }
                else
                {
                    comboSuggestion = $"Dish Pairing Combo: Package '{antecedentName}' + '{consequentName}' as a recommended set meal to increase basket size.";
                }

                var isCrossVendor = r.AntecedentItem != null && r.ConsequentItem != null && r.AntecedentItem.VendorId != r.ConsequentItem.VendorId;

                return new
                {
                    ruleId = r.RuleId,
                    antecedentItemId = r.AntecedentItemId,
                    antecedentName,
                    antecedentCategory = antecedentCat,
                    antecedentPrice,
                    antecedentVendor,
                    consequentItemId = r.ConsequentItemId,
                    consequentName,
                    consequentCategory = consequentCat,
                    consequentPrice,
                    consequentVendor,
                    support = r.Support,
                    supportPercent,
                    confidence = r.Confidence,
                    confidencePercent,
                    lift = r.Lift,
                    liftMultiplier = liftVal,
                    interpretation,
                    comboSuggestion,
                    isCrossVendor,
                    updatedAt = r.UpdatedAt
                };
            }).ToList();

            var summary = new
            {
                totalRules = rules.Count,
                strongestRule = rules.FirstOrDefault(),
                averageLift = Math.Round(rules.Average(r => r.liftMultiplier), 2),
                averageConfidence = Math.Round(rules.Average(r => r.confidencePercent), 2),
                modelLastTrained = rawRules.Max(r => (DateTime?)r.UpdatedAt)
            };

            return Ok(new
            {
                totalRules = rules.Count,
                summary,
                rules
            });
        }
    }
}
