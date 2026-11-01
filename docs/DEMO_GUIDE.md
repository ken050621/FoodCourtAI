# FoodCourtAI - Demonstration & Evaluation Guide

This guide provides step-by-step walkthroughs to demonstrate and evaluate every core module of the **FoodCourtAI** system for presentation and grading.

---

## 1. System Access & Demo Credentials

| Role | Portal URL | Username | Password | Purpose |
| :--- | :--- | :--- | :--- | :--- |
| **Central Gateway** | `http://localhost:5000/` | - | - | Unified portal switcher & camera QR scanner |
| **System Admin** | `http://localhost:5000/admin/login.html` | `admin` | `demo` | Vendor management, table QRs, AI training & BI |
| **Vendor 1 (Malay)** | `http://localhost:5000/vendor/login.html` | `vendor` | `demo` | Pak Ali Nasi Lemak live orders & menu |
| **Vendor 2 (Chicken Rice)** | `http://localhost:5000/vendor/login.html` | `chickenrice` | `demo` | Ah Keong Chicken Rice live orders & menu |
| **Vendor 3 (Western)** | `http://localhost:5000/vendor/login.html` | `westernfood` | `demo` | Uncle Bob Western Grill live orders & menu |
| **Vendor 4 (Beverage)** | `http://localhost:5000/vendor/login.html` | `drinkstall` | `demo` | Kopitiam Beverage & Kopi live orders & menu |
| **Customer (Member)** | `http://localhost:5000/customer/login.html` | `alex` | `demo` | Member ordering flow with 10% discount & history |
| **Customer (Guest)** | `http://localhost:5000/customer/home.html` | - | - | Anonymous QR dining-in ordering flow |

---

## 2. Walkthrough 1: Table QR Code Management & Base URL Configuration

### Objective:
Demonstrate automated Base64 QR code generation and the configurable `PublicBaseUrl` feature allowing real mobile phone scans.

1. **Log in as Administrator**:
   - Open `http://localhost:5000/admin/login.html`.
   - Enter `admin` / `demo`.
2. **Navigate to Tables & QR Management**:
   - Click **Tables & QR** (`/admin/tables.html`) on the sidebar.
3. **Inspect the Configured QR Base URL Badge**:
   - Look at the top badge next to the title:
     - Displays `QR Base URL: http://localhost:5000` (or your configured Ngrok tunnel `https://xxxx.ngrok-free.app`).
4. **View & Download a Table QR Code**:
   - Locate **Table 1** in the table list and click **View** under the "QR Code" column.
   - The modal displays the generated Base64 PNG QR code and the exact target URL:
     ```text
     http://localhost:5000/customer/home.html?table=Table%201
     ```
   - Click **Download QR** to save the sticker image locally.
5. **Demonstrate Batch Regeneration ("Regenerate All QR")**:
   - Click the **Regenerate All QR** button in the header.
   - Confirm the prompt. The backend automatically regenerates and updates QR code images for all tables in the database with the current configured public URL.

---

## 3. Walkthrough 2: Customer Ordering, Cart Customization, & AI Cross-Selling

### Objective:
Demonstrate the end-to-end dining-in ordering flow, modifier selections, and dynamic machine-learning cross-selling recommendations.

