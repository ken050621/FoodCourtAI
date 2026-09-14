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
        const existing = cart.find(i => i.id === item.id);
        if (existing) {
            existing.qty += 1;
        } else {
            cart.push({ ...item, qty: 1 });
        }
        this.saveCart(cart);
    },

    updateCartQty: function(id, delta) {
        let cart = this.getCart();
        const item = cart.find(i => i.id === id);
        if (item) {
            item.qty += delta;
            if (item.qty <= 0) {
                cart = cart.filter(i => i.id !== id);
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
        
        localStorage.setItem("mock_active_order_id", orderData.orderId);
        localStorage.removeItem("scanned_table");
        this.clearCart();
        return orderData;
    },

    getActiveOrder: function() {
        return localStorage.getItem("mock_active_order_id");
    },

    pollOrderStatus: async function() {
        const orderId = this.getActiveOrder();
        if (!orderId) return null;

        const res = await fetch(`/api/order/${orderId}`);
        if (res.ok) {
            const data = await res.json();
            // Data shape: { id, table, status, total, createdAt, vendorOrders }
            return data;
        }
        return null;
    }
};
