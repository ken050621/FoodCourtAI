// customer-api-mock.js
// Prototype Mock API for the Customer ordering experience

const CustomerApi = {
    state: {
        vendors: [
            { id: 1, name: "Pak Ali Nasi Lemak", rating: "4.8", category: "Malay" },
            { id: 2, name: "Ah Seng Chicken Rice", rating: "4.6", category: "Chinese" }
        ],
        menuData: {
            1: [
                { id: 101, category: "Mains", name: "Nasi Lemak Ayam Berempah", description: "Fragrant coconut rice with spiced fried chicken, sambal, ikan bilis, peanuts, and cucumber.", price: 12.00, img: "https://images.unsplash.com/photo-1626804475297-41609ea004eb?w=300&q=80" },
                { id: 102, category: "Mains", name: "Nasi Lemak Biasa", description: "Standard nasi lemak with egg and sambal.", price: 5.00, img: "https://images.unsplash.com/photo-1598514982205-f36b96d1e8d4?w=300&q=80" },
                { id: 105, category: "Beverages", name: "Teh Tarik", description: "Pulled milk tea.", price: 2.50, img: "https://images.unsplash.com/photo-1576088210137-b6f4e15ac88a?w=300&q=80" },
                { id: 106, category: "Beverages", name: "Milo Ais", description: "Iced chocolate malt drink.", price: 3.50, img: "https://images.unsplash.com/photo-1544372551-7be199eec3eb?w=300&q=80" }
            ]
        },
        // Mock Apriori Rules by name to tolerate DB ID auto-generation
        aprioriRules: {
            "Nasi Lemak Ayam Berempah": "Teh Tarik",
            "Nasi Lemak Biasa": "Milo Ais"
        }
    },

    getVendors: async function() {
        return new Promise(resolve => setTimeout(() => resolve([...this.state.vendors]), 200));
    },

    getMenu: async function(vendorId) {
        const res = await fetch(`/api/menuitem/vendor/${vendorId}`);
        if (res.ok) {
            return await res.json();
        }
        return [];
    },

    getRecommendations: async function(cartItems, vendorId) {
        const cartItemNames = cartItems.map(i => i.name);
        const recommendedNames = [];
        cartItemNames.forEach(name => {
            if (this.state.aprioriRules[name]) {
                recommendedNames.push(this.state.aprioriRules[name]);
            }
        });
        
        const menu = await this.getMenu(vendorId);
        const recs = menu.filter(m => recommendedNames.includes(m.name) && !cartItemNames.includes(m.name));
        return recs;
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
            items: this.getCart().map(i => ({ id: i.id, qty: i.qty }))
        };

        const res = await fetch('/api/order', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (!res.ok) throw new Error("Failed to place order");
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
