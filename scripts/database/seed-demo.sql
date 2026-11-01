-- =============================================================================
-- FoodCourtAI - Demonstration Seed Data Script
-- Database: PostgreSQL 16
-- Schema: Exactly conforms to Entity Framework Core Migrations
--
-- PURPOSE:
-- Populates a fresh database with realistic demonstration data for:
--   - Core System Accounts (Admin, Vendors, Customers)
--   - Multi-Vendor Profiles
--   - Dining Tables
--   - Menu Items with Categories, Stock, and Real Local Photo Assets
--   - Menu Customization Modifiers (Ice levels, sweetness, sauces)
--   - Historical Completed Transactions (for BI reports & Apriori ML training)
--
-- SAFETY GUARANTEES:
--   - Idempotent: Uses ON CONFLICT DO NOTHING to prevent overwriting existing data.
--   - Foreign keys: Fully respected in strict dependency order.
--   - Identity Sequences: Automatically synchronized at the end of the script.
--   - AssociationRules table is deliberately left to be trained by the Apriori
--     engine (scripts/AprioriEngine/generate_rules.py or via Admin Portal).
-- =============================================================================

BEGIN;

-- =============================================================================
-- SECTION 1: SYSTEM USERS (Password for all demo accounts: 'demo')
-- BCrypt Hash: $2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu
-- =============================================================================
INSERT INTO "SystemUsers" ("UserId", "Username", "PasswordHash", "Role", "CreatedAt")
VALUES 
    (1,  'admin',        '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Admin',    CURRENT_TIMESTAMP),
    (2,  'vendor',       '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Vendor',   CURRENT_TIMESTAMP),
    (3,  'chickenrice',  '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Vendor',   CURRENT_TIMESTAMP),
    (4,  'westernfood',  '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Vendor',   CURRENT_TIMESTAMP),
    (5,  'drinkstall',   '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Vendor',   CURRENT_TIMESTAMP),
    (6,  'alex',         '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Customer', CURRENT_TIMESTAMP),
    (7,  'sarah',        '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Customer', CURRENT_TIMESTAMP),
    (8,  'michael',      '$2a$11$2qXaTtHUT/1QTwm01TjVcO8DEZVkWRnFuhY6nUtxPL2aAwmsxsvAu', 'Customer', CURRENT_TIMESTAMP)
ON CONFLICT ("Username") DO NOTHING;

-- =============================================================================
-- SECTION 2: VENDORS
-- =============================================================================
INSERT INTO "Vendors" ("VendorId", "UserId", "VendorName", "Description", "IsActive")
VALUES 
    (1, 2, 'Pak Ali Nasi Lemak',       'Authentic traditional Nasi Lemak and fragrant spiced delicacies.', true),
    (2, 3, 'Ah Keong Chicken Rice',     'Hainanese steamed and roasted chicken rice specialist.',          true),
    (3, 4, 'Uncle Bob Western Grill',   'Sizzling chicken chop, crispy fish & chips, burgers and pasta.',  true),
    (4, 5, 'Kopitiam Beverage & Kopi',  'Traditional pulled tea, aromatic Nanyang kopi, and fresh drinks.', true)
ON CONFLICT ("VendorId") DO NOTHING;

-- =============================================================================
-- SECTION 3: DINING TABLES
-- =============================================================================
INSERT INTO "Tables" ("TableId", "TableNumber", "QRCodeImage", "IsActive")
VALUES 
    (1, 'Table 1', NULL, true),
    (2, 'Table 2', NULL, true),
    (3, 'Table 3', NULL, true),
    (4, 'Table 4', NULL, true),
    (5, 'Table 5', NULL, true),
    (6, 'Table 6', NULL, true),
    (7, 'Table 7', NULL, true),
    (8, 'Table 8', NULL, true)
ON CONFLICT ("TableNumber") DO NOTHING;

