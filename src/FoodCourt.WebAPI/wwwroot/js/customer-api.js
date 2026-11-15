// customer-api-mock.js
// Prototype Mock API for the Customer ordering experience

const CustomerApi = {
    state: {
        // State preserved for any other UI needs, but vendors and menus are now dynamic
    },

    getVendors: async function() {
        const res = await fetch('/api/vendor');
        if (res.ok) {
            return await res.json();
        }
        return [];
    },

    getMenu: async function(vendorId) {
        const res = await fetch(`/api/menuitem/vendor/${vendorId}`);
        if (res.ok) {
            return await res.json();
        }
        return [];
    },

    validateTable: async function(tableNumber) {
        if (!tableNumber) return { valid: false, message: "No table specified" };
        try {
            const res = await fetch(`/api/table/validate/${encodeURIComponent(tableNumber.trim())}`);
            if (res.ok) {
                return await res.json();
            }
        } catch (e) {
            console.warn("Table validation failed", e);
        }
        return { valid: false, message: "Network error validating table" };
    },

    checkStock: async function(itemIds) {
        try {
            const res = await fetch('/api/menuitem/check-stock', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(itemIds)
            });
            if (res.ok) {
                return await res.json();
            }
        } catch (e) {
            console.warn("Stock check failed", e);
        }
        return [];
    },

    getRecommendations: async function(cartItems, vendorId) {
        const cartItemIds = cartItems ? cartItems.map(i => i.id) : [];
        const res = await fetch('/api/menuitem/recommendations', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(cartItemIds)
        });
        if (res.ok) {
            return await res.json();
        }
        return [];
    },

    getDrinkRecommendation: async function(foodItemId, excludedDrinkIds) {
        const res = await fetch('/api/menuitem/drink-recommendation', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                foodItemId: foodItemId,
                excludedDrinkIds: excludedDrinkIds || []
            })
        });
        if (res.status === 204) return null;
        if (res.ok) {
            const text = await res.text();
            return text ? JSON.parse(text) : null;
        }
        return null;
    },

    // Auth
    getMe: async function() {
        const res = await fetch('/api/auth/me');
        if (!res.ok) return null;
        return await res.json();
    },
    login: async function(username, password) {
        const res = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username, password })
        });
        if (!res.ok) throw new Error((await res.json()).message || 'Login failed');
        return await res.json();
    },
    register: async function(username, email, password) {
        const res = await fetch('/api/auth/register-customer', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username, email, password })
        });
        if (!res.ok) throw new Error((await res.json()).message || 'Registration failed');
        return await res.json();
    },
    forgotPassword: async function(email) {
        const res = await fetch('/api/auth/forgot-password', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ email })
        });
        if (!res.ok) throw new Error((await res.json()).message || 'Failed to process forgot password request');
        return await res.json();
    },
    resetPassword: async function(token, newPassword) {
        const res = await fetch('/api/auth/reset-password', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ token, newPassword })
        });
        if (!res.ok) throw new Error((await res.json()).message || 'Failed to reset password');
        return await res.json();
    },
    logout: async function() {
        await fetch('/api/auth/logout', { method: 'POST' });
    },
    getHistory: async function() {
        const res = await fetch('/api/order/history');
        if (!res.ok) return [];
        return await res.json();
    },

    // Cart Management via LocalStorage for persistence across pages
    getCart: function() {
        return JSON.parse(localStorage.getItem("mock_customer_cart")) || [];
    },

    saveCart: function(cart) {
        localStorage.setItem("mock_customer_cart", JSON.stringify(cart));
    },

    addToCart: function(item) {
        let cart = this.getCart();
        
        if (typeof item.stock === 'number') {
            const combinedQty = cart.filter(i => i.id === item.id).reduce((sum, i) => sum + i.qty, 0);
            if (combinedQty + 1 > item.stock) {
                return false;
            }
        }
        
        const existing = cart.find(i => i.id === item.id && (i.customizations || "") === (item.customizations || "") && (i.notes || "") === (item.notes || ""));
        if (existing) {
            existing.qty += 1;
        } else {
            item.cartItemId = Date.now().toString() + Math.random().toString().substring(2);
            cart.push({ ...item, qty: 1 });
        }
        this.saveCart(cart);
        return true;
    },

    updateCartQty: function(cartItemId, delta) {
        let cart = this.getCart();
        const item = cart.find(i => i.cartItemId === cartItemId || (!i.cartItemId && i.id == cartItemId));
        if (item) {
            if (delta > 0 && typeof item.stock === 'number') {
                const combinedQty = cart.filter(i => i.id === item.id).reduce((sum, i) => sum + i.qty, 0);
                if (combinedQty + delta > item.stock) {
                    return false;
                }
            }
            item.qty += delta;
            if (item.qty <= 0) {
                cart = cart.filter(i => i.cartItemId !== cartItemId && (i.cartItemId || i.id != cartItemId));
            }
        }
        this.saveCart(cart);
        return true;
    },

    clearCart: function() {
        localStorage.removeItem("mock_customer_cart");
    },

    getCartTotal: function() {
        return this.getCart().reduce((sum, item) => sum + (item.price * item.qty), 0);
    },

    // Checkout
    placeOrder: async function(tableNo, paymentMethod, orderType) {
        const payload = {
            tableNo: tableNo,
            orderType: orderType || (tableNo && tableNo.toLowerCase() === 'takeaway' ? 'takeaway' : 'dine_in'),
            paymentMethod: paymentMethod,
            items: this.getCart().map(i => ({ 
                id: i.id, 
                qty: i.qty,
                notes: i.notes || "",
                customizations: i.customizations || ""
            }))
        };

        const res = await fetch('/api/order', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (!res.ok) {
            const errData = await res.json().catch(() => ({}));
            throw new Error(errData.message || "Failed to place order. Please try again.");
        }
        const orderData = await res.json();
        
        // Track multiple orders & HMAC tracking tokens
        let existingOrders = JSON.parse(localStorage.getItem("mock_customer_order_ids") || "[]");
        let existingTokens = JSON.parse(localStorage.getItem("mock_customer_order_tokens") || "{}");

        existingOrders.push(orderData.orderId);
        if (orderData.trackingToken) {
            existingTokens[orderData.orderId] = orderData.trackingToken;
        }
        localStorage.setItem("mock_customer_order_ids", JSON.stringify(existingOrders));
        localStorage.setItem("mock_customer_order_tokens", JSON.stringify(existingTokens));
        
        localStorage.setItem("mock_active_order_id", orderData.orderId);
        if (orderData.trackingToken) {
            localStorage.setItem("mock_active_order_token", orderData.trackingToken);
        }
        localStorage.removeItem("scanned_table");
        this.saveCart([]); // Clear cart
        return orderData;
    },

    getActiveOrder: function() {
        return localStorage.getItem("mock_active_order_id");
    },

    getOrderToken: function(orderId) {
        if (!orderId) return null;
        const tokens = JSON.parse(localStorage.getItem("mock_customer_order_tokens") || "{}");
        if (tokens[orderId]) return tokens[orderId];
        const activeId = localStorage.getItem("mock_active_order_id");
        if (activeId && String(activeId) === String(orderId)) {
            return localStorage.getItem("mock_active_order_token");
        }
        return null;
    },
    
    getActiveOrders: function() {
        return JSON.parse(localStorage.getItem("mock_customer_order_ids") || "[]");
    },

    pollOrderStatus: async function() {
        const orderId = this.getActiveOrder();
        if (!orderId) return null;

        const token = this.getOrderToken(orderId);
        const url = token ? `/api/order/${orderId}?token=${encodeURIComponent(token)}` : `/api/order/${orderId}`;
        const res = await fetch(url);
        if (res.ok) return await res.json();
        return null;
    },
    
    pollAllActiveOrders: async function() {
        const orderIds = this.getActiveOrders();
        if (!orderIds || orderIds.length === 0) {
            // Fallback to active order if missing
            const active = this.getActiveOrder();
            if (active) return [await this.pollOrderStatus()];
            return [];
        }
        
        const orders = [];
        for (const oid of orderIds) {
            const token = this.getOrderToken(oid);
            const url = token ? `/api/order/${oid}?token=${encodeURIComponent(token)}` : `/api/order/${oid}`;
            const res = await fetch(url);
            if (res.ok) orders.push(await res.json());
        }
        return orders;
    }
};
