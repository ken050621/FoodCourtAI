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

    getRecommendations: async function(cartItems, vendorId) {
        if (!cartItems || cartItems.length === 0) return [];
        const cartItemIds = cartItems.map(i => i.id);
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

    // Cart Management via LocalStorage for persistence across pages
    getCart: function() {
        return JSON.parse(localStorage.getItem("mock_customer_cart")) || [];
    },

    saveCart: function(cart) {
        localStorage.setItem("mock_customer_cart", JSON.stringify(cart));
    },

    addToCart: function(item) {
        let cart = this.getCart();
        const existing = cart.find(i => i.id === item.id && (i.customizations || "") === (item.customizations || "") && (i.notes || "") === (item.notes || ""));
        if (existing) {
            if (typeof existing.stock === 'number' && existing.qty + 1 > existing.stock) {
                return false;
            }
            existing.qty += 1;
        } else {
            if (typeof item.stock === 'number' && item.stock < 1) {
                return false;
            }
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
                    alert(`Cannot add more. Only ${item.stock} available in total for this item.`);
                    return;
                }
            }
            item.qty += delta;
            if (item.qty <= 0) {
                cart = cart.filter(i => i.cartItemId !== cartItemId && (i.cartItemId || i.id != cartItemId));
            }
        }
        this.saveCart(cart);
    },

    clearCart: function() {
        localStorage.removeItem("mock_customer_cart");
    },

    getCartTotal: function() {
        return this.getCart().reduce((sum, item) => sum + (item.price * item.qty), 0);
    },

    // Checkout
    placeOrder: async function(tableNo, paymentMethod) {
        const payload = {
            tableNo: tableNo,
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
        
        // Track multiple orders
        let existingOrders = JSON.parse(localStorage.getItem("mock_customer_order_ids") || "[]");
        existingOrders.push(orderData.orderId);
        localStorage.setItem("mock_customer_order_ids", JSON.stringify(existingOrders));
        
        localStorage.setItem("mock_active_order_id", orderData.orderId);
        localStorage.removeItem("scanned_table");
        this.saveCart([]); // Clear cart
        return orderData;
    },

    getActiveOrder: function() {
        return localStorage.getItem("mock_active_order_id");
    },
    
    getActiveOrders: function() {
        return JSON.parse(localStorage.getItem("mock_customer_order_ids") || "[]");
    },

    pollOrderStatus: async function() {
        const orderId = this.getActiveOrder();
        if (!orderId) return null;

        const res = await fetch(`/api/order/${orderId}`);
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
            const res = await fetch(`/api/order/${oid}`);
            if (res.ok) orders.push(await res.json());
        }
        return orders;
    }
};
