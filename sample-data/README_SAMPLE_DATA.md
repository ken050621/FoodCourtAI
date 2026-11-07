# FoodCourtAI - Sample Dataset & Demonstration Guide

This folder contains the complete, realistic sample dataset and documentation required to restore, run, and evaluate the **FoodCourtAI** Multi-Vendor Smart Food Court Ordering & Recommendation System.

---

## 1. Deliverables in This Folder

| File | Description |
|---|---|
| [`DEMO_ACCOUNTS.txt`](./DEMO_ACCOUNTS.txt) | Plain-text reference of all 19 demo accounts (Admin, 10 Vendors, 8 Customers) with passwords, emails, URLs, and notes. |
| [`FoodCourtDB.sql`](./FoodCourtDB.sql) | Universal plain-text PostgreSQL SQL dump containing all tables, constraints, sequences, and data (recommended). |
| [`FoodCourtDB.dump`](./FoodCourtDB.dump) | PostgreSQL custom archive format dump (compatible with `pg_restore`). |
| [`README_SAMPLE_DATA.md`](./README_SAMPLE_DATA.md) | This setup, restoration, and demonstration guide. |

---

## 2. Dataset Overview

The dataset models an active, authentic Malaysian food court environment:

- **System Users (`SystemUsers`)**:
  - `1` System Administrator (`admin`)
  - `10` Official Vendor Accounts (`vendor1` to `vendor10`)
  - `8` Registered Member Accounts (`customer1` to `customer8`) with registered demo emails (`customer1@example.com` to `customer8@example.com`)
  - *All demo accounts use password:* `demo`
- **10 Official Vendor Stalls**:
  1. *Mak Cik Siti Nasi Lemak* (Malay Cuisine)
  2. *Ah Kow Hainanese Chicken Rice* (Chinese Chicken Rice)
  3. *Ah Guan Penang Char Kway Teow* (Penang Fried Noodles)
  4. *Kak Rose Laksa & Noodles* (Laksa & Noodle Specialist)
  5. *Restoran Al-Barakah Roti Canai* (Mamak Roti Canai & Teh Tarik)
  6. *Warisan Satay Kajang* (Kajang Satay & Peanut Sauce)
  7. *Uncle Bob Western Grill* (Western Chops & Burgers)
  8. *Sizzling Claypot House* (Claypot Rice & Sizzling Noodles)
  9. *Penang Road Famous Cendol & ABC* (Traditional Desserts)
  10. *Uncle Lim Kopitiam Beverages* (Local Beverages & Coffee)
- **Dining Tables**: `T01` to `T10`, each linked to table QR code routing.
- **50 Menu Items**: 5 signature dishes per stall across `Main`, `Side`, `Beverage`, and `Dessert` categories with realistic pricing and stock tracking.
- **Modifier Sections & Options**: Sugar levels, ice options, chicken cuts, spice levels, gravy preferences, and toppings.
- **Comprehensive Malaysian Food Court Transactions**:
  - `103` Orders (spanning single-stall and multi-vendor orders, counter cash, and online FPX)
  - `161` Vendor Orders across all stalls
  - `234` Order Items with item-level customizations and notes
  - High transaction density across September, October, and November 2026 for rich Vendor Reports demonstrations
- **AI Recommendation Engine**:
  - `24` Apriori Association Rules mined from actual transaction patterns with Support $\ge 0.10$, Confidence $\ge 0.40$, and Lift $> 1.0$, powering live smart recommendations.
- **Customer Member Security & Password Management**:
  - Single-use, cryptographically secure 30-minute password reset tokens stored in `PasswordResetTokens` table (storing SHA-256 token hash).
  - Complete EF Core migration history tracking `20261107013648_AddCustomerEmailAndPasswordResetTokens`.

---

## 3. Database Restoration Guide

### Prerequisites
- PostgreSQL 14, 15, 16, 17, or 18 installed and running.
- Access to the `postgres` superuser account or a user with database creation privileges.

---

### Step 1: Create the Database

Open a terminal (PowerShell, Command Prompt, or Bash) and execute:

```bash
createdb -U postgres FoodCourtDB
```

