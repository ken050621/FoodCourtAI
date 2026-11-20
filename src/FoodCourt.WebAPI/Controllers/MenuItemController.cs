using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MenuItemController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;

        public MenuItemController(FoodCourtDbContext context)
        {
            _context = context;
        }

        [HttpGet("vendor/{vendorId}")]
        public async Task<IActionResult> GetVendorMenu(int vendorId)
        {
            var menuItems = await _context.MenuItems
                .Where(m => m.VendorId == vendorId)
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    img = m.ImageUrl,
                    category = m.Category,
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable,
                    modifiers = m.ModifierSections.Select(s => new {
                        id = s.Id,
                        name = s.Name,
                        options = s.Options.Select(o => new {
                            id = o.Id,
                            name = o.Name
                        })
                    })
                })
                .ToListAsync();

            return Ok(menuItems);
        }

        [HttpPost("check-stock")]
        public async Task<IActionResult> CheckStock([FromBody] List<int>? itemIds)
        {
            var ids = itemIds?.Where(id => id > 0).Distinct().ToList() ?? new List<int>();
            var items = await _context.MenuItems
                .Where(m => ids.Contains(m.MenuItemId))
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable
                })
                .ToListAsync();
            return Ok(items);
        }

        [HttpPost("recommendations")]
        public async Task<IActionResult> GetRecommendations([FromBody] List<int>? cartItemIds)
        {
            var cleanCartIds = cartItemIds?.Where(id => id > 0).Distinct().ToList() ?? new List<int>();

            // 1. Personalized FOT: Retrieve logged-in member's top ordered items (strictly scoped to this member)
            var memberPastItems = new List<int>();
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Customer"))
            {
                var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(idClaim, out int cid))
                {
                    memberPastItems = await _context.OrderItems
                        .Where(oi => oi.VendorOrder != null && oi.VendorOrder.Order != null && oi.VendorOrder.Order.CustomerId == cid)
                        .GroupBy(oi => oi.MenuItemId)
                        .OrderByDescending(g => g.Count())
                        .Select(g => g.Key)
                        .Take(5)
                        .ToListAsync();
                }
            }

            // 2. Fetch active rules with Antecedent and Consequent in stock and available
            var candidateRules = await _context.AssociationRules
                .Include(ar => ar.AntecedentItem)
                    .ThenInclude(m => m!.ModifierSections)
                        .ThenInclude(s => s.Options)
                .Include(ar => ar.ConsequentItem)
                    .ThenInclude(m => m!.ModifierSections)
                        .ThenInclude(s => s.Options)
                .Where(ar => 
                    ar.AntecedentItem != null && ar.AntecedentItem.IsAvailable && ar.AntecedentItem.StockQuantity > 0 &&
                    ar.ConsequentItem != null && ar.ConsequentItem.IsAvailable && ar.ConsequentItem.StockQuantity > 0)
                .OrderByDescending(ar => ar.Lift)
                .ThenByDescending(ar => ar.Confidence)
                .ThenBy(ar => ar.RuleId)
                .ToListAsync();

            var selectedRecommendations = new List<object>();
            var seenConsequentIds = new HashSet<int>(cleanCartIds);
            var seenPairs = new HashSet<(int, int)>();

            object CreateRecommendationDto(MenuItem con, MenuItem? ant, string type, decimal? lift)
            {
                return new {
                    id = con.MenuItemId,
                    name = con.Name,
                    description = con.Description,
                    price = con.Price,
                    img = con.ImageUrl,
                    category = con.Category,
                    stock = con.StockQuantity,
                    isAvailable = con.IsAvailable,
                    modifiers = con.ModifierSections.Select(s => new {
                        id = s.Id,
                        name = s.Name,
                        options = s.Options.Select(o => new {
                            id = o.Id,
                            name = o.Name
                        })
                    }),
                    pairedItem = ant == null ? null : new {
                        id = ant.MenuItemId,
                        name = ant.Name,
                        description = ant.Description,
                        price = ant.Price,
                        img = ant.ImageUrl,
                        category = ant.Category,
                        stock = ant.StockQuantity,
                        isAvailable = ant.IsAvailable,
                        modifiers = ant.ModifierSections.Select(s => new {
                            id = s.Id,
                            name = s.Name,
                            options = s.Options.Select(o => new {
                                id = o.Id,
                                name = o.Name
                            })
                        })
                    },
                    comboPrice = ant == null ? con.Price : (con.Price + ant.Price),
                    recommendationType = type,
                    lift = lift
                };
            }

            void TryAddRule(AssociationRule r, string type)
            {
                if (selectedRecommendations.Count >= 3) return;
                if (r.AntecedentItem == null || r.ConsequentItem == null) return;

                int antId = r.AntecedentItemId;
                int conId = r.ConsequentItemId;

                var pairKey = (Math.Min(antId, conId), Math.Max(antId, conId));
                if (seenConsequentIds.Contains(conId) || seenPairs.Contains(pairKey)) return;

                seenConsequentIds.Add(conId);
                seenPairs.Add(pairKey);

                selectedRecommendations.Add(CreateRecommendationDto(r.ConsequentItem, r.AntecedentItem, type, r.Lift));
            }

            // Priority 1: Cart-driven pairing (rules matching current items in cart)
            if (cleanCartIds.Any())
            {
                foreach (var r in candidateRules.Where(r => cleanCartIds.Contains(r.AntecedentItemId)))
                {
                    TryAddRule(r, "cart_pairing");
                    if (selectedRecommendations.Count >= 3) break;
                }
            }

            // Priority 2: Personalized member history (rules matching member's top past items)
            if (selectedRecommendations.Count < 3 && memberPastItems.Any())
            {
                foreach (var r in candidateRules.Where(r => memberPastItems.Contains(r.AntecedentItemId)))
                {
                    TryAddRule(r, "personalized");
                    if (selectedRecommendations.Count >= 3) break;
                }
            }

            // Priority 3: Fallback to General FOT (top association rules from shared transaction history)
            if (selectedRecommendations.Count < 3)
            {
                foreach (var r in candidateRules)
                {
                    TryAddRule(r, "popular_combo");
                    if (selectedRecommendations.Count >= 3) break;
                }
            }

            // Priority 4: Dynamic Fallback - fill remaining slots up to 3 using real menu items/orders
            if (selectedRecommendations.Count < 3 && cleanCartIds.Any())
            {
                // 4A: Items frequently co-ordered with the cart items in actual transactions
                var matchingOrderIds = await _context.OrderItems
                    .Where(oi => cleanCartIds.Contains(oi.MenuItemId) && oi.VendorOrder != null)
                    .Select(oi => oi.VendorOrder!.OrderId)
                    .Distinct()
                    .ToListAsync();

                if (matchingOrderIds.Any())
                {
                    var coItemIds = await _context.OrderItems
                        .Where(oi => oi.VendorOrder != null
                            && matchingOrderIds.Contains(oi.VendorOrder.OrderId)
                            && !cleanCartIds.Contains(oi.MenuItemId)
                            && !seenConsequentIds.Contains(oi.MenuItemId))
                        .GroupBy(oi => oi.MenuItemId)
                        .OrderByDescending(g => g.Count())
                        .Select(g => g.Key)
                        .Take(10)
                        .ToListAsync();

                    if (coItemIds.Any())
                    {
                        var coMenuItems = await _context.MenuItems
                            .Include(m => m.ModifierSections).ThenInclude(s => s.Options)
                            .Where(m => coItemIds.Contains(m.MenuItemId) && m.IsAvailable && m.StockQuantity > 0)
                            .ToDictionaryAsync(m => m.MenuItemId);

                        var firstCartId = cleanCartIds.First();
                        var primaryCartItem = await _context.MenuItems
                            .Include(m => m.ModifierSections).ThenInclude(s => s.Options)
                            .FirstOrDefaultAsync(m => m.MenuItemId == firstCartId);

                        foreach (var itemId in coItemIds)
                        {
                            if (selectedRecommendations.Count >= 3) break;
                            if (coMenuItems.TryGetValue(itemId, out var conItem))
                            {
                                var antItem = primaryCartItem;
                                var pairKey = antItem != null
                                    ? (Math.Min(conItem.MenuItemId, antItem.MenuItemId), Math.Max(conItem.MenuItemId, antItem.MenuItemId))
                                    : (conItem.MenuItemId, conItem.MenuItemId);

                                if (!seenConsequentIds.Contains(conItem.MenuItemId) && !seenPairs.Contains(pairKey))
                                {
                                    seenConsequentIds.Add(conItem.MenuItemId);
                                    seenPairs.Add(pairKey);
                                    selectedRecommendations.Add(CreateRecommendationDto(conItem, antItem, "cart_pairing", null));
                                }
                            }
                        }
                    }
                }
            }

            // 4B: Top historical co-occurring pairs from actual customer orders across all vendors
            if (selectedRecommendations.Count < 3)
            {
                var topPairs = await (
                    from o in _context.Orders
                    where o.PaymentStatus == "Paid" || (o.PaymentMethod == "cash" && o.PaymentStatus != "Cancelled")
                    from vo1 in o.VendorOrders
                    from oi1 in vo1.OrderItems
                    from vo2 in o.VendorOrders
                    from oi2 in vo2.OrderItems
                    where oi1.MenuItemId < oi2.MenuItemId
                          && !cleanCartIds.Contains(oi1.MenuItemId)
                          && !cleanCartIds.Contains(oi2.MenuItemId)
                    group o by new { Id1 = oi1.MenuItemId, Id2 = oi2.MenuItemId } into g
                    orderby g.Count() descending
                    select new { g.Key.Id1, g.Key.Id2, Count = g.Count() }
                ).Take(25).ToListAsync();

                if (topPairs.Any())
                {
                    var neededIds = topPairs.SelectMany(p => new[] { p.Id1, p.Id2 }).Distinct().ToList();
                    var pairMenuItems = await _context.MenuItems
                        .Include(m => m.ModifierSections).ThenInclude(s => s.Options)
                        .Where(m => neededIds.Contains(m.MenuItemId) && m.IsAvailable && m.StockQuantity > 0)
                        .ToDictionaryAsync(m => m.MenuItemId);

                    foreach (var p in topPairs)
                    {
                        if (selectedRecommendations.Count >= 3) break;
                        if (pairMenuItems.TryGetValue(p.Id1, out var item1) && pairMenuItems.TryGetValue(p.Id2, out var item2))
                        {
                            var pairKey = (Math.Min(item1.MenuItemId, item2.MenuItemId), Math.Max(item1.MenuItemId, item2.MenuItemId));
                            if (seenPairs.Contains(pairKey)) continue;

                            var item1IsDrink = item1.Category == "Beverage" || item1.Category == "Drink" || item1.Category == "Dessert";
                            var item2IsDrink = item2.Category == "Beverage" || item2.Category == "Drink" || item2.Category == "Dessert";

                            MenuItem ant = item1;
                            MenuItem con = item2;
                            if (item1IsDrink && !item2IsDrink)
                            {
                                ant = item2;
                                con = item1;
                            }

                            if (!seenConsequentIds.Contains(con.MenuItemId) && !seenConsequentIds.Contains(ant.MenuItemId))
                            {
                                seenConsequentIds.Add(con.MenuItemId);
                                seenPairs.Add(pairKey);
                                selectedRecommendations.Add(CreateRecommendationDto(con, ant, "popular_combo", null));
                            }
                        }
                    }
                }
            }

            // 4C: Top-selling available food paired with top-selling beverages/sides from other stalls
            if (selectedRecommendations.Count < 3)
            {
                var topDishes = await _context.MenuItems
                    .Include(m => m.ModifierSections).ThenInclude(s => s.Options)
                    .Where(m => m.IsAvailable && m.StockQuantity > 0
                        && !cleanCartIds.Contains(m.MenuItemId)
                        && !seenConsequentIds.Contains(m.MenuItemId)
                        && m.Category != "Beverage" && m.Category != "Drink")
                    .OrderByDescending(m => m.OrderItems.Count)
                    .Take(10)
                    .ToListAsync();

                var topDrinks = await _context.MenuItems
                    .Include(m => m.ModifierSections).ThenInclude(s => s.Options)
                    .Where(m => m.IsAvailable && m.StockQuantity > 0
                        && (m.Category == "Beverage" || m.Category == "Drink"))
                    .OrderByDescending(m => m.OrderItems.Count)
                    .Take(5)
                    .ToListAsync();

                foreach (var dish in topDishes)
                {
                    if (selectedRecommendations.Count >= 3) break;
                    if (seenConsequentIds.Contains(dish.MenuItemId)) continue;

                    var drink = topDrinks.FirstOrDefault(d =>
                        d.MenuItemId != dish.MenuItemId
                        && d.VendorId != dish.VendorId
                        && !seenConsequentIds.Contains(d.MenuItemId));

                    if (drink != null)
                    {
                        var pairKey = (Math.Min(dish.MenuItemId, drink.MenuItemId), Math.Max(dish.MenuItemId, drink.MenuItemId));
                        if (!seenPairs.Contains(pairKey))
                        {
                            seenConsequentIds.Add(drink.MenuItemId);
                            seenPairs.Add(pairKey);
                            selectedRecommendations.Add(CreateRecommendationDto(drink, dish, "popular_combo", null));
                            continue;
                        }
                    }

                    seenConsequentIds.Add(dish.MenuItemId);
                    selectedRecommendations.Add(CreateRecommendationDto(dish, null, "popular_combo", null));
                }
            }

            // 4D: Ultimate safety fallback - any remaining eligible menu items
            if (selectedRecommendations.Count < 3)
            {
                var remainingItems = await _context.MenuItems
                    .Include(m => m.ModifierSections).ThenInclude(s => s.Options)
                    .Where(m => m.IsAvailable && m.StockQuantity > 0
                        && !cleanCartIds.Contains(m.MenuItemId)
                        && !seenConsequentIds.Contains(m.MenuItemId))
                    .OrderBy(m => m.MenuItemId)
                    .Take(3 - selectedRecommendations.Count)
                    .ToListAsync();

                foreach (var item in remainingItems)
                {
                    seenConsequentIds.Add(item.MenuItemId);
                    selectedRecommendations.Add(CreateRecommendationDto(item, null, "popular_combo", null));
                }
            }

            return Ok(selectedRecommendations);
        }

        [HttpPost("drink-recommendation")]
        public async Task<IActionResult> GetDrinkRecommendation([FromBody] DrinkRecommendationRequest request)
        {
            if (request == null || request.FoodItemId <= 0)
                return BadRequest(new { message = "Invalid food item ID" });

            // 1. Verify the food item exists and is not a beverage
            var foodItem = await _context.MenuItems
                .Where(m => m.MenuItemId == request.FoodItemId)
                .Select(m => new { m.MenuItemId, m.Name, m.Category })
                .FirstOrDefaultAsync();

            if (foodItem == null || foodItem.Category == "Beverage")
                return Ok(null);

            var excluded = request.ExcludedDrinkIds?.Where(id => id > 0).Distinct().ToList() ?? new List<int>();

            int? recommendedDrinkId = null;
            string recommendationSource = "apriori_rule";

            // 2. Priority 1: Check active Apriori rules from AssociationRules matching this food item to an available Beverage
            var aprioriDrink = await _context.AssociationRules
                .Include(ar => ar.ConsequentItem)
                .Where(ar => ar.AntecedentItemId == request.FoodItemId
                          && ar.ConsequentItem != null
                          && ar.ConsequentItem.Category == "Beverage"
                          && ar.ConsequentItem.IsAvailable
                          && ar.ConsequentItem.StockQuantity > 0
                          && !excluded.Contains(ar.ConsequentItemId))
                .OrderByDescending(ar => ar.Lift)
                .ThenByDescending(ar => ar.Confidence)
                .ThenBy(ar => ar.RuleId)
                .Select(ar => new {
                    DrinkId = ar.ConsequentItemId
                })
                .FirstOrDefaultAsync();

            if (aprioriDrink != null && aprioriDrink.DrinkId > 0)
            {
                recommendedDrinkId = aprioriDrink.DrinkId;
                recommendationSource = "apriori_rule";
            }

            // 3. Fallback: SQL co-occurrence and popularity logic when no suitable Apriori beverage rule exists
            if (!recommendedDrinkId.HasValue || recommendedDrinkId.Value <= 0)
                {
                    // Base query for completed/valid orders containing this food item
                var foodOrderIdsQuery = _context.OrderItems
                    .Where(oi => oi.MenuItemId == request.FoodItemId 
                              && oi.VendorOrder != null 
                              && oi.VendorOrder.Order != null 
                              && (oi.VendorOrder.Order.PaymentStatus == "Paid" || oi.VendorOrder.Order.PaymentMethod == "cash"));

                // 2. Member-specific historical food-and-drink pairing (when sufficient data exists)
                if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Customer"))
                {
                    var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    if (int.TryParse(idClaim, out int cid))
                    {
                        var memberOrderIds = foodOrderIdsQuery
                            .Where(oi => oi.VendorOrder!.Order!.CustomerId == cid)
                            .Select(oi => oi.VendorOrder!.OrderId)
                            .Distinct();

                        var memberDrink = await _context.OrderItems
                            .Where(oi => memberOrderIds.Contains(oi.VendorOrder!.OrderId)
                                      && oi.MenuItem != null
                                      && oi.MenuItem.Category == "Beverage"
                                      && oi.MenuItem.IsAvailable
                                      && oi.MenuItem.StockQuantity > 0
                                      && !excluded.Contains(oi.MenuItemId))
                            .GroupBy(oi => oi.MenuItemId)
                            .Select(g => new {
                                DrinkId = g.Key,
                                Count = g.Count(),
                                TotalQty = g.Sum(x => x.Quantity)
                            })
                            .OrderByDescending(x => x.Count)
                            .ThenByDescending(x => x.TotalQty)
                            .ThenBy(x => x.DrinkId)
                            .FirstOrDefaultAsync();

                        if (memberDrink != null)
                        {
                            recommendedDrinkId = memberDrink.DrinkId;
                            recommendationSource = "member_history";
                        }
                    }
            }

            // 3. Fallback to shared historical food-and-drink pairing (or primary for Guest / new Members)
            if (!recommendedDrinkId.HasValue || recommendedDrinkId.Value <= 0)
            {
                var sharedOrderIds = foodOrderIdsQuery
                    .Select(oi => oi.VendorOrder!.OrderId)
                    .Distinct();

                var sharedDrink = await _context.OrderItems
                    .Where(oi => sharedOrderIds.Contains(oi.VendorOrder!.OrderId)
                              && oi.MenuItem != null
                              && oi.MenuItem.Category == "Beverage"
                              && oi.MenuItem.IsAvailable
                              && oi.MenuItem.StockQuantity > 0
                              && !excluded.Contains(oi.MenuItemId))
                    .GroupBy(oi => oi.MenuItemId)
                    .Select(g => new {
                        DrinkId = g.Key,
                        Count = g.Count(),
                        TotalQty = g.Sum(x => x.Quantity)
                    })
                    .OrderByDescending(x => x.Count)
                    .ThenByDescending(x => x.TotalQty)
                    .ThenBy(x => x.DrinkId)
                    .FirstOrDefaultAsync();

                if (sharedDrink != null)
                {
                    recommendedDrinkId = sharedDrink.DrinkId;
                    recommendationSource = "shared_history";
                }
            }

            // 4. Fallback to overall most popular available drink based on actual order counts
            if (!recommendedDrinkId.HasValue || recommendedDrinkId.Value <= 0)
            {
                var popularDrink = await _context.OrderItems
                    .Where(oi => oi.VendorOrder != null 
                              && oi.VendorOrder.Order != null 
                              && (oi.VendorOrder.Order.PaymentStatus == "Paid" || oi.VendorOrder.Order.PaymentMethod == "cash")
                              && oi.MenuItem != null
                              && oi.MenuItem.Category == "Beverage"
                              && oi.MenuItem.IsAvailable
                              && oi.MenuItem.StockQuantity > 0
                              && !excluded.Contains(oi.MenuItemId))
                    .GroupBy(oi => oi.MenuItemId)
                    .Select(g => new {
                        DrinkId = g.Key,
                        Count = g.Count(),
                        TotalQty = g.Sum(x => x.Quantity)
                    })
                    .OrderByDescending(x => x.Count)
                    .ThenByDescending(x => x.TotalQty)
                    .ThenBy(x => x.DrinkId)
                    .FirstOrDefaultAsync();

                if (popularDrink != null)
                {
                    recommendedDrinkId = popularDrink.DrinkId;
                    recommendationSource = "overall_popular";
                }
                else
                {
                    // Fallback if no order history records exist at all
                    var fallbackDrink = await _context.MenuItems
                        .Where(mi => mi.Category == "Beverage" && mi.IsAvailable && mi.StockQuantity > 0 && !excluded.Contains(mi.MenuItemId))
                        .OrderBy(mi => mi.MenuItemId)
                        .Select(mi => (int?)mi.MenuItemId)
                        .FirstOrDefaultAsync();

                    if (fallbackDrink.HasValue && fallbackDrink.Value > 0)
                    {
                        recommendedDrinkId = fallbackDrink.Value;
                        recommendationSource = "general_beverage";
                    }
                }
            }
            }

            if (!recommendedDrinkId.HasValue || recommendedDrinkId.Value <= 0)
            {
                return Ok(null);
            }

            // 5. Fetch full drink details with modifiers
            var drink = await _context.MenuItems
                .Where(m => m.MenuItemId == recommendedDrinkId.Value && m.IsAvailable && m.StockQuantity > 0)
                .Select(m => new {
                    id = m.MenuItemId,
                    name = m.Name,
                    description = m.Description,
                    price = m.Price,
                    img = m.ImageUrl,
                    category = m.Category,
                    stock = m.StockQuantity,
                    isAvailable = m.IsAvailable,
                    modifiers = m.ModifierSections.Select(s => new {
                        id = s.Id,
                        name = s.Name,
                        options = s.Options.Select(o => new {
                            id = o.Id,
                            name = o.Name
                        })
                    }),
                    foodId = foodItem.MenuItemId,
                    foodName = foodItem.Name,
                    source = recommendationSource,
                    promptMessage = $"Would you like to add {m.Name}?"
                })
                .FirstOrDefaultAsync();

            return Ok(drink);
        }
    }

    public class MenuItemDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsAvailable { get; set; }
        public IFormFile? Image { get; set; }
        public string? CustomizationConfig { get; set; }
    }

    public class DrinkRecommendationRequest
    {
        public int FoodItemId { get; set; }
        public List<int>? ExcludedDrinkIds { get; set; }
    }
}
