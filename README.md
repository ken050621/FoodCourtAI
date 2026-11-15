# FoodCourtAI - Integrated Multi-Vendor Ordering & AI Recommendation System

[![.NET 8](https://img.shields.io/badge/.NET-8.0-blue.svg)](https://dotnet.microsoft.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791.svg)](https://www.postgresql.org/)
[![Python ML](https://img.shields.io/badge/Python-3.10%2B-yellow.svg)](https://www.python.org/)
[![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-purple.svg)](https://getbootstrap.com/)
[![License](https://img.shields.io/badge/License-Academic%20FYP-green.svg)]()

> **Final Year Project (FYP)**  
> An integrated, web-based multi-vendor food court ordering and recommendation platform. Designed to eliminate physical ordering queues, streamline decentralized food stall operations, provide contactless table-based QR dining, and increase Average Order Value (AOV) through an AI-powered Market Basket Analysis (Apriori algorithm) recommendation engine.

---

## Table of Contents

- [Project Overview & Objectives](#project-overview--objectives)
- [System Architecture & Technologies](#system-architecture--technologies)
- [Main Features & Modules](#main-features--modules)
- [Visual Assets & Menu Catalog](#visual-assets--menu-catalog)
- [Repository Folder Structure](#repository-folder-structure)
- [Prerequisites](#prerequisites)
- [Installation & Running Guide](#installation--running-guide)
- [Default Demo Credentials](#default-demo-credentials)
- [Documentation & Detailed Guides](#documentation--detailed-guides)

---

## Project Overview & Objectives

In traditional food courts, customers face significant friction: standing in separate lines for different stalls, managing multiple cash transactions, and struggling to coordinate orders. Food stall vendors face order chaos, manual queue tracking, and limited cross-stall sales visibility.

**FoodCourtAI** solves these challenges through:
1. **Unified Multi-Vendor Cart**: Customers scan a table QR code and order from multiple independent stalls in a single transaction.
2. **AI Market Basket Recommendations**: Uses the mathematical **Apriori Algorithm** to analyze historical transactions and provide real-time beverage cross-selling and combo recommendations with measured Lift and Confidence.
3. **Decentralized Vendor Kanban Queues**: Orders automatically decompose into separate sub-orders for each stall's live preparation board with automated polling.
4. **Flexible Hybrid Payments**: Supports traditional cash counter payments as well as official **ToyyibPay Sandbox** integration (FPX Online Banking & e-Wallet) backed by zero-trust server-side verification and automated inventory restoration.
5. **Dynamic Mobile QR Engine**: Generates unique Base64 PNG QR code table stickers configurable with external tunnel URLs (`PublicBaseUrl`) so customers can scan using their actual smartphones.

---

## System Architecture & Technologies

```
+-----------------------------------------------------------------------------------+
|                                  CLIENT LAYER                                     |
|  - Customer App (Mobile / Desktop)      - Vendor Portal      - System Admin       |
|  (Responsive HTML5, Vanilla JavaScript ES6+, Bootstrap 5.3, Bootstrap Icons)       |
+-----------------------------------------+-----------------------------------------+
                                          | HTTP / REST (HttpOnly Cookie Auth)
+-----------------------------------------v-----------------------------------------+
|                              ASP.NET CORE 8 WEB API                               |
|  - AuthController (BCrypt, Cookie Auth) - OrderController (Stock & HMAC Tracking) |
|  - MenuItemController (Recommendations) - VendorMenuController (Validated Upload)  |
|  - VendorOrdersController (Live Kanban) - AdminAiController (Process Runner)      |
|  - TableController (QRCoder Engine)     - PaymentController (Zero-Trust Webhooks) |
+--------------------+------------------------------------+-------------------------+
                     |                                    |
                     | Entity Framework Core 8            | Process Execution
+--------------------v--------------------+     +---------v-------------------------+
|           POSTGRESQL 16                 |     |     PYTHON 3 ML ENGINE            |
|  - Relational Schema (10 Tables)        |     |  - Apriori Association Mining     |
|  - Identity Keys & Restrict Cascades    |<----+  - pandas & mlxtend               |
|  - Full Order & Customization History   |     |  - scripts/AprioriEngine/         |
+-----------------------------------------+     +-----------------------------------+
```

- **Backend Framework**: .NET 8 ASP.NET Core (C# Web API).
- **Database**: PostgreSQL 16 with Entity Framework Core 8 and Npgsql.
- **Machine Learning Engine**: Python 3.10+ (`pandas`, `mlxtend`, `psycopg2-binary`) executing Apriori Association Rule Mining.
- **Frontend / UI**: HTML5, Vanilla ES6+ JavaScript, Bootstrap 5.3 CSS, Bootstrap Icons (no heavy JS framework overhead, fast rendering).
- **Authentication & Authorization**: Secure HttpOnly, SameSite=Strict Cookie Authentication (`FoodCourtAuth`) with BCrypt password hashing and role-based access control (`Admin`, `Vendor`, `Customer`).
- **Cryptographic Order Tracking (IDOR Protection)**: Cryptographically protected HMAC-SHA256 tracking tokens for anonymous guest orders preventing Insecure Direct Object Reference (IDOR) attacks, with constant-time verification.
- **Secure File Uploads**: `VendorMenuController` enforces strict multi-layer upload validation (file size $\le 5$ MB, allowed `.jpg`/`.jpeg`/`.png` extensions, MIME validation, and file header magic bytes).
- **Payment Gateway**: ToyyibPay FPX & e-Wallet Sandbox API with zero-trust verification and stock safeguards.
- **QR Code Engine**: QRCoder generating server-side Base64 PNG data URIs.

---

## Main Features & Modules

### 1. Customer Dining-In & Takeaway Module (`/customer/`)
- **Contactless QR Ordering**: Seamless anonymous entry via table parameters (`/customer/home.html?table=Table%201`), central camera scanner, or Takeaway mode.
- **Multi-Vendor Cart**: Browse multiple stalls, filter by categories (*Main*, *Beverage*, *Dessert*), and combine dishes into one cart.
- **Item Customizations**: Full support for modifier groups (e.g. *Ice Level*, *Sweetness*, *Sauce Choice*).
- **AI Drink Cross-Selling**: Adding a food item prompts a modal offering a recommended drink pairing based on calculated association rules.
- **AI Cart Combos**: Dynamic cart banner suggests pairing items with calculated combo bundle pricing and Lift metrics.
- **Member Privileges**: Registered members receive an automatic 10% discount, access to past order history, and self-service password reset (`/customer/reset-password.html`) with time-limited (30 min) secure single-use tokens.
- **Cryptographically Secure Order Tracking**: Visual step progress indicator (*Received* &rarr; *Preparing* &rarr; *Ready* &rarr; *Completed*). Anonymous guest orders track status using a 64-hex HMAC-SHA256 token stored in client `localStorage`, preventing order enumeration and IDOR tampering.

### 2. Vendor Management Module (`/vendor/`)
- **Role-Based Access**: Each stall has isolated credentials and only sees their own menu and incoming sub-orders.
- **Live Kanban Board**: Visual columns (*Pending*, *Preparing*, *Ready*, *Completed*) updating via real-time background polling.
- **Menu & Stock Controls**: Edit prices, update stock counts, toggle availability, and configure customization modifiers via `VendorMenuController` with secure image uploads.
- **Vendor Analytics**: Real-time reports on daily transactions, monthly sales, and top-selling dishes with Malaysia UTC+8 timezone awareness.

### 3. System Administrator Module (`/admin/`)
- **Executive Dashboard**: High-level KPIs (Total Vendors, Tables, AI Rules, Revenue, Active Orders).
- **Vendor Onboarding**: Add, edit, activate, or deactivate food stalls.
- **Menu Items Management (`/admin/menu-items.html`)**: Centralized catalog displaying all 50+ menu items across all stalls with local image previews, prices, real-time stock levels, availability toggles, vendor/category filtering, and instant search.
- **Table & QR Management**: Configurable `PublicBaseUrl` setting, preview table QR stickers, download stickers, and perform one-click batch regeneration.
- **AI Recommendation Engine**: Inspect active association rules, review mathematical metrics (Support, Confidence, Lift), and trigger on-demand model retraining via subprocess.
- **Business Intelligence & Association Analytics**: Comprehensive daily and monthly sales breakdown, vendor revenue comparisons, and analytics showing revenue generated by AI cross-sell rules.

### 4. Central Portal Gateway (`/index.html`)
- Unified landing hub providing instant switching between Customer, Vendor, and Admin portals, plus an integrated camera QR scanner modal.

---

## Visual Assets & Menu Catalog

The repository includes pre-configured, high-quality local photography assets for all demonstration menu items located in `src/FoodCourt.WebAPI/wwwroot/images/menu/`:

| Malay Delicacies | Chicken Rice & Noodles | Western Grill | Kopitiam Beverages & Desserts |
| :---: | :---: | :---: | :---: |
| Nasi Lemak Ayam Berempah | Hainanese Steamed Chicken | Sizzling Chicken Chop | Authentic Frothy Teh Tarik |
| Rendang Daging Tok | Roasted Chicken Rice | Crispy Fish & Chips | Aromatic Kopi O Ice |
| Satay Kajang (Ayam/Daging) | Penang Duck Egg Char Kway Teow | Grilled Lamb Chop | Chilled Milo Peng & Calamansi |
| Roti Canai & Murtabak Ayam | Nyonya Curry Laksa & Har Mee | Cheesy French Fries & Garlic Bread | Traditional Cendol & ABC Ice |

> [!NOTE]
> All 50 menu items are served directly from the local WebAPI static assets directory (`wwwroot/images/menu/`) using normalized lowercase slug filenames (e.g., `/images/menu/nasi-lemak-ayam-berempah.jpg`). This ensures 100% offline-capable rendering during academic presentations without relying on third-party image CDNs or experiencing HTTP 404 broken links.

---

## Repository Folder Structure

```text
FoodCourtAI/
├── docs/                                  # Project Documentation
│   ├── DATABASE_SETUP.md                  # Comprehensive PostgreSQL & EF Core setup guide
│   └── DEMO_GUIDE.md                      # Step-by-step presentation & grading evaluation guide
├── sample-data/                           # Portable Database Deliverables & Demo Accounts
│   ├── DEMO_ACCOUNTS.txt                  # Full list of demo credentials & portal roles
│   ├── FoodCourtDB.dump                   # Optional local binary dump (excluded from Git)
│   ├── FoodCourtDB.sql                    # Full PostgreSQL SQL restore script (50 items, 103 orders across 10 stalls)
│   └── README_SAMPLE_DATA.md              # Lecturer sample data restoration & setup instructions
├── scripts/                               # Automation & Database Scripts
│   ├── AprioriEngine/                     # Python Machine Learning Subsystem
│   │   ├── .env                           # Local database password configuration
│   │   ├── generate_rules.py              # Apriori association rule mining algorithm
│   │   └── requirements.txt               # Python dependencies (pandas, mlxtend, psycopg2)
│   └── database/
│       └── seed-demo.sql                  # Idempotent PostgreSQL demonstration seed script
├── src/                                   # Source Code
│   └── FoodCourt.WebAPI/                  # ASP.NET Core 8 Web API Project
│       ├── Controllers/                   # REST API Controllers (Admin, Vendor, Customer, Payment)
│       ├── Data/                          # EF Core DbContext & Entity Configuration
│       ├── DTOs/                          # Data Transfer Objects
│       ├── Migrations/                    # Entity Framework Core Migration History
│       ├── Models/                        # Domain Entities (SystemUser, Vendor, Order, etc.)
│       ├── Options/                       # Strongly-typed configuration options (ToyyibPay)
│       ├── Services/                      # Domain Services (ToyyibPayService, EmailService)
│       ├── wwwroot/                       # Decoupled Web Client Frontend
│       │   ├── admin/                     # System Administration pages (Dashboard, Menu Items, Reports, AI, QR)
│       │   ├── css/                       # Bootstrap extensions & vendor stylesheets
│       │   ├── customer/                  # Customer ordering, cart, tracking & password reset screens
│       │   ├── images/menu/               # 50 Local menu item photography assets
│       │   ├── js/                        # Client-side API and UI logic
│       │   ├── vendor/                    # Vendor kitchen & menu management screens
│       │   ├── favicon.svg                # System icon
│       │   └── index.html                 # Central Portal Gateway
│       ├── appsettings.json               # Baseline configuration
│       ├── FoodCourt.WebAPI.csproj        # .NET project specification
│       └── Program.cs                     # Web application entry point & middleware pipeline
├── .gitignore                             # Git ignore rules (builds, user secrets, and database dumps)
└── README.md                              # Main repository documentation
```

---

## Prerequisites

Ensure you have the following installed before running the project:

- **.NET 8 SDK** (v8.0.x or later): [Download .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- **PostgreSQL 16** (or PostgreSQL 14+): [Download PostgreSQL](https://www.postgresql.org/download/)
- **Python 3.10+**: [Download Python](https://www.python.org/downloads/)
- **EF Core Tools**: Install globally by running:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

---

## Installation & Running Guide

### 1. Clone the Repository
```bash
git clone https://github.com/ken050621/FoodCourtAI.git
cd FoodCourtAI
```

### 2. Configure Database & User Secrets
Create the database in PostgreSQL:
```bash
psql -U postgres -c "CREATE DATABASE \"FoodCourtDB\";"
```

Configure your local database connection string securely using .NET User Secrets (replace `<YOUR_POSTGRES_PASSWORD>` with your password):
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=FoodCourtDB;Username=postgres;Password=<YOUR_POSTGRES_PASSWORD>" --project src/FoodCourt.WebAPI
```

Configure the cryptographic secret key required for HMAC order tracking token generation (must be 64 hexadecimal characters representing 32 random bytes):
```bash
dotnet user-secrets set "OrderSecurity:TrackingSecret" "<YOUR_64_HEX_CHARACTERS_32_BYTES_SECRET>" --project src/FoodCourt.WebAPI
```
> [!TIP]
> You can quickly generate a secure 64-hexadecimal key with Python:
> ```bash
> python -c "import secrets; print(secrets.token_hex(32))"
> ```

*(Optional: Configure ToyyibPay Sandbox credentials if testing online payments)*:
```bash
dotnet user-secrets set "ToyyibPay:SecretKey" "<YOUR_TOYYIBPAY_SECRET_KEY>" --project src/FoodCourt.WebAPI
dotnet user-secrets set "ToyyibPay:CategoryCode" "<YOUR_TOYYIBPAY_CATEGORY_CODE>" --project src/FoodCourt.WebAPI
```

### 3. Database Setup & Restoration

Choose one of two restoration methods:

#### Method A: EF Core Migrations & Demonstration Seed (Standard)
Build database tables via EF Core migrations and apply seed demonstration data:
```bash
dotnet ef database update --project src/FoodCourt.WebAPI
psql -U postgres -d FoodCourtDB -f scripts/database/seed-demo.sql
```
*(On Windows PowerShell: `Get-Content scripts\database\seed-demo.sql | psql -U postgres -d FoodCourtDB`)*

#### Method B: Complete Sample Database Restore (Recommended for Full Evaluation)
Restores the comprehensive 50-item realistic dataset with 10 stalls, 103 sample orders, and AI rules from `sample-data/`:
```bash
psql -U postgres -d FoodCourtDB -f sample-data/FoodCourtDB.sql
```
*(Note: Binary database dumps such as `*.dump` are excluded from Git to prevent repository bloat; `sample-data/FoodCourtDB.sql` provides the complete, human-readable SQL restore script).*

### 4. Set Up Python Apriori ML Environment
Install the required packages for the recommendation engine:
```bash
pip install -r scripts/AprioriEngine/requirements.txt
```

Set your database password in `scripts/AprioriEngine/.env`:
```ini
DB_PASSWORD=<YOUR_POSTGRES_PASSWORD>
```

Train and generate association rules from the database transactions:
```bash
python scripts/AprioriEngine/generate_rules.py
```
*(Note: You can also trigger model retraining at any time via the Admin Portal at `http://localhost:5000/admin/ai.html`)*

### 5. Build & Run the Web Application
From the repository root:
```bash
dotnet build src/FoodCourt.WebAPI
dotnet run --project src/FoodCourt.WebAPI --urls "http://localhost:5000"
```

### 6. Access the Application
Open your web browser and navigate to:  
**http://localhost:5000**

---

## Default Demo Credentials

All seeded demonstration accounts use the common password: `demo`

### Method A Seed Accounts (`scripts/database/seed-demo.sql`):
| Role | Username | Password | Purpose & Notes |
| :--- | :--- | :--- | :--- |
| **System Admin** | `admin` | `demo` | Full access to portal, vendors, menu management, AI retraining, and reports |
| **Vendor 1 (Malay)** | `vendor` | `demo` | Pak Ali Nasi Lemak live order Kanban board and menu items |
| **Vendor 2 (Chicken Rice)** | `chickenrice` | `demo` | Ah Keong Chicken Rice live order Kanban board and menu items |
| **Vendor 3 (Western)** | `westernfood` | `demo` | Uncle Bob Western Grill live order Kanban board and menu items |
| **Vendor 4 (Beverages)** | `drinkstall` | `demo` | Kopitiam Beverage & Kopi live order Kanban board and menu items |
| **Customer (Member)** | `alex` | `demo` | Member ordering flow with 10% discount and past order history (`sarah`, `michael` also seeded) |
| **Customer (Guest)** | *(None)* | *(None)* | Anonymous QR dining-in ordering at Table 1 (`?table=Table%201`) or Takeaway |

### Method B Dataset Accounts (`sample-data/FoodCourtDB.sql`):
| Role | Usernames | Password | Purpose & Notes |
| :--- | :--- | :--- | :--- |
| **System Admin** | `admin` | `demo` | Full executive management, reporting, and AI oversight |
| **Vendors (10 Stalls)** | `vendor1` to `vendor10` | `demo` | Dedicated stall credentials for all 10 food court stalls |
| **Customers (8 Members)** | `customer1` to `customer8` | `demo` | Member accounts (`customer1@example.com` to `customer8@example.com`) |

> [!TIP]
> For the complete multi-stall credential list and presentation evaluation notes prepared for academic grading, refer to [sample-data/DEMO_ACCOUNTS.txt](sample-data/DEMO_ACCOUNTS.txt) and the [Demonstration Guide](docs/DEMO_GUIDE.md).

---

## Documentation & Detailed Guides

- [Database Setup & Troubleshooting Guide](docs/DATABASE_SETUP.md) &mdash; Detailed PostgreSQL setup, migrations, User Secrets guide, and common error fixes.
- [Demonstration & Evaluation Guide](docs/DEMO_GUIDE.md) &mdash; Step-by-step walkthroughs to demonstrate table QR ordering, cart customizations, stock safeguards, ToyyibPay payments, and AI model training for project defense.
- [Sample Data & Presentation Setup](sample-data/README_SAMPLE_DATA.md) &mdash; Overview of the portable sample dataset, database restore methods, and evaluator login guide.

---

*FoodCourtAI &mdash; Final Year Project (FYP)*
