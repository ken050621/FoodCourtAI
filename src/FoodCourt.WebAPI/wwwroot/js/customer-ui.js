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
            
            const notesField = document.getElementById('itemModalNotes');
            const charCounter = document.getElementById('notesCharCounter');
            if (notesField && charCounter) {
                notesField.addEventListener('input', () => {
                    charCounter.textContent = `${notesField.value.length} / 250`;
                });
            }
            
            document.getElementById('itemModalQtyMinus').addEventListener('click', () => {
                if (currentSelectedQty > 1) {
                    currentSelectedQty--;
                    updateModalDisplay();
                }
            });
            document.getElementById('itemModalQtyPlus').addEventListener('click', () => {
                  if (currentSelectedItem && typeof currentSelectedItem.stock === 'number') {
                      if (currentSelectedQty < currentSelectedItem.stock) {
                          currentSelectedQty++;
                      }
                  } else {
                      currentSelectedQty++;
                  }
                  updateModalDisplay();
              });
            
            document.getElementById('btnModalAddToCart').addEventListener('click', () => {
                if (currentSelectedItem) {
                    let textNotes = document.getElementById('itemModalNotes').value.trim();
                    
                    let selectedMods = [];
                    document.querySelectorAll('.modifier-radio:checked').forEach(radio => {
                        selectedMods.push(`${radio.getAttribute('data-section')}: ${radio.value}`);
                    });
                    
                    let customizationsStr = selectedMods.length > 0 ? selectedMods.join(', ') : '';
                    
                    let finalTitleSuffix = [];
                    if(customizationsStr) finalTitleSuffix.push(customizationsStr);
                    if(textNotes) finalTitleSuffix.push(textNotes);

                    let cartItem = { ...currentSelectedItem };
                    if (finalTitleSuffix.length > 0) {
                        cartItem.name = cartItem.name + ` (${finalTitleSuffix.join(' | ')})`;
                    }
                    
                    cartItem.notes = textNotes;
                    cartItem.customizations = customizationsStr;
                    
                    const cartBefore = CustomerApi.getCart();
                    
                    // Bulletproof matching (Number coercion + alternative fields)
                    const currentInCart = cartBefore.filter(i => String(i.id) === String(currentSelectedItem.id)).reduce((sum, i) => sum + (Number(i.qty) || 0), 0);
                    
                    const rawStock = Number(currentSelectedItem.stock);
                    const stock = isNaN(rawStock) ? 0 : rawStock;
                    const remaining = Math.max(0, stock - currentInCart);
                    const reqQty = Number(currentSelectedQty) || 0;
                    
                    if (reqQty <= 0) return;

                    let itemsToAdd = reqQty;
                    let showWarning = false;
                    let warningMsg = '';
                    
                    if (currentInCart >= stock) {
                        itemsToAdd = 0;
                        showWarning = true;
                        warningMsg = `You already have the maximum available quantity (${stock}) in your cart.`;
                    } else if (reqQty > remaining) {
                        itemsToAdd = 0;
                        showWarning = true;
                        warningMsg = `Only ${remaining} more can be added. Please reduce the quantity to ${remaining}.`;
                    }

                    if (itemsToAdd > 0) {
                        for (let i = 0; i < itemsToAdd; i++) {
                            CustomerApi.addToCart(cartItem);
                        }
                        updateCartBadge();
                    }
                    
                    if (showWarning) {
                        try {
                            let container = document.getElementById('toast-container');
                            if (!container) {
                                container = document.createElement('div');
                                container.id = 'toast-container';
                                container.className = 'position-fixed bottom-0 end-0 p-3';
                                container.style.zIndex = '1100';
                                document.body.appendChild(container);
                            }
                            
                            const toastHtml = `
                                <div class="toast align-items-center text-bg-danger border-0 show" role="alert">
                                    <div class="d-flex">
                                        <div class="toast-body fw-bold">${warningMsg}</div>
                                        <button type="button" class="btn-close btn-close-white me-2 m-auto" onclick="this.parentElement.parentElement.remove()"></button>
                                    </div>
                                </div>
                            `;
                            const temp = document.createElement('div');
                            temp.innerHTML = toastHtml;
                            const toastEl = temp.firstElementChild;
                            container.appendChild(toastEl);
                            setTimeout(() => { if (toastEl && toastEl.parentElement) toastEl.remove(); }, 3000);
                        } catch (e) {
                            console.error("Toast error", e);
                        }
                        return; // CRITICAL: Stop execution here
                    }
                    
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
            const btnPlus = document.getElementById('itemModalQtyPlus');
            const btnMinus = document.getElementById('itemModalQtyMinus');
            const btnAdd = document.getElementById('btnModalAddToCart');
            const stockWarning = document.getElementById('stockWarning');
            
            if (currentSelectedItem && typeof currentSelectedItem.stock === 'number') {
                if (currentSelectedQty > currentSelectedItem.stock) {
                    currentSelectedQty = currentSelectedItem.stock;
                }
                
                const existingCart = CustomerApi.getCart();
                const currentInCart = existingCart.filter(i => String(i.id) === String(currentSelectedItem.id)).reduce((sum, i) => sum + (Number(i.qty) || 0), 0);
                const maxAddable = Math.max(0, currentSelectedItem.stock - currentInCart);
                const availableToAdd = currentSelectedItem.stock - currentInCart - currentSelectedQty;

                if (stockWarning) {
                    if (currentSelectedItem.stock === 0) {
                        stockWarning.textContent = `Out of stock`;
                        stockWarning.className = 'text-danger small fw-bold me-3';
                    } else if (availableToAdd <= 0) {
                        stockWarning.textContent = `0 available to add`;
                        stockWarning.className = 'text-danger small fw-bold me-3';
                    } else {
                        stockWarning.textContent = `${availableToAdd} available to add`;
                        stockWarning.className = 'text-muted small fw-bold me-3';
                    }
                    stockWarning.classList.remove('d-none');
                }
                
                btnPlus.disabled = currentSelectedQty >= currentSelectedItem.stock;
            } else {
                if (btnPlus) btnPlus.disabled = false;
            }

            document.getElementById('itemModalQty').textContent = currentSelectedQty;
            
            if (btnMinus) btnMinus.disabled = currentSelectedQty <= 1;
            
            if (currentSelectedItem && typeof currentSelectedItem.stock === 'number') {
                const existingCart = CustomerApi.getCart();
                const currentInCart = existingCart.filter(i => String(i.id) === String(currentSelectedItem.id)).reduce((sum, i) => sum + (Number(i.qty) || 0), 0);
                const maxAddable = Math.max(0, currentSelectedItem.stock - currentInCart);
                
                if (currentSelectedItem.stock === 0) {
                    if (btnAdd) btnAdd.disabled = true;
                } else {
                    if (btnAdd) btnAdd.disabled = currentSelectedQty <= 0;
                }
            } else {
                if (btnAdd) btnAdd.disabled = currentSelectedQty <= 0;
            }
            
            const total = (currentSelectedItem.price * currentSelectedQty).toFixed(2);
            document.getElementById('itemModalTotal').textContent = `RM ${total}`;
        };

        const openItemModal = (id) => {
            console.log("openItemModal called with id: " + id);
            currentSelectedItem = allFoodItems.find(i => i.id === id);
            if (!currentSelectedItem) { console.log("currentSelectedItem not found"); return; }
            console.log("currentSelectedItem found: " + currentSelectedItem.name);
            
            currentSelectedQty = 1;
            if (typeof currentSelectedItem.stock === 'number' && currentSelectedItem.stock === 0) {
                currentSelectedQty = 0;
            }
            document.getElementById('itemModalName').textContent = currentSelectedItem.name;
            document.getElementById('itemModalDesc').textContent = currentSelectedItem.description || '';
            document.getElementById('itemModalPrice').textContent = `RM ${currentSelectedItem.price.toFixed(2)}`;
            
            const imgContainer = document.getElementById('itemModalImageContainer');
            const imgElement = document.getElementById('itemModalImage');
            if (currentSelectedItem.img) {
                imgElement.src = currentSelectedItem.img;
                imgContainer.classList.remove('d-none');
            } else {
                imgElement.src = '';
                imgContainer.classList.add('d-none');
            }

            const notesField = document.getElementById('itemModalNotes');
            
            if (notesField) {
                notesField.value = '';
                notesField.placeholder = "Add any additional requests or instructions...";
                const charCounter = document.getElementById('notesCharCounter');
                if (charCounter) charCounter.textContent = '0 / 250';
            }
            
            const modContainer = document.getElementById('modifiersContainer');
            if (modContainer) {
                modContainer.innerHTML = '';
                if (currentSelectedItem.modifiers && currentSelectedItem.modifiers.length > 0) {
                    modContainer.innerHTML = `<label class="form-label text-muted small fw-bold mb-3">Customizations (Quick Requests)</label>`;
                    
                    currentSelectedItem.modifiers.forEach((mod, sIdx) => {
                        let optionsHtml = '';
                        mod.options.forEach((opt, oIdx) => {
                            optionsHtml += `
                                <div class="form-check">
                                    <input class="form-check-input modifier-radio" type="radio" name="mod_${sIdx}" id="mod_${sIdx}_${oIdx}" value="${opt.name}" data-section="${mod.name}">
                                    <label class="form-check-label" for="mod_${sIdx}_${oIdx}">${opt.name}</label>
                                </div>
                            `;
                        });
                        
                        modContainer.innerHTML += `
                            <div>
                                <label class="form-label text-dark small fw-bold mb-2">${mod.name}</label>
                                <div class="d-flex flex-wrap gap-3">
                                    ${optionsHtml}
                                </div>
                            </div>
                        `;
                    });
                }
            }

            updateModalDisplay();
            console.log("About to call show()");
            itemModalInstance.show();
            console.log("show() called");
        };

        const renderUnifiedMenu = (vendorsData, searchQuery = '') => {
            let finalHtml = '';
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
                finalHtml += `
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
                finalHtml += menuHtml;
            });
            
            if (!hasResults) {
                finalHtml = '<div class="text-center text-muted py-5">No matching food or vendors found.</div>';
            }
            if (unifiedMenuContainer.innerHTML !== finalHtml) {
                unifiedMenuContainer.innerHTML = finalHtml;
            }
        };

        // Attach modal opener to window so inline onclick works
        window.openItemModal = openItemModal;

        // Fetch data
        const loadMenuData = async () => {
            const vendorsList = await CustomerApi.getVendors();
            let newData = [];
            let newAllItems = [];
            for (let v of vendorsList) {
                const menu = await CustomerApi.getMenu(v.id);
                newData.push({ ...v, menu: menu });
                newAllItems = newAllItems.concat(menu);
            }
            fullData = newData;
            allFoodItems = newAllItems;
            
            if (currentSelectedItem) {
                const freshItem = allFoodItems.find(i => Number(i.id) === Number(currentSelectedItem.id));
                if (freshItem) {
                    currentSelectedItem.stock = freshItem.stock;
                    currentSelectedItem.isAvailable = freshItem.isAvailable;
                }
            }
            
            const searchVal = searchInput ? searchInput.value : '';
            renderUnifiedMenu(fullData, searchVal);
        };

        let fullData = [];
        
        // Initial setup
        const searchInput = document.getElementById("globalSearchInput");
        if (searchInput) {
            searchInput.addEventListener("input", (e) => {
                renderUnifiedMenu(fullData, e.target.value);
            });
        }
        
        await loadMenuData();
        setInterval(loadMenuData, 2000);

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
                    if (!allFoodItems.find(i => Number(i.id) === Number(item.id))) {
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
        let currentUser = null;
        try { CustomerApi.getMe().then(u => currentUser = u); } catch(e) {}
        
        const renderCart = async () => {
            if (!currentUser) {
                try { currentUser = await CustomerApi.getMe(); } catch(e) {}
            }
            const cart = CustomerApi.getCart();
            cartContainer.innerHTML = '';
            
            if (cart.length === 0) {
                cartContainer.innerHTML = '<div class="text-center p-5 text-muted"><i class="bi bi-cart-x fs-1"></i><p class="mt-2">Your cart is empty</p></div>';
                document.getElementById("cartSummary").style.display = 'none';
                return;
            }

            cart.forEach(item => {
                let extraHtml = "";
                if (item.customizations) {
                    extraHtml += `<div class="small text-muted fst-italic">Customizations: ${item.customizations}</div>`;
                }
                if (item.notes) {
                    extraHtml += `<div class="small text-muted fst-italic">Notes: ${item.notes}</div>`;
                }
                
                if (typeof item.stock === 'number') {
                    const combinedQty = cart.filter(i => Number(i.id) === Number(item.id)).reduce((sum, i) => sum + i.qty, 0);
                    const remainingStock = item.stock - combinedQty;
                    if (remainingStock > 0) {
                        extraHtml += `<div class="small text-muted mt-1">${remainingStock} available</div>`;
                    }
                    // If remainingStock <= 0, do nothing. Display the item normally in cart.
                }
                
                const dataId = item.cartItemId ? item.cartItemId : String(item.id);
                
                cartContainer.innerHTML += `
                    <div class="cart-item flex-column align-items-stretch">
                        <div class="d-flex justify-content-between align-items-start mb-2">
                            <div>
                                <div class="fw-bold text-dark">${item.name}</div>
                                <div class="text-accent fw-bold">RM ${item.price.toFixed(2)}</div>
                                ${extraHtml}
                            </div>
                            <div class="qty-controls shrink-0">
                                <button class="qty-btn btn-minus" data-id="${dataId}">-</button>
                                <span class="fw-bold px-2">${item.qty}</span>
                                <button class="qty-btn btn-plus" data-id="${dataId}">+</button>
                            </div>
                        </div>
                    </div>
                `;
            });
            
            document.getElementById("cartSummary").style.display = 'block';
            
            const subtotal = CustomerApi.getCartTotal();
            const elSubtotalRow = document.getElementById("cartSubtotalRow");
            const elSubtotal = document.getElementById("cartSubtotal");
            const elDiscountRow = document.getElementById("cartDiscountRow");
            const elDiscount = document.getElementById("cartDiscount");
            const elTotal = document.getElementById("cartTotal");
            
            if (currentUser && currentUser.role === 'Customer') {
                const discount = subtotal * 0.10;
                const finalTotal = subtotal - discount;
                
                if(elSubtotalRow) { elSubtotalRow.classList.remove('d-none'); elSubtotalRow.style.setProperty('display', 'flex', 'important'); }
                if(elSubtotal) elSubtotal.textContent = "RM " + subtotal.toFixed(2);
                if(elDiscountRow) { elDiscountRow.classList.remove('d-none'); elDiscountRow.style.setProperty('display', 'flex', 'important'); }
                if(elDiscount) elDiscount.textContent = "-RM " + discount.toFixed(2);
                
                if(elTotal) elTotal.textContent = "RM " + finalTotal.toFixed(2);
            } else {
                if(elSubtotalRow) { elSubtotalRow.classList.add('d-none'); elSubtotalRow.style.display = 'none'; }
                if(elDiscountRow) { elDiscountRow.classList.add('d-none'); elDiscountRow.style.display = 'none'; }
                if(elTotal) elTotal.textContent = "RM " + subtotal.toFixed(2);
            }
        };
        
        renderCart();

        cartContainer.addEventListener('click', (e) => {
            if (e.target.classList.contains('btn-minus')) {
                let idAttr = e.target.getAttribute('data-id');
                CustomerApi.updateCartQty(idAttr, -1);
                renderCart(); updateCartBadge();
            }
            if (e.target.classList.contains('btn-plus')) {
                let idAttr = e.target.getAttribute('data-id');
                let success = CustomerApi.updateCartQty(idAttr, 1);
                if (success === false) {
                    let container = document.getElementById('toast-container');
                    if (!container) {
                        container = document.createElement('div');
                        container.id = 'toast-container';
                        container.className = 'position-fixed bottom-0 end-0 p-3';
                        container.style.zIndex = '1100';
                        document.body.appendChild(container);
                    }
                    const toastHtml = `
                        <div class="toast align-items-center text-bg-danger border-0 show" role="alert">
                            <div class="d-flex">
                                <div class="toast-body fw-bold">No more stock available.</div>
                                <button type="button" class="btn-close btn-close-white me-2 m-auto" onclick="this.parentElement.parentElement.remove()"></button>
                            </div>
                        </div>
                    `;
                    const temp = document.createElement('div');
                    temp.innerHTML = toastHtml;
                    const toastEl = temp.firstElementChild;
                    container.appendChild(toastEl);
                    setTimeout(() => { if (toastEl.parentElement) toastEl.remove(); }, 3000);
                }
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

        let currentUser = null;
        try { currentUser = await CustomerApi.getMe(); } catch(e) {}
        
        const subtotal = CustomerApi.getCartTotal();
        const elSubtotalRow = document.getElementById("checkoutSubtotalRow");
        const elSubtotal = document.getElementById("checkoutSubtotal");
        const elDiscountRow = document.getElementById("checkoutDiscountRow");
        const elDiscount = document.getElementById("checkoutDiscount");
        const elTotal = document.getElementById("checkoutTotal");
        
        if (currentUser && currentUser.role === 'Customer') {
            const discount = subtotal * 0.10;
            const finalTotal = subtotal - discount;
            
            if(elSubtotalRow) { elSubtotalRow.classList.remove('d-none'); elSubtotalRow.style.setProperty('display', 'flex', 'important'); }
            if(elSubtotal) elSubtotal.textContent = "RM " + subtotal.toFixed(2);
            if(elDiscountRow) { elDiscountRow.classList.remove('d-none'); elDiscountRow.style.setProperty('display', 'flex', 'important'); }
            if(elDiscount) elDiscount.textContent = "-RM " + discount.toFixed(2);
            
            if(elTotal) elTotal.textContent = "RM " + finalTotal.toFixed(2);
        } else {
            if(elTotal) elTotal.textContent = "RM " + subtotal.toFixed(2);
        }
        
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
        let lastTrackerJson = "";
        let trackingCurrentUser = null;
        try { trackingCurrentUser = await CustomerApi.getMe(); } catch(e) {}
        
        const updateTracker = async () => {
            
            if (!trackingCurrentUser) {
                try { trackingCurrentUser = await CustomerApi.getMe(); } catch(e) {}
            }
            const activeOrderIds = CustomerApi.getActiveOrders();
            if (!activeOrderIds || activeOrderIds.length === 0) {
                trackingInfo.innerHTML = '<div class="text-center py-5 text-muted"><i class="bi bi-receipt fs-1 mb-3 d-block"></i><h4>No active orders</h4><p>Place an order to start tracking.</p></div>';
                lastTrackerJson = "";
                return;
            }

            const orders = [];
            for (let id of activeOrderIds) {
                try {
                    const res = await fetch(`/api/order/${id}`);
                    if (res.ok) {
                        orders.push(await res.json());
                    }
                } catch(e) {}
            }

            if (orders.length === 0) {
                trackingInfo.innerHTML = '<div class="text-center py-5 text-muted"><i class="bi bi-receipt fs-1 mb-3 d-block"></i><h4>No active orders found</h4></div>';
                lastTrackerJson = "";
                return;
            }
            
            // Sort orders descending by createdAt
            orders.sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt));

            const currentJson = JSON.stringify(orders);
            if (currentJson === lastTrackerJson) return; // Prevent flicker
            lastTrackerJson = currentJson;

            trackingInfo.innerHTML = ''; // Clear once before rendering all

            orders.forEach(order => {
                let computedStatus = "Pending";
                if (order.vendorOrders && order.vendorOrders.length > 0) {
                    if (order.vendorOrders.some(vo => vo.status === "Pending")) {
                        computedStatus = "Pending";
                    } else if (order.vendorOrders.some(vo => vo.status === "Preparing")) {
                        computedStatus = "Preparing";
                    } else if (order.vendorOrders.some(vo => vo.status === "Ready")) {
                        computedStatus = "Ready";
                    } else if (order.vendorOrders.every(vo => vo.status === "Completed")) {
                        computedStatus = "Completed";
                    }
                }

                let pct = 10;
                let msg = "Order placed, waiting for vendor.";
                let overallColor = "bg-primary";
                
                if (order.vendorOrders && order.vendorOrders.length > 1) {
                    const hasPending = order.vendorOrders.some(vo => vo.status === "Pending");
                    const hasReadyOrCompleted = order.vendorOrders.some(vo => vo.status === "Ready" || vo.status === "Completed");
                    if (hasPending && hasReadyOrCompleted) {
                        msg = "Waiting for remaining vendors.";
                    }
                }
                
                if (computedStatus === "Preparing") { 
                    pct = 50; 
                    msg = "Vendor is preparing your food.";
                    overallColor = "bg-warning text-dark";
                } else if (computedStatus === "Ready") { 
                    pct = 100; 
                    msg = "Food is ready for pickup!"; 
                    overallColor = "bg-success";
                } else if (computedStatus === "Completed") {
                    pct = 100;
                    msg = "Completed / Handed Over";
                    overallColor = "bg-secondary";
                }
                
                let dateStr = new Date(order.createdAt).toLocaleString();

                let vendorsHtml = order.vendorOrders.map(vo => {
                    let itemsHtml = vo.items.map(item => {
                        let extraHtml = '';
                        if (item.customizations) {
                            extraHtml += `<div class="text-muted fst-italic" style="font-size: 0.75rem;">Customizations: ${item.customizations}</div>`;
                        }
                        if (item.notes) {
                            extraHtml += `<div class="text-muted fst-italic" style="font-size: 0.75rem;">Notes: ${item.notes}</div>`;
                        }
                        return `
                        <div class="mb-2">
                            <div class="d-flex justify-content-between small">
                                <span>${item.qty}x ${item.name}</span>
                                <span>RM ${item.subtotal.toFixed(2)}</span>
                            </div>
                            <div class="text-muted" style="font-size: 0.75rem;">(RM ${item.price.toFixed(2)} each)</div>
                            ${extraHtml}
                        </div>
                    `}).join('');
                    
                    let vStatusBadge = 'bg-primary';
                    let vPct = 10;
                    let vColor = 'bg-primary';
                    
                    if (vo.status === 'Preparing') {
                        vStatusBadge = 'bg-warning text-dark';
                        vPct = 50;
                        vColor = 'bg-warning';
                    }
                    if (vo.status === 'Ready') {
                        vStatusBadge = 'bg-success';
                        vPct = 100;
                        vColor = 'bg-success';
                    }
                    if (vo.status === 'Completed') {
                        vStatusBadge = 'bg-secondary';
                        vPct = 100;
                        vColor = 'bg-secondary';
                    }

                    return `
                        <div class="border rounded p-3 mb-3 bg-light">
                            <div class="d-flex justify-content-between align-items-center mb-2">
                                <h6 class="mb-0 fw-bold">${vo.vendorName}</h6>
                                <span class="badge ${vStatusBadge}">${vo.status}</span>
                            </div>
                            <div class="progress mb-3" style="height: 5px;">
                                <div class="progress-bar ${vColor} ${vPct<100?'progress-bar-animated progress-bar-striped':''}" role="progressbar" style="width: ${vPct}%"></div>
                            </div>
                            ${itemsHtml}
                        </div>
                    `;
                }).join('');

                let totalHtml = '';
                if (trackingCurrentUser && trackingCurrentUser.role === 'Customer') {
                    let rawSubtotal = 0;
                    if (order.vendorOrders) {
                        order.vendorOrders.forEach(vo => {
                            if (vo.items) vo.items.forEach(item => {
                                rawSubtotal += (item.price * item.qty);
                            });
                        });
                    }
                    const discount = rawSubtotal - order.total;
                    totalHtml = `
                        <div class="d-flex justify-content-between align-items-center mt-4 pt-3 border-top">
                            <span class="text-muted">Subtotal</span>
                            <span class="fw-bold">RM ${rawSubtotal.toFixed(2)}</span>
                        </div>
                        <div class="d-flex justify-content-between align-items-center mt-2 text-success">
                            <span>Member Discount (10%)</span>
                            <span>-RM ${discount.toFixed(2)}</span>
                        </div>
                        <div class="d-flex justify-content-between align-items-center mt-2 pt-2 border-top">
                            <span class="fw-bold">Total Amount</span>
                            <span class="fs-4 fw-bold text-accent">RM ${order.total.toFixed(2)}</span>
                        </div>
                    `;
                } else {
                    totalHtml = `
                        <div class="d-flex justify-content-between align-items-center mt-4 pt-3 border-top">
                            <span class="fw-bold">Total Amount</span>
                            <span class="fs-4 fw-bold text-accent">RM ${order.total.toFixed(2)}</span>
                        </div>
                    `;
                }

                const orderCard = document.createElement('div');
                orderCard.className = 'order-tracker-card mb-5 border-bottom pb-4';
                orderCard.innerHTML = `
                    <div class="text-center mb-4">
                        <h1 class="display-4 fw-bold text-dark">#${order.id}</h1>
                        <p class="text-muted mb-1">Table ${order.table}</p>
                        <p class="text-muted small">${dateStr}</p>
                        <h4 class="mt-3 text-accent">${msg}</h4>
                    </div>
                    
                    <div class="progress mb-4" style="height: 8px;">
                        <div class="progress-bar ${overallColor} ${pct<100?'progress-bar-animated progress-bar-striped':''}" role="progressbar" style="width: ${pct}%"></div>
                    </div>

                    <div class="card border-0 shadow-sm mb-4">
                        <div class="card-body p-4">
                            <h5 class="fw-bold mb-4 border-bottom pb-2">Order Status by Vendor</h5>
                            ${vendorsHtml}
                            
                            ${totalHtml}
                        </div>
                    </div>

                    <div class="text-center mt-4">
                        <button class="btn btn-outline-secondary w-100 py-3 rounded-3 btnDismissOrder" data-id="${order.id}">
                            Dismiss Order #${order.id}
                        </button>
                    </div>
                `;
                trackingInfo.appendChild(orderCard);
            });

            document.querySelectorAll('.btnDismissOrder').forEach(btn => {
                btn.addEventListener('click', (e) => {
                    const idToRemove = parseInt(e.target.getAttribute('data-id'));
                    let active = CustomerApi.getActiveOrders();
                    active = active.filter(id => id !== idToRemove);
                    localStorage.setItem("mock_customer_order_ids", JSON.stringify(active));
                    
                    if(localStorage.getItem("mock_active_order_id") == idToRemove) {
                        localStorage.removeItem("mock_active_order_id");
                    }
                    
                    lastTrackerJson = ""; // Force refresh
                    updateTracker();
                });
            });
        };

        updateTracker();
        
        // Poll for updates (real backend polling)
        if(document.getElementById("liveTrackingActive")) {
            setInterval(updateTracker, 2000);
        }
    }
});
