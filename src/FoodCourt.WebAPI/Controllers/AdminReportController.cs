using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/reports")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminReportController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public AdminReportController(FoodCourtDbContext context)
        {
            _context = context;
        }

        private static (DateTime start, DateTime end) ParseDateRange(DateTime? startDate, DateTime? endDate, int defaultDays = 30)
        {
            // Malaysia timezone is UTC+8
            var nowMyt = DateTime.UtcNow.AddHours(8);
            var todayMyt = nowMyt.Date;

            DateTime start;
            DateTime end;

            if (startDate.HasValue)
            {
                start = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc).AddHours(-8);
            }
            else
            {
                start = DateTime.SpecifyKind(todayMyt.AddDays(-defaultDays), DateTimeKind.Utc).AddHours(-8);
            }

            if (endDate.HasValue)
            {
                // Include the entire end day through 23:59:59.999 MYT (start of next day MYT in UTC)
                end = DateTime.SpecifyKind(endDate.Value.Date.AddDays(1), DateTimeKind.Utc).AddHours(-8);
            }
            else
            {
                // Through end of today in Malaysia time
                end = DateTime.SpecifyKind(todayMyt.AddDays(1), DateTimeKind.Utc).AddHours(-8);
            }

            return (start, end);
        }

        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (start, end) = ParseDateRange(startDate, endDate, 30);

            var rawData = await _context.Orders
                .Where(o => (o.PaymentStatus == "Paid" || (o.PaymentMethod == "cash" && o.PaymentStatus != "Cancelled")) && o.CreatedAt >= start && o.CreatedAt < end)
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

            return Ok(dailyData);
        }

        [HttpGet("monthly")]
        public async Task<IActionResult> GetMonthlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (start, end) = ParseDateRange(startDate, endDate, 365);

            var rawData = await _context.Orders
                .Where(o => (o.PaymentStatus == "Paid" || (o.PaymentMethod == "cash" && o.PaymentStatus != "Cancelled")) && o.CreatedAt >= start && o.CreatedAt < end)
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

            return Ok(monthlyData);
        }

        [HttpGet("yearly")]
        public async Task<IActionResult> GetYearlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (start, end) = ParseDateRange(startDate, endDate, 365 * 5);

            var rawData = await _context.Orders
                .Where(o => (o.PaymentStatus == "Paid" || (o.PaymentMethod == "cash" && o.PaymentStatus != "Cancelled")) && o.CreatedAt >= start && o.CreatedAt < end)
                .GroupBy(o => o.CreatedAt.Year)
                .Select(g => new
                {
                    Year = g.Key,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(o => o.TotalAmount)
                })
                .OrderBy(y => y.Year)
                .ToListAsync();

            var yearlyData = rawData.Select(d => new
            {
                Year = d.Year.ToString(),
                d.TotalOrders,
                d.Revenue
            }).ToList();

            return Ok(yearlyData);
        }

        [HttpGet("vendor-performance")]
        public async Task<IActionResult> GetVendorPerformance([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (start, end) = ParseDateRange(startDate, endDate, 30);

            var activeVendors = await _context.Vendors
                .Where(v => v.IsActive)
                .Select(v => new { v.VendorId, v.VendorName })
                .ToListAsync();

            var salesData = await _context.VendorOrders
                .Where(vo => (vo.Order!.PaymentStatus == "Paid" || (vo.Order.PaymentMethod == "cash" && vo.Order.PaymentStatus != "Cancelled")) && vo.Order.CreatedAt >= start && vo.Order.CreatedAt < end)
                .GroupBy(vo => vo.VendorId)
                .Select(g => new
                {
                    VendorId = g.Key,
                    TotalOrders = g.Count(),
                    Revenue = g.Sum(vo => vo.VendorTotal)
                })
                .ToListAsync();

            var salesDict = salesData.ToDictionary(s => s.VendorId);

            var vendorData = activeVendors.Select(v =>
            {
                salesDict.TryGetValue(v.VendorId, out var s);
                return new
                {
                    vendorId = v.VendorId,
                    vendorName = v.VendorName,
                    totalOrders = s?.TotalOrders ?? 0,
                    revenue = s?.Revenue ?? 0m
                };
            })
            .OrderByDescending(v => v.revenue)
            .ThenBy(v => v.vendorName)
            .ToList();

            return Ok(vendorData);
        }

        [HttpGet("top-items")]
        public async Task<IActionResult> GetTopItems([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (start, end) = ParseDateRange(startDate, endDate, 30);

            var topItems = await _context.OrderItems
                .Include(oi => oi.VendorOrder).ThenInclude(vo => vo!.Order)
                .Include(oi => oi.MenuItem).ThenInclude(m => m!.Vendor)
                .Where(oi => (oi.VendorOrder!.Order!.PaymentStatus == "Paid" || (oi.VendorOrder.Order.PaymentMethod == "cash" && oi.VendorOrder.Order.PaymentStatus != "Cancelled")) && oi.VendorOrder.Order.CreatedAt >= start && oi.VendorOrder.Order.CreatedAt < end)
                .GroupBy(oi => new { oi.MenuItemId, oi.MenuItem!.Name, VendorName = oi.MenuItem.Vendor != null ? oi.MenuItem.Vendor.VendorName : "Unknown Vendor" })
                .Select(g => new
                {
                    menuItemId = g.Key.MenuItemId,
                    name = g.Key.Name,
                    itemName = g.Key.Name,
                    vendorName = g.Key.VendorName,
                    quantitySold = g.Sum(oi => oi.Quantity),
                    revenue = g.Sum(oi => oi.Subtotal)
                })
                .OrderByDescending(i => i.quantitySold)
                .ThenByDescending(i => i.revenue)
                .Take(10)
                .ToListAsync();

            return Ok(topItems);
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