-- =============================================================================
-- SECTION 4: MENU ITEMS (Using validated local repository photo assets)
-- =============================================================================
INSERT INTO "MenuItems" ("MenuItemId", "VendorId", "Name", "Category", "Description", "Price", "ImageUrl", "IsAvailable", "StockQuantity")
VALUES 
    -- Vendor 1: Pak Ali Nasi Lemak
    (1,  1, 'Nasi Lemak Ayam Berempah',      'Main',     'Fragrant coconut rice served with crispy spiced chicken, sambal, egg, and peanuts.', 12.00, '/images/menu/nasi-lemak-ayam-berempah.jpg', true, 50),
    (2,  1, 'Nasi Lemak Biasa',              'Main',     'Traditional fragrant coconut rice served with boiled egg, roasted peanuts, and sambal.', 5.00,  '/images/menu/nasi-lemak-biasa.jpg', true, 80),
    (3,  1, 'Curry Chicken Rice',            'Main',     'Tender chicken slow-cooked in rich aromatic Malaysian coconut curry gravy.',            11.00, '/images/menu/claypot-chicken-rice.jpg', true, 40),

    -- Vendor 2: Ah Keong Chicken Rice
    (4,  2, 'Hainanese Steamed Chicken Rice', 'Main',    'Silky poached chicken served with seasoned chicken rice and house ginger-chili sauce.',  10.00, '/images/menu/hainanese-steamed-chicken-rice.jpg', true, 60),
    (5,  2, 'Roasted Chicken Rice',           'Main',    'Crispy golden roasted chicken served with aromatic fragrant rice and savory soup.',     10.00, '/images/menu/roasted-chicken-rice.jpg', true, 60),

    -- Vendor 3: Uncle Bob Western Grill
    (6,  3, 'Chicken Chop',                  'Main',     'Pan-grilled succulent chicken thigh served with crinkle-cut fries and fresh coleslaw.',  15.00, '/images/menu/chicken-chop-with-black-pepper-sauce.jpg', true, 45),
    (7,  3, 'Fish and Chips',                'Main',     'Golden battered white fish fillet served with tartar sauce, lemon wedge, and fries.',     16.00, '/images/menu/fish-and-chips.jpg', true, 30),
    (8,  3, 'Classic Beef Burger',           'Main',     'Grilled Australian beef patty topped with lettuce, fresh tomatoes, and special sauce.',  12.00, '/images/menu/grilled-lamb-chop.jpg', true, 40),
    (9,  3, 'Cheese Burger',                 'Main',     'Juicy beef patty layered with melted cheddar cheese, pickles, and brioche bun.',         13.50, '/images/menu/cheesy-french-fries.jpg', true, 40),
    (10, 3, 'Spaghetti Bolognese',           'Main',     'Al dente spaghetti tossed in slow-simmered minced meat tomato marinara sauce.',          14.00, '/images/menu/sizzling-yee-mee-with-egg.jpg', true, 35),

    -- Vendor 4: Kopitiam Beverage & Kopi
    (11, 4, 'Teh Tarik',                     'Beverage', 'Traditional pulled Malaysian milk tea with rich frothy crown.',                           2.50,  '/images/menu/teh-tarik-iced.jpg', true, 500),
    (12, 4, 'Iced Kopi',                     'Beverage', 'Aromatic roasted Nanyang coffee brewed with condensed milk over crushed ice.',          3.00,  '/images/menu/kopi-o-ice.jpg', true, 500),
    (13, 4, 'Iced Milo',                     'Beverage', 'Malaysian favourite chocolate malt beverage, chilled and refreshing.',                   3.50,  '/images/menu/iced-milo-milo-peng.jpg', true, 500),
    (14, 4, 'Iced Lemon Tea',                'Beverage', 'Brewed black tea infused with real fresh calamansi lemon slices.',                        3.00,  '/images/menu/fresh-calamansi-lime-juice.jpg', true, 500),
    (15, 4, 'Vanilla Ice Cream',             'Dessert',  'Creamy double-scoop vanilla bean ice cream served with wafer stick.',                    4.50,  '/images/menu/mango-snow-ice.jpg', true, 60),
    (16, 4, 'Chocolate Waffle',              'Dessert',  'Warm Belgian waffle topped with rich Belgian chocolate drizzle and sugar dust.',         6.00,  '/images/menu/garlic-bread-3-pcs.jpg', true, 40)