1. **Access Customer App via Table QR**:
   - Open `http://localhost:5000/customer/home.html?table=Table%201` (simulating scanning Table 1's QR code).
   - Notice the top header indicates: `Dining at: Table 1`.
2. **Add a Food Item (Triggers AI Drink Recommendation Modal)**:
   - Locate **Nasi Lemak Ayam Berempah** and click **Add to Cart**.
   - **AI Cross-Sell Modal Appears**:
     - The frontend calls `POST /api/menuitem/recommend-drink`.
     - The AI engine identifies a high-confidence association and displays a modal:
       > *"Would you like to add Teh Tarik?"*
     - The modal provides drink modifier selectors:
       - **Ice Level**: Select *"Less Ice"*
       - **Sweetness**: Select *"Less Sweet (Kurang Manis)"*
     - Click **Add Recommendation to Cart** (or dismiss).
3. **View Cart (`/customer/cart.html`)**:
   - Click the floating cart button in the bottom right corner.
   - Notice:
     - The items and selected customizations are displayed.
     - **AI Cart Pairing Carousel**: At the top of the cart, the system dynamically analyzes all cart items using `POST /api/menuitem/recommendations` and shows recommended combos with calculated bundle prices and Lift metrics.
4. **Member Discount Demonstration**:
   - Click **Member Login** in the cart banner and log in with `alex` / `demo`.
   - Return to the cart: notice a **10% Member Discount** is automatically calculated and subtracted from the order total.

---

## 4. Walkthrough 3: Real-Time Stock Management & Safeguards

### Objective:
Demonstrate that stock levels prevent overselling, and that out-of-stock items are automatically marked unavailable.

1. **Set Low Stock in Vendor Portal**:
   - Open a separate browser tab / incognito window and log in to `http://localhost:5000/vendor/login.html` with `vendor` / `demo`.
   - Go to **Menu Management** (`/vendor/menu.html`).
   - Locate **Nasi Lemak Ayam Berempah**, click **Edit**, and set **Stock Quantity** to `1`. Click Save.
2. **Attempt to Oversell**:
   - In the Customer Cart, set the quantity of **Nasi Lemak Ayam Berempah** to `2`.
   - Proceed to Checkout (`/customer/checkout.html`) and click **Place Order**.
   - The server rejects the order with an explicit alert:
     > *"Not enough stock for Nasi Lemak Ayam Berempah. Only 1 remaining."*
3. **Verify Automatic Sold-Out State**:
   - Reduce the quantity to `1` and complete the order.
   - Refresh the Vendor menu: stock is now `0`, and `IsAvailable` automatically switches to `false` (displaying a "Sold Out" badge).

---

## 5. Walkthrough 4: Checkout & Payment (Cash vs. ToyyibPay Sandbox)

### Objective:
Demonstrate both cash and online payment workflows, zero-trust payment verification, and automated inventory restoration upon cancellation.

### Scenario A: Cash Payment
1. In checkout (`/customer/checkout.html`), select **Cash at Counter**.
2. Click **Place Order**.
3. The order is committed immediately with `PaymentStatus = "Pending"`.
4. The page redirects to the confirmation and tracking screen (`/customer/confirmation.html`).

### Scenario B: Online Banking / e-Wallet (ToyyibPay Sandbox)
> [!NOTE]
> Requires `ToyyibPay:SecretKey` and `ToyyibPay:CategoryCode` configured in User Secrets. If running without credentials, the system gracefully refuses payment initialization and rolls back the transaction.

1. In checkout, select **Online Banking / e-Wallet (ToyyibPay)**.
2. Click **Proceed to Online Payment**.
3. **Bill Creation**:
   - `OrderController` calls ToyyibPay's `createBill` API with `enableEwallet = "1"`, transaction amount in cents, and table reference.
   - The user is redirected to the official ToyyibPay Sandbox checkout page (`https://dev.toyyibpay.com/<BillCode>`).
4. **Testing Payment Options**:
   - Notice two tabs: **Online Banking** (FPX) and **e-Wallet**.
   - Under Online Banking, select **FPX Test Bank** and complete the sandbox simulation.
5. **Zero-Trust Server Verification**:
   - ToyyibPay redirects the browser back to `/api/payment/return?order_id=...&status_id=1`.
   - The backend **never trusts the browser query string alone**. It queries ToyyibPay's `getBillTransactions` server API directly.
   - Upon confirming `billpaymentStatus = "1"`, the order is marked `PaymentStatus = "Paid"`.
6. **Testing Payment Cancellation & Stock Rollback**:
   - Place a new ToyyibPay order, but on the sandbox page click **Cancel / Batal**.
   - The gateway returns to `/api/payment/return?status_id=3`.
   - The backend verifies unpaid status, sets `PaymentStatus = "Cancelled"`, and executes `RestoreStockAsync` to return reserved items back to inventory!

---

## 6. Walkthrough 5: Vendor Live Order Queue (Kanban Board)

### Objective:
Demonstrate multi-vendor order splitting and real-time status progression.

1. **Log in as Vendor 1 (Pak Ali Nasi Lemak)**:
   - Navigate to **Live Orders** (`/vendor/orders.html`).
2. **Observe Multi-Vendor Decomposition**:
   - Even if a customer ordered items from multiple stalls (e.g. Nasi Lemak from Vendor 1 and Teh Tarik from Vendor 4) in a single checkout, Vendor 1 only sees their sub-order!
3. **Advance Order Status**:
   - Newly placed orders appear in the **Pending** column.
   - Click **Start Preparing** &rarr; card moves to **Preparing**.
   - Click **Mark Ready** &rarr; card moves to **Ready**.
4. **Real-Time Customer Tracking**:
   - On the customer tracking screen (`/customer/tracking.html`), observe the visual step indicator advance from *Received* &rarr; *Preparing* &rarr; *Ready for Collection* in real-time.

---

## 7. Walkthrough 6: AI Engine & Apriori Training

### Objective:
Demonstrate the Python machine learning process analyzing transaction history and extracting association rules.

1. **Log in as Administrator**:
   - Go to **AI Engine Management** (`/admin/ai.html`).
2. **Review Active Association Rules**:
   - Inspect the current rules table:
     - Antecedent item (e.g. *Nasi Lemak Ayam Berempah*)
     - Consequent item (e.g. *Teh Tarik*)
     - Mathematical metrics: **Support**, **Confidence**, and **Lift**.
3. **Execute Live Model Training**:
   - Click the green **Run Training Now** button.
   - A modal opens showing live output from the Python sub-process (`scripts/AprioriEngine/generate_rules.py`):
     ```text
     --- Apriori Rule Generation Engine ---
     Connecting to database FoodCourtDB on 127.0.0.1...
     Valid completed transactions: 6
     Running apriori (min_support=0.05)...
     Generating rules (min_confidence=0.2, lift>=1.0)...
     Rule: [Nasi Lemak Ayam Berempah] -> [Teh Tarik] (Support: 0.3333, Conf: 1.0000, Lift: 2.0000)
     Training completed successfully.
     ```
   - The rule table updates in real-time with the newly trained model weights.

---

## 8. Walkthrough 7: Business Intelligence & Association Analytics

### Objective:
Demonstrate analytical reporting across the multi-vendor food court.

1. **Open Admin Reports (`/admin/reports.html`)**:
   - Review **Daily Transactions**: Total revenue, order count, and payment method split.
   - Review **Monthly Sales Revenue**: Historical trends with date range filtering.
   - Review **Vendor Performance**: Breakdown of sales volume and commission per vendor.
2. **Inspect AI Association Analytics**:
   - Scroll down to the **AI Association Analytics** section.
   - Displays:
     - Top cross-selling product combinations.
     - Correlation strength (Lift &gt; 1.0 indicates true complementary purchasing behavior).
     - Financial impact: Additional revenue generated from AI-driven cross-selling pairs.