*Alternatively, using pgAdmin / DBeaver:*
1. Connect to your local PostgreSQL server.
2. Right-click **Databases** &rarr; **Create** &rarr; **Database...**
3. Name the database `FoodCourtDB` and click **Save**.

---

### Step 2: Restore the Dataset

#### Method A: Universal SQL Script (Recommended)
This method works across all PostgreSQL versions (v14–v18) and platforms (Windows, macOS, Linux):

```bash
psql -U postgres -d FoodCourtDB -f sample-data/FoodCourtDB.sql
```

*Or via pgAdmin 4:*
1. Select the `FoodCourtDB` database.
2. Open **Tools** &rarr; **Query Tool**.
3. Open `sample-data/FoodCourtDB.sql` and click **Execute (F5)**.

#### Method B: PostgreSQL Custom Archive (`.dump`)
If you prefer using `pg_restore`:

```bash
pg_restore -U postgres -d FoodCourtDB --no-owner --no-privileges sample-data/FoodCourtDB.dump
```

---

### Step 3: Verify the Restored Database

Execute the following query in your database tool to confirm all tables and row counts:

```sql
SELECT 'SystemUsers' AS "Table", COUNT(*) AS "Rows" FROM "SystemUsers"
UNION ALL SELECT 'Vendors', COUNT(*) FROM "Vendors"
UNION ALL SELECT 'Tables', COUNT(*) FROM "Tables"
UNION ALL SELECT 'MenuItems', COUNT(*) FROM "MenuItems"
UNION ALL SELECT 'ModifierSections', COUNT(*) FROM "ModifierSections"
UNION ALL SELECT 'ModifierOptions', COUNT(*) FROM "ModifierOptions"
UNION ALL SELECT 'Orders', COUNT(*) FROM "Orders"
UNION ALL SELECT 'VendorOrders', COUNT(*) FROM "VendorOrders"
UNION ALL SELECT 'OrderItems', COUNT(*) FROM "OrderItems"
UNION ALL SELECT 'AssociationRules', COUNT(*) FROM "AssociationRules"
UNION ALL SELECT 'PasswordResetTokens', COUNT(*) FROM "PasswordResetTokens"
UNION ALL SELECT '__EFMigrationsHistory', COUNT(*) FROM "__EFMigrationsHistory";
```

**Expected Record Counts:**
- `SystemUsers`: **23** (Includes admin, 10 vendors, 8 customer members with emails, plus system accounts)
- `Vendors`: **12**
- `Tables`: **11**
- `MenuItems`: **54**
- `ModifierSections`: **21**
- `ModifierOptions`: **62**
- `Orders`: **103**
- `VendorOrders`: **161**
- `OrderItems`: **234**
- `AssociationRules`: **24**
- `PasswordResetTokens`: **3**
- `__EFMigrationsHistory`: **8**

All foreign keys, indexes, and sequence identity counters are automatically synchronized by the restore script.

---

## 4. Application Configuration & Startup

### Step 1: Configure Connection String
Open `src/FoodCourt.WebAPI/appsettings.json` and update the connection string to include your local PostgreSQL password:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=FoodCourtDB;Username=postgres;Password=YOUR_POSTGRES_PASSWORD"
  }
}
```

> **Note:** If your PostgreSQL service uses a non-default port (e.g., `5433`), append `;Port=5433` to the connection string.

---

### Step 2: Run the WebAPI Project
From the repository root directory, run:

```bash
dotnet run --project src/FoodCourt.WebAPI --urls "http://localhost:5000"
```

Once running, the application is accessible at:
- **Base URL:** `http://localhost:5000`

---

## 5. Demo Accounts & Portals

All accounts use the common demo password: `demo`