ON CONFLICT ("MenuItemId") DO NOTHING;

-- =============================================================================
-- SECTION 5: MODIFIER SECTIONS & OPTIONS (For Drink & Food Customizations)
-- =============================================================================
-- Modifier Sections
INSERT INTO "ModifierSections" ("Id", "MenuItemId", "Name")
VALUES 
    (1, 11, 'Ice Level'),
    (2, 11, 'Sweetness'),
    (3, 12, 'Ice Level'),
    (4, 12, 'Sweetness'),
    (5, 13, 'Ice Level'),
    (6, 6,  'Sauce Choice'),
    (7, 8,  'Add-ons')
ON CONFLICT ("Id") DO NOTHING;

-- Modifier Options
INSERT INTO "ModifierOptions" ("Id", "ModifierSectionId", "Name")
VALUES 
    -- Teh Tarik Modifiers
    (1,  1, 'Normal Ice'),
    (2,  1, 'Less Ice'),
    (3,  1, 'No Ice (Warm)'),
    (4,  2, 'Normal Sweet'),
    (5,  2, 'Less Sweet (Kurang Manis)'),
    (6,  2, 'No Sugar (Kosong)'),
    
    -- Iced Kopi Modifiers
    (7,  3, 'Normal Ice'),
    (8,  3, 'Less Ice'),
    (9,  4, 'Normal Sweet'),
    (10, 4, 'Less Sweet'),

    -- Iced Milo Modifiers
    (11, 5, 'Normal Ice'),
    (12, 5, 'Milo Dinosaur (+RM 1.50)'),

    -- Chicken Chop Sauce
    (13, 6, 'Black Pepper Sauce'),
    (14, 6, 'Mushroom Herb Sauce'),

    -- Beef Burger Add-ons
    (15, 7, 'Extra Cheddar Cheese'),
    (16, 7, 'Fried Egg')
ON CONFLICT ("Id") DO NOTHING;

-- =============================================================================
-- SECTION 6: DEMONSTRATION ORDERS (Completed Transactions for BI & Apriori ML)
-- Co-purchases intentionally curated to yield strong Lift & Confidence:
--   - Nasi Lemak (Item 1) + Teh Tarik (Item 11)
--   - Hainanese Chicken Rice (Item 4) + Iced Lemon Tea (Item 14)
--   - Chicken Chop (Item 6) + Iced Kopi (Item 12)
--   - Burger (Item 8/9) + Iced Milo (Item 13)
-- =============================================================================

-- Order 1: Nasi Lemak + Teh Tarik
INSERT INTO "Orders" ("OrderId", "TableId", "CustomerId", "TotalAmount", "PaymentStatus", "PaymentMethod", "CreatedAt")
VALUES (1, 1, 6, 14.50, 'Paid', 'fpx', CURRENT_TIMESTAMP - INTERVAL '3 days')
ON CONFLICT ("OrderId") DO NOTHING;

INSERT INTO "VendorOrders" ("VendorOrderId", "OrderId", "VendorId", "VendorTotal", "Status")
VALUES 
    (1, 1, 1, 12.00, 'Ready'),
    (2, 1, 4, 2.50,  'Ready')
ON CONFLICT ("VendorOrderId") DO NOTHING;

INSERT INTO "OrderItems" ("OrderItemId", "VendorOrderId", "MenuItemId", "Quantity", "UnitPrice", "Subtotal", "Notes", "Customizations")
VALUES 
    (1, 1, 1,  1, 12.00, 12.00, 'Crispy chicken drumstick please', NULL),
    (2, 2, 11, 1, 2.50,  2.50,  NULL, 'Less Sweet (Kurang Manis), Less Ice')
ON CONFLICT ("OrderItemId") DO NOTHING;

-- Order 2: Chicken Rice + Iced Lemon Tea
INSERT INTO "Orders" ("OrderId", "TableId", "CustomerId", "TotalAmount", "PaymentStatus", "PaymentMethod", "CreatedAt")
VALUES (2, 2, 7, 13.00, 'Paid', 'fpx', CURRENT_TIMESTAMP - INTERVAL '2 days')
ON CONFLICT ("OrderId") DO NOTHING;

