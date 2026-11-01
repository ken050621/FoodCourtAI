# Database Setup & Configuration Guide

This guide walks you through setting up, configuring, and verifying the **PostgreSQL** database for the **FoodCourtAI** platform.

---

## 1. Prerequisites

Before setting up the database, ensure you have the following installed:

- **PostgreSQL 16** (or PostgreSQL 14+) with default port `5432`.
- **.NET 8 SDK** (v8.0.x or later).
- **EF Core CLI Tools** (`dotnet-ef`). If not yet installed globally, run:
  ```bash
  dotnet tool install --global dotnet-ef
  ```
- **psql CLI** or **pgAdmin 4** (included with standard PostgreSQL installations).

---

## 2. PostgreSQL Installation & Database Creation

### Step 2.1: Start PostgreSQL Service
Ensure the local PostgreSQL service is running:
- **Windows**: Check `services.msc` &rarr; `postgresql-x64-16` is "Running".
- **Linux**: `sudo systemctl status postgresql`
- **macOS**: `brew services list`

### Step 2.2: Create the Database
Open your terminal / command prompt and connect to PostgreSQL:
```bash
psql -U postgres
```
*(Enter your PostgreSQL master password when prompted)*

In the `psql` console, create the dedicated database:
```sql
CREATE DATABASE "FoodCourtDB";
\q
```

---

## 3. Connection String Configuration (User Secrets)

To prevent accidental commits of local database credentials to GitHub, `FoodCourt.WebAPI` reads connection strings from **ASP.NET Core User Secrets** in local development, falling back to `appsettings.json`.

