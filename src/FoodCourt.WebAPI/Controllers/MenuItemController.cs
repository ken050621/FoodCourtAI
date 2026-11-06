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
        private readonly IWebHostEnvironment _env;

        public MenuItemController(FoodCourtDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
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

            if (!candidateRules.Any())
            {
                return Ok(new List<object>());
            }

            var selectedRecommendations = new List<object>();
            var seenConsequentIds = new HashSet<int>(cleanCartIds);
            var seenPairs = new HashSet<(int, int)>();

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

                var con = r.ConsequentItem;
                var ant = r.AntecedentItem;

                selectedRecommendations.Add(new {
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
                    pairedItem = new {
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
                    comboPrice = con.Price + ant.Price,
                    recommendationType = type,
                    lift = r.Lift
                });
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

        [Authorize(Roles = "Vendor")]
        [HttpGet]
        public async Task<IActionResult> GetMyMenu()
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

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

        [Authorize(Roles = "Vendor")]
        [HttpPost]
        public async Task<IActionResult> AddMenuItem([FromForm] MenuItemDto request)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized(new { message = "Vendor profile not found" });

            var menuItem = new MenuItem
            {
                VendorId = vendorId.Value,
                Name = request.Name,
                Description = request.Description,
                Category = string.IsNullOrWhiteSpace(request.Category) ? "Main" : request.Category,
                Price = request.Price,
                StockQuantity = request.Stock,
                IsAvailable = request.IsAvailable
            };

            if (!string.IsNullOrWhiteSpace(request.CustomizationConfig))
            {
                try
                {
                    var sections = System.Text.Json.JsonSerializer.Deserialize<List<FoodCourt.WebAPI.Models.ModifierSection>>(request.CustomizationConfig, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (sections != null)
                    {
                        foreach (var s in sections)
                        {
                            menuItem.ModifierSections.Add(s);
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    // Ignore or handle parsing error
                    System.Console.WriteLine("Failed to parse CustomizationConfig: " + ex.Message);
                }
            }

            if (request.Image != null)
            {
                menuItem.ImageUrl = await SaveImageAsync(request.Image);
            }

            _context.MenuItems.Add(menuItem);
            await _context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        [Authorize(Roles = "Vendor")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMenuItem(int id, [FromForm] MenuItemDto request)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized();

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            menuItem.Name = request.Name;
            menuItem.Description = request.Description;
            menuItem.Category = string.IsNullOrWhiteSpace(request.Category) ? "Main" : request.Category;
            menuItem.Price = request.Price;
            menuItem.StockQuantity = request.Stock;
            menuItem.IsAvailable = request.IsAvailable;

            if (request.Image != null)
            {
                menuItem.ImageUrl = await SaveImageAsync(request.Image);
            }

            if (request.CustomizationConfig != null)
            {
                _context.ModifierSections.RemoveRange(menuItem.ModifierSections);
                
                if (!string.IsNullOrWhiteSpace(request.CustomizationConfig))
                {
                    try
                    {
                        var sections = System.Text.Json.JsonSerializer.Deserialize<List<FoodCourt.WebAPI.Models.ModifierSection>>(request.CustomizationConfig, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (sections != null)
                        {
                            foreach (var s in sections)
                            {
                                menuItem.ModifierSections.Add(s);
                            }
                        }
                    }
                    catch (System.Exception ex)
                    {
                        System.Console.WriteLine("Failed to parse CustomizationConfig: " + ex.Message);
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized();

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            _context.MenuItems.Remove(menuItem);
            await _context.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [Authorize]
        [HttpPut("{id}/toggle")]
        public async Task<IActionResult> ToggleAvailability(int id)
        {
            var vendorId = await GetCurrentVendorId();
            if (vendorId == null) return Unauthorized();

            var menuItem = await _context.MenuItems.Include(m => m.ModifierSections).ThenInclude(s => s.Options).FirstOrDefaultAsync(m => m.MenuItemId == id && m.VendorId == vendorId);
            if (menuItem == null) return NotFound();

            menuItem.IsAvailable = !menuItem.IsAvailable;
            await _context.SaveChangesAsync();
            return Ok(new { success = true, isAvailable = menuItem.IsAvailable });
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_env.WebRootPath, "images", "menu");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }
            return "/images/menu/" + uniqueFileName;
        }

        private async Task<int?> GetCurrentVendorId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int userId)) return null;

            var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.UserId == userId);
            return vendor?.VendorId;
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