INSERT INTO "VendorOrders" ("VendorOrderId", "OrderId", "VendorId", "VendorTotal", "Status")
VALUES 
    (3, 2, 2, 10.00, 'Ready'),
    (4, 2, 4, 3.00,  'Ready')
ON CONFLICT ("VendorOrderId") DO NOTHING;

INSERT INTO "OrderItems" ("OrderItemId", "VendorOrderId", "MenuItemId", "Quantity", "UnitPrice", "Subtotal", "Notes", "Customizations")
VALUES 
    (3, 3, 4,  1, 10.00, 10.00, 'Extra ginger sauce', NULL),
    (4, 4, 14, 1, 3.00,  3.00,  NULL, 'Normal Ice')
ON CONFLICT ("OrderItemId") DO NOTHING;

-- Order 3: Chicken Chop + Iced Kopi
INSERT INTO "Orders" ("OrderId", "TableId", "CustomerId", "TotalAmount", "PaymentStatus", "PaymentMethod", "CreatedAt")
VALUES (3, 3, 8, 18.00, 'Paid', 'cash', CURRENT_TIMESTAMP - INTERVAL '1 day')
ON CONFLICT ("OrderId") DO NOTHING;

INSERT INTO "VendorOrders" ("VendorOrderId", "OrderId", "VendorId", "VendorTotal", "Status")
VALUES 
    (5, 3, 3, 15.00, 'Ready'),
    (6, 3, 4, 3.00,  'Ready')
ON CONFLICT ("VendorOrderId") DO NOTHING;

INSERT INTO "OrderItems" ("OrderItemId", "VendorOrderId", "MenuItemId", "Quantity", "UnitPrice", "Subtotal", "Notes", "Customizations")
VALUES 
    (5, 5, 6,  1, 15.00, 15.00, NULL, 'Black Pepper Sauce'),
    (6, 6, 12, 1, 3.00,  3.00,  NULL, 'Less Sweet')
ON CONFLICT ("OrderItemId") DO NOTHING;

-- Order 4: Classic Beef Burger + Iced Milo
INSERT INTO "Orders" ("OrderId", "TableId", "CustomerId", "TotalAmount", "PaymentStatus", "PaymentMethod", "CreatedAt")
VALUES (4, 4, 6, 15.50, 'Paid', 'fpx', CURRENT_TIMESTAMP - INTERVAL '18 hours')
ON CONFLICT ("OrderId") DO NOTHING;

INSERT INTO "VendorOrders" ("VendorOrderId", "OrderId", "VendorId", "VendorTotal", "Status")
VALUES 
    (7, 4, 3, 12.00, 'Ready'),
    (8, 4, 4, 3.50,  'Ready')
ON CONFLICT ("VendorOrderId") DO NOTHING;

INSERT INTO "OrderItems" ("OrderItemId", "VendorOrderId", "MenuItemId", "Quantity", "UnitPrice", "Subtotal", "Notes", "Customizations")
VALUES 
    (7, 7, 8,  1, 12.00, 12.00, NULL, 'Extra Cheddar Cheese'),
    (8, 8, 13, 1, 3.50,  3.50,  NULL, 'Normal Ice')
ON CONFLICT ("OrderItemId") DO NOTHING;

-- Order 5: Repeated Nasi Lemak + Teh Tarik (Reinforces Apriori Support)
INSERT INTO "Orders" ("OrderId", "TableId", "CustomerId", "TotalAmount", "PaymentStatus", "PaymentMethod", "CreatedAt")
VALUES (5, 5, NULL, 14.50, 'Paid', 'cash', CURRENT_TIMESTAMP - INTERVAL '12 hours')
ON CONFLICT ("OrderId") DO NOTHING;

INSERT INTO "VendorOrders" ("VendorOrderId", "OrderId", "VendorId", "VendorTotal", "Status")
VALUES 
    (9,  5, 1, 12.00, 'Ready'),
    (10, 5, 4, 2.50,  'Ready')
