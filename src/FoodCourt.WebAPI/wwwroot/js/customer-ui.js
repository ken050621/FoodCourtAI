// customer-ui.js
// Handles DOM manipulation and UI rendering for the Customer Prototype.

document.addEventListener("DOMContentLoaded", async function() {
    
    // QR Code / Table Scanned Logic
    const urlParams = new URLSearchParams(window.location.search);
    const tableParam = urlParams.get('table');
    if (tableParam && tableParam.trim() !== '') {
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
    // UNIFIED PAGE: HOME & MENU
    // ---------------------------------------------------------
    const unifiedMenuContainer = document.getElementById("unifiedMenuContainer");
    if (unifiedMenuContainer) {
        
        let allFoodItems = [];
        let itemModalInstance = null;
        let currentSelectedItem = null;
        let currentSelectedQty = 1;

        // Init modal
        const modalEl = document.getElementById('itemModal');
        if (modalEl) {
            itemModalInstance = new bootstrap.Modal(modalEl);
            
            document.getElementById('itemModalQtyMinus').addEventListener('click', () => {
                if (currentSelectedQty > 1) {
                    currentSelectedQty--;
                    updateModalDisplay();
                }
            });
            
            document.getElementById('itemModalQtyPlus').addEventListener('click', () => {
                currentSelectedQty++;
                updateModalDisplay();
            });
            
            document.getElementById('btnModalAddToCart').addEventListener('click', () => {
                if (currentSelectedItem) {
                    let textNotes = document.getElementById('itemModalNotes').value.trim();
                    let quickRequests = Array.from(document.querySelectorAll('.quick-request-cb:checked')).map(cb => cb.value);
                    
                    let combinedNotes = [];
                    if (quickRequests.length > 0) combinedNotes.push(...quickRequests);
                    if (textNotes) combinedNotes.push(textNotes);
                    
                    let finalNote = combinedNotes.join(', ');
                    
                    // Add item multiple times or handle qty efficiently
                    let cartItem = { ...currentSelectedItem };
                    if (finalNote) {
                        cartItem.name = cartItem.name + ` (${finalNote})`;
                    }
                    
                    // Because cart groups by ID, we might need a unique ID if notes differ. 
                    // To keep backend happy (needs real menu ID), we let it group, or we fake an ID for local cart.
                    // But backend API only takes {id, qty}. So notes can't be safely isolated if we change the ID.
                    // Easiest FYP compromise: Keep the real ID, just append the name for UI. 
                    // If they order 2 different notes for the same item, it will merge qty. This is acceptable for the constraint.
                    
                    for (let i = 0; i < currentSelectedQty; i++) {
                        CustomerApi.addToCart(cartItem);
                    }
                    updateCartBadge();
                    
                    const originalHtml = document.getElementById('btnModalAddToCart').innerHTML;
                    document.getElementById('btnModalAddToCart').innerHTML = '<i class="bi bi-check2"></i> Added';
                    
                    setTimeout(() => {
                        itemModalInstance.hide();
                        document.getElementById('btnModalAddToCart').innerHTML = originalHtml;
                    }, 500);
                }
            });
        }

        const updateModalDisplay = () => {
            document.getElementById('itemModalQty').textContent = currentSelectedQty;
            const total = (currentSelectedItem.price * currentSelectedQty).toFixed(2);
            document.getElementById('itemModalTotal').textContent = `RM ${total}`;
        };

        const openItemModal = (id) => {
            currentSelectedItem = allFoodItems.find(i => i.id === id);
            if (!currentSelectedItem) return;
            
            currentSelectedQty = 1;
            document.getElementById('itemModalName').textContent = currentSelectedItem.name;
            document.getElementById('itemModalDesc').textContent = currentSelectedItem.description || '';
            document.getElementById('itemModalPrice').textContent = `RM ${currentSelectedItem.price.toFixed(2)}`;
            const notesField = document.getElementById('itemModalNotes');
            
            const cat = (currentSelectedItem.category || '').toLowerCase();
            const name = (currentSelectedItem.name || '').toLowerCase();
            const isDrink = cat.includes('drink') || cat.includes('beverage');
            const isDessert = cat.includes('dessert') || cat.includes('ice cream');
            const isBurger = cat.includes('burger') || name.includes('burger');
            
            if (notesField) {
                notesField.value = '';
                if (isDrink) {
                    notesField.placeholder = "E.g. Less ice, less sugar...";
                } else if (isDessert) {
                    notesField.placeholder = "E.g. Extra toppings, pack separately...";
                } else if (isBurger) {
                    notesField.placeholder = "E.g. No mayo, extra pickles, extra cheese...";
                } else {
                    notesField.placeholder = "E.g. Separate soup, sauce on side...";
                }
            }
            
            // Clear quick requests
            document.querySelectorAll('.quick-request-cb').forEach(cb => cb.checked = false);
            
            // Toggle food/drink quick request containers based on category
            
            const drinkContainer = document.getElementById('drinkQuickRequests');
            const foodContainer = document.getElementById('foodQuickRequests');
            
            if (drinkContainer && foodContainer) {
                if (isDrink) {
                    drinkContainer.classList.remove('d-none');
                    drinkContainer.classList.add('d-flex');
                    foodContainer.classList.remove('d-flex');
                    foodContainer.classList.add('d-none');
                } else {
                    foodContainer.classList.remove('d-none');
                    foodContainer.classList.add('d-flex');
                    drinkContainer.classList.remove('d-flex');
                    drinkContainer.classList.add('d-none');
                }
            }
            
            if (currentSelectedItem.img) {
                document.getElementById('itemModalImage').src = currentSelectedItem.img;
                document.getElementById('itemModalImageContainer').classList.remove('d-none');
            } else {
                document.getElementById('itemModalImageContainer').classList.add('d-none');
            }
            
            updateModalDisplay();
            itemModalInstance.show();
        };

        const renderUnifiedMenu = (vendorsData, searchQuery = '') => {
            unifiedMenuContainer.innerHTML = '';
            let hasResults = false;
            
            const term = searchQuery.toLowerCase();

            vendorsData.forEach(v => {
                // filter menu items
                const filteredMenu = v.menu.filter(m => 
                    m.name.toLowerCase().includes(term) || 
                    (m.description && m.description.toLowerCase().includes(term)) ||
                    v.name.toLowerCase().includes(term)
                );
                
                if (filteredMenu.length === 0) return;
                hasResults = true;

                // Vendor Header
                unifiedMenuContainer.innerHTML += `
                    <div class="d-flex align-items-center mb-3 mt-4 pt-3 border-top">
                        <h4 class="fw-bold mb-0">${v.name}</h4>
                    </div>
                `;
                
                let menuHtml = '<div class="row g-3">';
                filteredMenu.forEach(item => {
                    const availableClass = item.isAvailable ? '' : 'opacity-50';
                    const onClickAttr = item.isAvailable ? `onclick="window.openItemModal(${item.id})"` : '';
                    const cursorStyle = item.isAvailable ? 'cursor: pointer;' : 'cursor: not-allowed;';
                    
                    menuHtml += `
                        <div class="col-12 col-md-6 col-lg-4">
                            <div class="food-card shadow-sm h-100 ${availableClass}" style="${cursorStyle}" ${onClickAttr}>
                                ${item.img ? `<img src="${item.img}" class="food-img" alt="${item.name}">` : ''}
                                <div class="food-card-body p-3">
                                    <div class="d-flex justify-content-between align-items-start mb-2">
                                        <div class="fw-bold text-dark">${item.name}</div>
                                        <div class="text-accent fw-bold">RM${item.price.toFixed(2)}</div>
                                    </div>
                                    <div class="text-muted small">${item.description || ''}</div>
                                    ${!item.isAvailable ? '<div class="mt-2 badge bg-secondary">Sold Out</div>' : ''}
                                </div>
                            </div>
                        </div>
                    `;
                });
                menuHtml += '</div>';
                unifiedMenuContainer.innerHTML += menuHtml;
            });
            
            if (!hasResults) {
                unifiedMenuContainer.innerHTML = '<div class="text-center text-muted py-5">No matching food or vendors found.</div>';
            }
        };

        // Attach modal opener to window so inline onclick works
        window.openItemModal = openItemModal;

        // Fetch data
        const vendors = await CustomerApi.getVendors();
        let fullData = [];
        
        for (let v of vendors) {
            const menu = await CustomerApi.getMenu(v.id);
            fullData.push({ ...v, menu: menu });
            allFoodItems = allFoodItems.concat(menu);
        }
        
        // Setup Search
        const searchInput = document.getElementById("globalSearchInput");
        if (searchInput) {
            searchInput.addEventListener("input", (e) => {
                renderUnifiedMenu(fullData, e.target.value);
            });
        }

        renderUnifiedMenu(fullData);

        // Recommendations
        const recSection = document.getElementById("recommendationSection");
        const recList = document.getElementById("recommendationList");
        if (recSection && recList) {
            const cartItems = CustomerApi.getCart();
            // Since unified, we just pass null/0 for vendorId to get global recs if the backend allows it, 
            // or default to vendor 1. We will try fetching for vendorId = 0 (global).
            const recs = await CustomerApi.getRecommendations(cartItems, 0) || [];
            if (recs.length > 0) {
                recSection.style.display = 'block';
                let recHtml = '';
                recs.forEach(item => {
                    // Make sure it's cached in allFoodItems so modal works
                    if (!allFoodItems.find(i => i.id === item.id)) {
                        allFoodItems.push(item);
                    }
                    const onClickAttr = item.isAvailable ? `onclick="window.openItemModal(${item.id})"` : '';
                    recHtml += `
                        <div class="col-12 col-md-6">
                            <div class="border rounded p-2 d-flex justify-content-between align-items-center shadow-sm" style="cursor: pointer;" ${onClickAttr}>
                                <div>
                                    <div class="fw-bold small">${item.name}</div>
                                    <div class="text-accent small">RM${item.price.toFixed(2)}</div>
                                </div>
                                <i class="bi bi-plus-circle text-primary"></i>
                            </div>
                        </div>
                    `;
                });
                recList.innerHTML = recHtml;
            }
        }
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
            
            const cartItems = CustomerApi.getCart();
            if (!cartItems || cartItems.length === 0) {
                alert("Your cart is empty! Please add items before checking out.");
                window.location.href = "/customer/home.html";
                return;
            }

            const btn = document.getElementById("btnPlaceOrder");
            const errBox = document.getElementById("checkoutError");
            btn.disabled = true;
            btn.textContent = "Processing...";
            if (errBox) errBox.classList.add("d-none");
            
            const tableNo = document.getElementById("tableNo").value;
            const method = document.getElementById("paymentMethod").value;
            
            try {
                const result = await CustomerApi.placeOrder(tableNo, method);
                if (result.paymentUrl) {
                    window.location.href = result.paymentUrl;
                } else {
                    window.location.href = "/customer/confirmation.html";
                }
            } catch (err) {
                // Restore button so user can retry
                btn.disabled = false;
                btn.textContent = "Place Order";
                // Show error message
                if (errBox) {
                    errBox.textContent = err.message || "Failed to place order. Please try again.";
                    errBox.classList.remove("d-none");
                }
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
                trackingInfo.innerHTML = '<div class="text-center py-5 text-muted"><i class="bi bi-receipt fs-1 mb-3 d-block"></i><h4>No active order</h4><p>Place an order to start tracking.</p></div>';
                return;
            }

            // Map status to progress bar
            let pct = 10;
            let msg = "Order placed, waiting for vendor.";
            if (order.status === "Preparing") { pct = 50; msg = "Vendor is preparing your food."; }
            if (order.status === "Ready") { pct = 100; msg = "Food is ready for pickup!"; }
            
            let dateStr = new Date(order.createdAt).toLocaleString();

            let vendorsHtml = order.vendorOrders.map(vo => {
                let itemsHtml = vo.items.map(item => `
                    <div class="d-flex justify-content-between small">
                        <span>${item.qty}x ${item.name}</span>
                        <span>RM ${item.subtotal.toFixed(2)}</span>
                    </div>
                    <div class="text-muted" style="font-size: 0.75rem;">(RM ${item.price.toFixed(2)} each)</div>
                `).join('');
                
                let vStatusBadge = 'bg-secondary';
                if (vo.status === 'Preparing') vStatusBadge = 'bg-info text-dark';
                if (vo.status === 'Ready') vStatusBadge = 'bg-success';
                
                let vPct = 10;
                if (vo.status === "Preparing") vPct = 50;
                if (vo.status === "Ready") vPct = 100;

                return `
                    <div class="border rounded p-3 mb-3 bg-light">
                        <div class="d-flex justify-content-between align-items-center mb-2">
                            <h6 class="mb-0 fw-bold">${vo.vendorName}</h6>
                            <span class="badge ${vStatusBadge}">${vo.status}</span>
                        </div>
                        <div class="progress mb-3" style="height: 5px;">
                            <div class="progress-bar bg-accent ${vPct<100?'progress-bar-animated progress-bar-striped':''}" role="progressbar" style="width: ${vPct}%"></div>
                        </div>
                        ${itemsHtml}
                    </div>
                `;
            }).join('');

            trackingInfo.innerHTML = `
                <div class="text-center mb-4">
                    <h1 class="display-4 fw-bold text-dark">#${order.id}</h1>
                    <p class="text-muted mb-1">Table ${order.table}</p>
                    <p class="text-muted small">${dateStr}</p>
                </div>
                
                <h5 class="fw-bold mb-3 text-center">Overall Status: <span class="text-accent">${order.status}</span></h5>
                <div class="progress mb-2" style="height: 10px;">
                    <div class="progress-bar bg-accent progress-bar-striped ${pct<100?'progress-bar-animated':''}" role="progressbar" style="width: ${pct}%"></div>
                </div>
                <p class="text-center text-muted small mb-4">${msg}</p>

                <h6 class="fw-bold mb-3">Order Details</h6>
                ${vendorsHtml}

                <hr>
                <div class="d-flex justify-content-between fw-bold mt-3 fs-5 mb-4">
                    <span>Total</span>
                    <span class="text-accent">RM ${order.total.toFixed(2)}</span>
                </div>
                
                <div class="text-center mt-4">
                    <button id="btnDismissOrder" class="btn btn-outline-secondary btn-sm">Start New Order / Clear</button>
                </div>
            `;
            
            const btnDismiss = document.getElementById('btnDismissOrder');
            if (btnDismiss) {
                btnDismiss.addEventListener('click', () => {
                    localStorage.removeItem("mock_active_order_id");
                    updateTracker();
                });
            }
        };

        updateTracker();
        
        // Poll for updates (real backend polling)
        if(document.getElementById("liveTrackingActive")) {
            setInterval(updateTracker, 2000);
        }
    }
});
