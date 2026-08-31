// customer-ui.js
// Handles DOM manipulation and UI rendering for the Customer Prototype.

document.addEventListener("DOMContentLoaded", async function() {
    
    // QR Code / Table Scanned Logic
    const urlParams = new URLSearchParams(window.location.search);
    const tableParam = urlParams.get('table');
    if (tableParam && tableParam.trim() !== '') {
        // Limit length to prevent storing huge payloads, max 20 chars for a table number
        if (tableParam.length <= 20) {
            localStorage.setItem('scanned_table', tableParam.trim());
        }
    }

    // Update Cart Badge globally
    const updateCartBadge = () => {
        const cart = CustomerApi.getCart();
        const count = cart.reduce((sum, item) => sum + item.qty, 0);
        document.querySelectorAll('.cart-badge').forEach(badge => {
            badge.textContent = count;
            badge.style.display = count > 0 ? 'inline-block' : 'none';
        });
    };
    updateCartBadge();

    // ---------------------------------------------------------
    // PAGE: HOME
    // ---------------------------------------------------------
    const vendorList = document.getElementById("vendorList");
    if (vendorList) {
        const vendors = await CustomerApi.getVendors();
        vendorList.innerHTML = '';
        vendors.forEach(v => {
            vendorList.innerHTML += `
                <div class="col-12 col-md-6">
                    <a href="/customer/menu.html?id=${v.id}" class="text-decoration-none">
                        <div class="vendor-card p-3 d-flex justify-content-between align-items-center">
                            <div>
                                <h5 class="mb-1 text-dark fw-bold">${v.name}</h5>
                                <span class="badge bg-light text-dark border">${v.category}</span>
                            </div>
                            <div class="text-accent fw-bold"><i class="bi bi-star-fill text-warning"></i> ${v.rating}</div>
                        </div>
                    </a>
                </div>
            `;
        });
    }

    // ---------------------------------------------------------
    // PAGE: MENU
    // ---------------------------------------------------------
    const menuList = document.getElementById("menuList");
    if (menuList) {
        // hardcoding vendor 1 for demo
        const vendorId = 1; 
        const menu = await CustomerApi.getMenu(vendorId);
        
        const renderMenu = (items, container) => {
            container.innerHTML = '';
            items.forEach(item => {
                container.innerHTML += `
                    <div class="col-12 col-md-6 col-lg-4">
                        <div class="food-card">
                            <img src="${item.img}" class="food-img" alt="${item.name}">
                            <div class="food-card-body">
                                <div class="d-flex justify-content-between align-items-start mb-2">
                                    <div class="food-title">${item.name}</div>
                                    <div class="food-price">RM${item.price.toFixed(2)}</div>
                                </div>
                                <div class="food-desc">${item.description}</div>
                                <button class="btn btn-app btn-app-outline w-100 btn-add-cart" data-id="${item.id}">
                                    <i class="bi bi-cart-plus"></i> Add
                                </button>
                            </div>
                        </div>
                    </div>
                `;
            });
        };

        renderMenu(menu, menuList);

        // Apriori Recommendations
        const recList = document.getElementById("recommendationList");
        if (recList) {
            const cartItems = CustomerApi.getCart();
            const recs = await CustomerApi.getRecommendations(cartItems, vendorId);
            
            if (recs.length > 0) {
                document.getElementById("recommendationSection").style.display = 'block';
                renderMenu(recs, recList);
            }
        }

        // Attach Add to Cart events
        document.addEventListener('click', (e) => {
            const btn = e.target.closest('.btn-add-cart');
            if (btn) {
                const id = parseInt(btn.getAttribute('data-id'));
                const item = menu.find(m => m.id === id);
                if (item) {
                    CustomerApi.addToCart(item);
                    updateCartBadge();
                    
                    // Button animation
                    const originalHtml = btn.innerHTML;
                    btn.innerHTML = '<i class="bi bi-check2"></i> Added';
                    btn.classList.replace('btn-app-outline', 'btn-app-primary');
                    setTimeout(() => {
                        btn.innerHTML = originalHtml;
                        btn.classList.replace('btn-app-primary', 'btn-app-outline');
                        // Refresh recommendations
                        location.reload(); 
                    }, 500);
                }
            }
        });
    }

    // ---------------------------------------------------------
    // PAGE: CART
    // ---------------------------------------------------------
    const cartContainer = document.getElementById("cartContainer");
    if (cartContainer) {
        const renderCart = () => {
            const cart = CustomerApi.getCart();
            cartContainer.innerHTML = '';
            
            if (cart.length === 0) {
                cartContainer.innerHTML = '<div class="text-center p-5 text-muted"><i class="bi bi-cart-x fs-1"></i><p class="mt-2">Your cart is empty</p></div>';
                document.getElementById("cartSummary").style.display = 'none';
                return;
            }

            cart.forEach(item => {
                cartContainer.innerHTML += `
                    <div class="cart-item">
                        <div>
                            <div class="fw-bold text-dark">${item.name}</div>
                            <div class="text-accent">RM ${item.price.toFixed(2)}</div>
                        </div>
                        <div class="qty-controls">
                            <button class="qty-btn btn-minus" data-id="${item.id}">-</button>
                            <span class="fw-bold px-2">${item.qty}</span>
                            <button class="qty-btn btn-plus" data-id="${item.id}">+</button>
                        </div>
                    </div>
                `;
            });
            
            document.getElementById("cartSummary").style.display = 'block';
            document.getElementById("cartTotal").textContent = "RM " + CustomerApi.getCartTotal().toFixed(2);
        };
        
        renderCart();

        cartContainer.addEventListener('click', (e) => {
            if (e.target.classList.contains('btn-minus')) {
                CustomerApi.updateCartQty(parseInt(e.target.getAttribute('data-id')), -1);
                renderCart(); updateCartBadge();
            }
            if (e.target.classList.contains('btn-plus')) {
                CustomerApi.updateCartQty(parseInt(e.target.getAttribute('data-id')), 1);
                renderCart(); updateCartBadge();
            }
        });
    }

    // ---------------------------------------------------------
    // PAGE: CHECKOUT
    // ---------------------------------------------------------
    const checkoutForm = document.getElementById("checkoutForm");
    if (checkoutForm) {
        const tableNoInput = document.getElementById("tableNo");
        const scannedTable = localStorage.getItem("scanned_table");
        if (scannedTable) {
            tableNoInput.value = scannedTable;
            tableNoInput.readOnly = true;
            tableNoInput.classList.add("bg-light"); // visually indicate it's locked
            
            // Add a small helper text to let them know it's locked
            const helper = tableNoInput.nextElementSibling;
            if(helper) helper.textContent = "Table scanned securely via QR Code.";
        }

        document.getElementById("checkoutTotal").textContent = "RM " + CustomerApi.getCartTotal().toFixed(2);
        
        checkoutForm.addEventListener("submit", async (e) => {
            e.preventDefault();
            const btn = document.getElementById("btnPlaceOrder");
            btn.disabled = true;
            btn.textContent = "Processing...";
            
            const tableNo = document.getElementById("tableNo").value;
            const method = document.getElementById("paymentMethod").value;
            
            const result = await CustomerApi.placeOrder(tableNo, method);
            if (result.paymentUrl) {
                window.location.href = result.paymentUrl;
            } else {
                window.location.href = "/customer/confirmation.html";
            }
        });
    }

    // ---------------------------------------------------------
    // PAGE: CONFIRMATION / TRACKING
    // ---------------------------------------------------------
    const trackingInfo = document.getElementById("trackingInfo");
    if (trackingInfo) {
        const updateTracker = async () => {
            const order = await CustomerApi.pollOrderStatus();
            if (!order) {
                trackingInfo.innerHTML = '<div class="alert alert-warning">No active order found.</div>';
                return;
            }

            // Map status to progress bar
            let pct = 10;
            let msg = "Order placed, waiting for vendor.";
            if (order.status === "Preparing") { pct = 50; msg = "Vendor is preparing your food."; }
            if (order.status === "Ready") { pct = 100; msg = "Food is ready for pickup!"; }

            trackingInfo.innerHTML = `
                <div class="text-center mb-4">
                    <h1 class="display-4 fw-bold text-dark">#${order.id}</h1>
                    <p class="text-muted">Table ${order.table}</p>
                </div>
                
                <h5 class="fw-bold mb-3">Status: <span class="text-accent">${order.status}</span></h5>
                <div class="progress mb-2" style="height: 10px;">
                    <div class="progress-bar bg-accent progress-bar-striped ${pct<100?'progress-bar-animated':''}" role="progressbar" style="width: ${pct}%"></div>
                </div>
                <p class="text-muted small">${msg}</p>

                <hr>
                <div class="d-flex justify-content-between fw-bold mt-3">
                    <span>Total Paid</span>
                    <span class="text-accent">RM ${order.total.toFixed(2)}</span>
                </div>
            `;
        };

        updateTracker();
        
        // Poll for updates (real backend polling)
        if(document.getElementById("liveTrackingActive")) {
            setInterval(updateTracker, 2000);
        }
    }
});