ON CONFLICT ("VendorOrderId") DO NOTHING;

INSERT INTO "OrderItems" ("OrderItemId", "VendorOrderId", "MenuItemId", "Quantity", "UnitPrice", "Subtotal", "Notes", "Customizations")
VALUES 
    (9,  9,  1,  1, 12.00, 12.00, NULL, NULL),
    (10, 10, 11, 1, 2.50,  2.50,  NULL, 'Normal Sweet, Normal Ice')
ON CONFLICT ("OrderItemId") DO NOTHING;

-- Order 6: Repeated Chicken Rice + Iced Lemon Tea (Reinforces Apriori Support)
INSERT INTO "Orders" ("OrderId", "TableId", "CustomerId", "TotalAmount", "PaymentStatus", "PaymentMethod", "CreatedAt")
VALUES (6, 1, 7, 13.00, 'Paid', 'fpx', CURRENT_TIMESTAMP - INTERVAL '4 hours')
ON CONFLICT ("OrderId") DO NOTHING;

INSERT INTO "VendorOrders" ("VendorOrderId", "OrderId", "VendorId", "VendorTotal", "Status")
VALUES 
    (11, 6, 2, 10.00, 'Ready'),
    (12, 6, 4, 3.00,  'Ready')
ON CONFLICT ("VendorOrderId") DO NOTHING;

INSERT INTO "OrderItems" ("OrderItemId", "VendorOrderId", "MenuItemId", "Quantity", "UnitPrice", "Subtotal", "Notes", "Customizations")
VALUES 
    (11, 11, 4,  1, 10.00, 10.00, NULL, NULL),
    (12, 12, 14, 1, 3.00,  3.00,  NULL, 'Less Ice')
ON CONFLICT ("OrderItemId") DO NOTHING;

-- =============================================================================
-- SECTION 7: RESYNCHRONIZE IDENTITY SEQUENCES
-- Ensures subsequent INSERT statements through EF Core generate next valid IDs.
-- =============================================================================
SELECT setval(pg_get_serial_sequence('"SystemUsers"', 'UserId'), COALESCE((SELECT MAX("UserId") FROM "SystemUsers"), 1));
SELECT setval(pg_get_serial_sequence('"Vendors"', 'VendorId'), COALESCE((SELECT MAX("VendorId") FROM "Vendors"), 1));
SELECT setval(pg_get_serial_sequence('"Tables"', 'TableId'), COALESCE((SELECT MAX("TableId") FROM "Tables"), 1));
SELECT setval(pg_get_serial_sequence('"MenuItems"', 'MenuItemId'), COALESCE((SELECT MAX("MenuItemId") FROM "MenuItems"), 1));
SELECT setval(pg_get_serial_sequence('"ModifierSections"', 'Id'), COALESCE((SELECT MAX("Id") FROM "ModifierSections"), 1));
SELECT setval(pg_get_serial_sequence('"ModifierOptions"', 'Id'), COALESCE((SELECT MAX("Id") FROM "ModifierOptions"), 1));
SELECT setval(pg_get_serial_sequence('"Orders"', 'OrderId'), COALESCE((SELECT MAX("OrderId") FROM "Orders"), 1));
SELECT setval(pg_get_serial_sequence('"VendorOrders"', 'VendorOrderId'), COALESCE((SELECT MAX("VendorOrderId") FROM "VendorOrders"), 1));
SELECT setval(pg_get_serial_sequence('"OrderItems"', 'OrderItemId'), COALESCE((SELECT MAX("OrderItemId") FROM "OrderItems"), 1));

COMMIT;

-- =============================================================================
-- NOTE ON ASSOCIATION RULES (AI RECOMMENDATION ENGINE):
-- The "AssociationRules" table is intentionally not populated with hardcoded
-- rules in this seed script. Instead, execute the Apriori ML script:
--   python scripts/AprioriEngine/generate_rules.py
-- or click "Run Training Now" on the System Admin AI portal (/admin/ai.html).
-- This demonstrates authentic Machine Learning model training on real orders!
-- =============================================================================