### Step 3.1: Set User Secret
Run the following command from the repository root, replacing `<YOUR_POSTGRES_PASSWORD>` with your actual local PostgreSQL password:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=FoodCourtDB;Username=postgres;Password=<YOUR_POSTGRES_PASSWORD>" --project src/FoodCourt.WebAPI
```

### Step 3.2: Verify Configured Secrets
You can inspect configured secrets to ensure the connection string is stored properly:
```bash
dotnet user-secrets list --project src/FoodCourt.WebAPI
```

> [!NOTE]
> `src/FoodCourt.WebAPI/appsettings.json` contains a baseline configuration without passwords (`Host=localhost;Database=FoodCourtDB;Username=postgres`). User Secrets override this configuration safely outside the git directory (`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` on Windows).

---

## 4. Entity Framework Core Migrations

Once the database is created and the connection string is configured, apply the existing Entity Framework Core migrations to build the complete relational schema.

### Step 4.1: Run Database Update
Execute the following command from the repository root:
```bash
dotnet ef database update --project src/FoodCourt.WebAPI
```

This applies all 7 verified migration scripts in chronological sequence:
1. `20260816154241_InitialCreate`: Initial relational schema, primary keys, and relationships.
2. `20260816161320_ProtectTransactionHistory`: `Restrict` delete behaviors on audit trails.
3. `20260831164337_AddPaymentMethod`: Adds `PaymentMethod` and `ToyyibPayBillCode` to `Orders`.
4. `20260901002443_AddMenuItemCategory`: Adds `Category` ('Main', 'Beverage', 'Dessert') to `MenuItems`.
5. `20260910031625_AddTableIsActive`: Adds active toggle state to `Tables`.
6. `20260914160700_AddItemCustomizations`: Adds `ModifierSections` and `ModifierOptions`.
7. `20260916211958_AddCustomerToOrder`: Adds `CustomerId` relation linking `Orders` to `SystemUsers`.

### Resulting Tables Created in PostgreSQL:
| Table Name | Description | Key Relationships |
| :--- | :--- | :--- |
| `SystemUsers` | User credentials & roles (`Admin`, `Vendor`, `Customer`) | 1-to-1 with `Vendors`, 1-to-many with `Orders` |
| `Vendors` | Food court vendor profiles | FK `UserId` &rarr; `SystemUsers` |
| `Tables` | Dining tables and Base64 QR stickers | Unique index on `TableNumber` |
| `MenuItems` | Food & drink items with stock and price | FK `VendorId` &rarr; `Vendors` |
| `ModifierSections` | Customization groups (e.g. Ice Level, Sweetness) | FK `MenuItemId` &rarr; `MenuItems` |
| `ModifierOptions` | Selectable options under each section | FK `ModifierSectionId` &rarr; `ModifierSections` |
| `Orders` | Parent order container & payment records | FK `TableId` &rarr; `Tables`, FK `CustomerId` &rarr; `SystemUsers` |
| `VendorOrders` | Sub-orders grouped per vendor (Kanban) | FK `OrderId` &rarr; `Orders`, FK `VendorId` &rarr; `Vendors` |
| `OrderItems` | Line items with selected customizations & notes | FK `VendorOrderId` &rarr; `VendorOrders`, FK `MenuItemId` |
| `AssociationRules` | AI Apriori rules (Support, Confidence, Lift) | FKs to `MenuItems` (`Antecedent`, `Consequent`) |

---

## 5. Seeding Realistic Demonstration Data

A complete idempotent seed script is provided in `scripts/database/seed-demo.sql` to populate a fresh database with realistic demonstration data:

- **Admin Account**: `admin` / `demo`
- **4 Vendor Accounts**:
  - `vendor` / `demo` (Pak Ali Nasi Lemak)
  - `chickenrice` / `demo` (Ah Keong Chicken Rice)
  - `westernfood` / `demo` (Uncle Bob Western Grill)
  - `drinkstall` / `demo` (Kopitiam Beverage & Kopi)
- **3 Customer Accounts**: `alex`, `sarah`, `michael` (password: `demo`)
- **8 Dining Tables**: `Table 1` through `Table 8`
- **16 Menu Items**: Fully linked to local image assets in `/images/menu/*.jpg`
- **Drink & Food Modifiers**: Ice levels, sweetness levels, and sauce choices
- **Historical Completed Orders**: Multi-vendor transactions designed for BI reports and Apriori ML rule training

### How to Execute the Seed Script:

#### Using Command Prompt / Terminal:
```bash
psql -U postgres -d FoodCourtDB -f scripts/database/seed-demo.sql
```

#### Using Windows PowerShell:
```powershell
Get-Content scripts\database\seed-demo.sql | psql -U postgres -d FoodCourtDB
```

#### Using pgAdmin 4:
1. Open **pgAdmin 4** and connect to your server.
2. Right-click `FoodCourtDB` &rarr; select **Query Tool**.
3. Open `scripts/database/seed-demo.sql`.
4. Click **Execute / Run (F5)**.

> [!TIP]
> The seed script uses `ON CONFLICT DO NOTHING`. It is safe to re-run and will not overwrite or duplicate existing records.

---

## 6. Configuring Python Apriori Engine Database Access

The machine learning recommendation engine (`scripts/AprioriEngine/generate_rules.py`) communicates directly with PostgreSQL using `psycopg2`.

1. Open or create `scripts/AprioriEngine/.env`:
   ```ini
   DB_PASSWORD=<YOUR_POSTGRES_PASSWORD>
   ```
2. Install the required Python packages:
   ```bash
   pip install psycopg2-binary pandas mlxtend
   ```
3. Test the connection and generate the initial association rules:
   ```bash
   python scripts/AprioriEngine/generate_rules.py
   ```
   *The engine will inspect completed orders, calculate Support, Confidence, and Lift, and insert validated rules into `AssociationRules`.*

---

## 7. Verification Steps

To verify your database is properly initialized:

### 1. Database Record Counts:
Run the following query in `psql`:
```sql
SELECT 
    (SELECT COUNT(*) FROM "SystemUsers") AS users_count,
    (SELECT COUNT(*) FROM "Vendors") AS vendors_count,
    (SELECT COUNT(*) FROM "Tables") AS tables_count,
    (SELECT COUNT(*) FROM "MenuItems") AS menu_items_count,
    (SELECT COUNT(*) FROM "Orders") AS orders_count;
```

Expected output for a freshly seeded database:
- `users_count`: &ge; 8
- `vendors_count`: &ge; 4
- `tables_count`: &ge; 8
- `menu_items_count`: &ge; 16
- `orders_count`: &ge; 6

### 2. Application Startup Check:
Start the Web API:
```bash
dotnet run --project src/FoodCourt.WebAPI --urls "http://localhost:5000"
```
Navigate to `http://localhost:5000` in your browser. If the page loads and vendors/menu items appear without database connection errors, your database setup is complete!

---

## 8. Troubleshooting Common Errors

| Error Symptom | Cause | Solution |
| :--- | :--- | :--- |
| `fe_sendauth: no password supplied` or `401 Unauthorized` | The application or script is attempting to connect to PostgreSQL without credentials. | Run `dotnet user-secrets set` as described in Section 3, and ensure `DB_PASSWORD` is set in `scripts/AprioriEngine/.env`. |
| `password authentication failed for user "postgres"` | Incorrect PostgreSQL password in User Secrets or `.env`. | Verify your PostgreSQL password by testing `psql -U postgres`. Update the secret with the correct password. |
| `Connection refused (127.0.0.1:5432)` | PostgreSQL service is not running or listening on port 5432. | Start the PostgreSQL service via Windows Services (`services.msc`) or your OS service manager. |
| `dotnet-ef : The term 'dotnet-ef' is not recognized` | Entity Framework Core CLI tools are not installed globally. | Run `dotnet tool install --global dotnet-ef` and restart your terminal. |
| `relation "SystemUsers" already exists` | The database was already partially initialized or created outside EF Core. | Either run `dotnet ef database update` on a fresh clean database, or run `scripts/database/seed-demo.sql` directly if tables are already created. |
| Duplicate Key Error when placing orders | Auto-increment sequence is out of sync after manual SQL inserts. | Re-run Section 7 of `scripts/database/seed-demo.sql` (`SELECT setval(...)`) to align PostgreSQL identity sequences with the current maximum IDs. |
