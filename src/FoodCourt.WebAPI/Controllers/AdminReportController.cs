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

        private static (DateTime startUtc, DateTime endUtc, DateTime startLocal, DateTime endLocal) ParseDateRange(DateTime? startDate, DateTime? endDate, int defaultDays = 30)
        {
            // Malaysia timezone is UTC+8
            var nowMyt = DateTime.UtcNow.AddHours(8);
            var todayMyt = nowMyt.Date;

            DateTime startLocal;
            DateTime endLocal;

            if (startDate.HasValue)
            {
                startLocal = startDate.Value.Date;
            }
            else
            {
                startLocal = defaultDays == 365 
                    ? new DateTime(todayMyt.Year, 1, 1) 
                    : (defaultDays >= 365 * 4 ? new DateTime(todayMyt.Year - 4, 1, 1) : todayMyt.AddDays(-defaultDays));
            }

            if (endDate.HasValue)
            {
                endLocal = endDate.Value.Date;
            }
            else
            {
                endLocal = defaultDays >= 365 ? new DateTime(todayMyt.Year, 12, 31) : todayMyt;
            }

            var startUtc = DateTime.SpecifyKind(startLocal, DateTimeKind.Utc).AddHours(-8);
            var endUtc = DateTime.SpecifyKind(endLocal.AddDays(1), DateTimeKind.Utc).AddHours(-8);

            return (startUtc, endUtc, startLocal, endLocal);
        }

        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyTransactions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (startUtc, endUtc, startLocal, endLocal) = ParseDateRange(startDate, endDate, 30);

            var orders = await _context.Orders
                .Include(o => o.VendorOrders)
                .Where(o => (o.PaymentStatus == "Paid" || (o.PaymentMethod == "cash" && o.PaymentStatus != "Cancelled")) && o.CreatedAt >= startUtc && o.CreatedAt < endUtc)
                .ToListAsync();

            var ordersByLocalDate = orders
                .GroupBy(o => o.CreatedAt.AddHours(8).Date)
                .ToDictionary(g => g.Key, g => g.ToList());

            var dailyData = new List<object>();
            for (var d = startLocal; d <= endLocal; d = d.AddDays(1))
            {
                if (ordersByLocalDate.TryGetValue(d, out var group))
                {
                    var netRevenue = group.Sum(o => o.TotalAmount);
                    var grossSales = group.Sum(o => o.VendorOrders.Sum(vo => vo.VendorTotal));
                    var absorbedDiscount = group.Where(o => o.CustomerId != null).Sum(o => Math.Round(o.VendorOrders.Sum(vo => vo.VendorTotal) * 0.10m, 2));
                    dailyData.Add(new
                    {
                        Date = d.ToString("yyyy-MM-dd"),
                        TotalOrders = group.Count,
                        Revenue = netRevenue,
                        NetRevenue = netRevenue,
                        GrossSales = grossSales,
                        AbsorbedDiscount = absorbedDiscount
                    });
                }
                else
                {
                    dailyData.Add(new
                    {
                        Date = d.ToString("yyyy-MM-dd"),
                        TotalOrders = 0,
                        Revenue = 0m,
                        NetRevenue = 0m,
                        GrossSales = 0m,
                        AbsorbedDiscount = 0m
                    });
                }
            }

            return Ok(dailyData);
        }

        [HttpGet("monthly")]
        public async Task<IActionResult> GetMonthlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (startUtc, endUtc, startLocal, endLocal) = ParseDateRange(startDate, endDate, 365);

            var orders = await _context.Orders
                .Include(o => o.VendorOrders)
                .Where(o => (o.PaymentStatus == "Paid" || (o.PaymentMethod == "cash" && o.PaymentStatus != "Cancelled")) && o.CreatedAt >= startUtc && o.CreatedAt < endUtc)
                .ToListAsync();

            var ordersByLocalMonth = orders
                .GroupBy(o => {
                    var local = o.CreatedAt.AddHours(8);
                    return (local.Year, local.Month);
                })
                .ToDictionary(g => g.Key, g => g.ToList());

            var monthlyData = new List<object>();
            var curMonth = new DateTime(startLocal.Year, startLocal.Month, 1);
            var endMonthLimit = new DateTime(endLocal.Year, endLocal.Month, 1);

            while (curMonth <= endMonthLimit)
            {
                var key = (curMonth.Year, curMonth.Month);
                if (ordersByLocalMonth.TryGetValue(key, out var group))
                {
                    var netRevenue = group.Sum(o => o.TotalAmount);
                    var grossSales = group.Sum(o => o.VendorOrders.Sum(vo => vo.VendorTotal));
                    var absorbedDiscount = group.Where(o => o.CustomerId != null).Sum(o => Math.Round(o.VendorOrders.Sum(vo => vo.VendorTotal) * 0.10m, 2));
                    monthlyData.Add(new
                    {
                        Month = curMonth.ToString("yyyy-MMM"),
                        TotalOrders = group.Count,
                        Revenue = netRevenue,
                        NetRevenue = netRevenue,
                        GrossSales = grossSales,
                        AbsorbedDiscount = absorbedDiscount
                    });
                }
                else
                {
                    monthlyData.Add(new
                    {
                        Month = curMonth.ToString("yyyy-MMM"),
                        TotalOrders = 0,
                        Revenue = 0m,
                        NetRevenue = 0m,
                        GrossSales = 0m,
                        AbsorbedDiscount = 0m
                    });
                }

                curMonth = curMonth.AddMonths(1);
            }

            return Ok(monthlyData);
        }

        [HttpGet("yearly")]
        public async Task<IActionResult> GetYearlySales([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (startUtc, endUtc, startLocal, endLocal) = ParseDateRange(startDate, endDate, 365 * 5);

            var orders = await _context.Orders
                .Include(o => o.VendorOrders)
                .Where(o => (o.PaymentStatus == "Paid" || (o.PaymentMethod == "cash" && o.PaymentStatus != "Cancelled")) && o.CreatedAt >= startUtc && o.CreatedAt < endUtc)
                .ToListAsync();

            var ordersByLocalYear = orders
                .GroupBy(o => o.CreatedAt.AddHours(8).Year)
                .ToDictionary(g => g.Key, g => g.ToList());

            var yearlyData = new List<object>();
            for (int y = startLocal.Year; y <= endLocal.Year; y++)
            {
                if (ordersByLocalYear.TryGetValue(y, out var group))
                {
                    var netRevenue = group.Sum(o => o.TotalAmount);
                    var grossSales = group.Sum(o => o.VendorOrders.Sum(vo => vo.VendorTotal));
                    var absorbedDiscount = group.Where(o => o.CustomerId != null).Sum(o => Math.Round(o.VendorOrders.Sum(vo => vo.VendorTotal) * 0.10m, 2));
                    yearlyData.Add(new
                    {
                        Year = y.ToString(),
                        TotalOrders = group.Count,
                        Revenue = netRevenue,
                        NetRevenue = netRevenue,
                        GrossSales = grossSales,
                        AbsorbedDiscount = absorbedDiscount
                    });
                }
                else
                {
                    yearlyData.Add(new
                    {
                        Year = y.ToString(),
                        TotalOrders = 0,
                        Revenue = 0m,
                        NetRevenue = 0m,
                        GrossSales = 0m,
                        AbsorbedDiscount = 0m
                    });
                }
            }

            return Ok(yearlyData);
        }

        [HttpGet("vendor-performance")]
        public async Task<IActionResult> GetVendorPerformance([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest(new { message = "Start date must be earlier than or equal to end date." });
            }

            var (startUtc, endUtc, _, _) = ParseDateRange(startDate, endDate, 30);

            var activeVendors = await _context.Vendors
                .Where(v => v.IsActive)
                .Select(v => new { v.VendorId, v.VendorName })
                .ToListAsync();

            var vendorOrders = await _context.VendorOrders
                .Include(vo => vo.Order)
                .Where(vo => (vo.Order!.PaymentStatus == "Paid" || (vo.Order.PaymentMethod == "cash" && vo.Order.PaymentStatus != "Cancelled")) && vo.Order.CreatedAt >= startUtc && vo.Order.CreatedAt < endUtc)
                .ToListAsync();

            var salesDict = vendorOrders
                .GroupBy(vo => vo.VendorId)
                .ToDictionary(
                    g => g.Key,
                    g => {
                        var gross = g.Sum(vo => vo.VendorTotal);
                        var disc = g.Where(vo => vo.Order!.CustomerId != null).Sum(vo => Math.Round(vo.VendorTotal * 0.10m, 2));
                        return new
                        {
                            TotalOrders = g.Count(),
                            GrossEarnings = gross,
                            AbsorbedDiscount = disc,
                            CustomerPaid = gross - disc
                        };
                    }
                );

            var vendorData = activeVendors.Select(v =>
            {
                salesDict.TryGetValue(v.VendorId, out var s);
                var gross = s?.GrossEarnings ?? 0m;
                var disc = s?.AbsorbedDiscount ?? 0m;
                var custPaid = s?.CustomerPaid ?? 0m;
                return new
                {
                    vendorId = v.VendorId,
                    vendorName = v.VendorName,
                    totalOrders = s?.TotalOrders ?? 0,
                    revenue = gross,
                    grossEarnings = gross,
                    absorbedDiscount = disc,
                    customerPaid = custPaid
                };
            })
            .OrderByDescending(v => v.grossEarnings)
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

            var (startUtc, endUtc, _, _) = ParseDateRange(startDate, endDate, 30);

            var topItems = await _context.OrderItems
                .Include(oi => oi.VendorOrder).ThenInclude(vo => vo!.Order)
                .Include(oi => oi.MenuItem).ThenInclude(m => m!.Vendor)
                .Where(oi => (oi.VendorOrder!.Order!.PaymentStatus == "Paid" || (oi.VendorOrder.Order.PaymentMethod == "cash" && oi.VendorOrder.Order.PaymentStatus != "Cancelled")) && oi.VendorOrder.Order.CreatedAt >= startUtc && oi.VendorOrder.Order.CreatedAt < endUtc)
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