### A. System Administrator Portal
- **Login URL:** [`http://localhost:5000/admin/login.html`](http://localhost:5000/admin/login.html)
- **Username:** `admin`
- **Password:** `demo`
- **Modules to Evaluate:**
  - **Dashboard:** Live food court revenue, active vendors, orders breakdown.
  - **Menu Items Directory:** View-only catalog of all items across all stalls with live stock.
  - **Vendor Management:** Create and toggle vendor stalls.
  - **Member Management:** Registered customer spending, order histories, and membership status.
  - **All Orders:** Cross-vendor order oversight with search, status filters, and payment breakdown.
  - **Tables & QR Codes:** Live QR code generator for tables `T01`–`T10`.
  - **Sales Reports:** Daily, monthly, yearly, vendor performance, and top-selling items charts.
  - **AI Recommendation Engine:** Inspection of mined association rules with Lift and Confidence metrics.

---

### B. Vendor Stall Portals (10 Stalls)
- **Login URL:** [`http://localhost:5000/vendor/login.html`](http://localhost:5000/vendor/login.html)
- **Password:** `demo` (for all vendor accounts)

| Stall Name | Username | Cuisine |
|---|---|---|
| Mak Cik Siti Nasi Lemak | `vendor1` | Traditional Malay Nasi Lemak & Rendang |
| Ah Kow Hainanese Chicken Rice | `vendor2` | Steamed & Roasted Chicken Rice |
| Ah Guan Penang Char Kway Teow | `vendor3` | Penang Wok-Hei Char Kway Teow |
| Kak Rose Laksa & Noodles | `vendor4` | Penang Asam Laksa & Curry Mee |
| Restoran Al-Barakah Roti Canai | `vendor5` | Mamak Roti Canai, Murtabak & Teh Tarik |
| Warisan Satay Kajang | `vendor6` | Satay Kajang with Peanut Sauce |
| Uncle Bob Western Grill | `vendor7` | Chicken Chop, Burgers & Western Grill |
| Sizzling Claypot House | `vendor8` | Claypot Chicken Rice & Sizzling Noodles |
| Penang Road Famous Cendol & ABC | `vendor9` | Traditional Shaved Ice & Cendol |
| Uncle Lim Kopitiam Beverages | `vendor10` | Kopi O, Cham, Milo Dinosaur & Drinks |

- **Modules to Evaluate:**
  - **Live Orders Board:** Kanban columns (`Pending` &rarr; `Preparing` &rarr; `Ready` &rarr; `Completed`) and List view with search and audio alerts.
  - **Menu Management:** Edit prices, toggle item availability, manage stock count, and configure modifier options.
  - **Vendor Reports:** Stall-specific sales analytics and top-performing dishes.

---

### C. Customer Dine-In, Member Ordering & Password Reset
- **Table URL (Simulated QR Scan):** [`http://localhost:5000/?table=T01`](http://localhost:5000/?table=T01) (or `T02` through `T10`)
- **Customer Accounts:** `customer1` to `customer8` (Password: `demo`)
- **Key Features to Evaluate:**
  - **Multi-Vendor Cart:** Add items from multiple stalls into a single checkout.
  - **10% Membership Discount:** Log in with `customer1` to see the automated 10% discount applied to the order subtotal.
  - **AI Smart Recommendations:** View cross-sell items dynamically suggested by the Apriori association engine.
  - **Live Order Tracking:** After placing an order, view status progression per vendor in real time.
  - **Customer Member Forgot Password:** Click "Forgot Password?" in the Sign In modal, enter a registered email (e.g. `customer1@example.com`), and receive a single-use 30-minute password reset link (saved to `src/FoodCourt.WebAPI/App_Data/SentEmails/` in local development fallback mode). Open the reset link to test changing password with the password show/hide eye toggle buttons.
  - **Guest Ordering:** Order without logging in; select counter cash or FPX payment.

---

## 6. (Optional) Apriori Rule Generation Engine

The system includes a Python engine in `scripts/AprioriEngine/` that mines association rules from the PostgreSQL database using the Apriori algorithm:

```bash
# Optional: re-generate rules from the database
cd scripts/AprioriEngine
python generate_rules.py
```

- **Thresholds:** Min Support = 0.10, Min Confidence = 0.40, Min Lift > 1.0.
- Rules are automatically updated in the `AssociationRules` table and displayed in the Admin AI Engine portal.

---

## 7. Troubleshooting & Notes

1. **Port in Use:** If port `5000` is in use, start the app with another port:
   `dotnet run --project src/FoodCourt.WebAPI --urls "http://localhost:5050"`
2. **PostgreSQL Service:** Ensure the PostgreSQL service is running (`net start postgresql-x64-18` on Windows, or `sudo systemctl status postgresql` on Linux).
3. **No External Dependencies for Database:** Both the `.sql` and `.dump` files are self-contained and require no internet access or external package downloads.
