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
        // Mock Apriori Rules: If user has X in cart, recommend Y
        aprioriRules: {
            101: 105, // Nasi Lemak Ayam -> Teh Tarik
            102: 106  // Nasi Lemak Biasa -> Milo Ais
        }
    },

    getVendors: async function() {
        return new Promise(resolve => setTimeout(() => resolve([...this.state.vendors]), 200));
    },

    getMenu: async function(vendorId) {
        return new Promise(resolve => setTimeout(() => resolve(this.state.menuData[vendorId] || []), 200));
    },

    getRecommendations: async function(cartItemIds, vendorId) {
        return new Promise(resolve => {
            setTimeout(() => {
                const recommendedIds = [];
                cartItemIds.forEach(id => {
                    if (this.state.aprioriRules[id]) {
                        recommendedIds.push(this.state.aprioriRules[id]);
                    }
                });
                
                const menu = this.state.menuData[vendorId] || [];
                const recs = menu.filter(m => recommendedIds.includes(m.id) && !cartItemIds.includes(m.id));
                resolve(recs);
            }, 100);
        });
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
        return new Promise(resolve => {
            setTimeout(() => {
                const orderNo = "100" + Math.floor(Math.random() * 1000);
                const orderData = {
                    id: orderNo,
                    table: tableNo,
                    method: paymentMethod,
                    total: this.getCartTotal(),
                    items: this.getCart(),
                    status: "Pending"
                };
                localStorage.setItem("mock_active_order", JSON.stringify(orderData));
                this.clearCart();
                resolve(orderData);
            }, 800); // simulate network delay
        });
    },

    getActiveOrder: function() {
        return JSON.parse(localStorage.getItem("mock_active_order"));
    },

    pollOrderStatus: async function() {
        // Mock a status transition every few seconds
        return new Promise(resolve => {
            setTimeout(() => {
                let order = this.getActiveOrder();
                if(!order) return resolve(null);
                
                // Randomly transition status to show UI updates
                if(order.status === "Pending" && Math.random() > 0.5) order.status = "Preparing";
                else if(order.status === "Preparing" && Math.random() > 0.6) order.status = "Ready";
                
                localStorage.setItem("mock_active_order", JSON.stringify(order));
                resolve(order);
            }, 500);
        });
    }
};
