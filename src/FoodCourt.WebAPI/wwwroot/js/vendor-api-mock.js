// vendor-api-mock.js
// Prototype Mock API for Malaysian Food Court POS

const MockApi = {
    state: {
        vendorName: "Pak Ali Nasi Lemak",
        menuItems: [
            { id: 101, category: "Mains", name: "Nasi Lemak Ayam Berempah", description: "Fragrant coconut rice with spiced fried chicken, sambal, ikan bilis, peanuts, and cucumber.", price: 12.00, isAvailable: true, stock: 45 },
            { id: 102, category: "Mains", name: "Nasi Lemak Biasa", description: "Standard nasi lemak with egg and sambal.", price: 5.00, isAvailable: true, stock: 100 },
            { id: 103, category: "Mains", name: "Nasi Goreng Kampung", description: "Traditional village-style fried rice with anchovies.", price: 8.50, isAvailable: true, stock: 30 },
            { id: 104, category: "Mains", name: "Mee Goreng Mamak", description: "Spicy stir-fried noodles.", price: 7.50, isAvailable: true, stock: 40 },
            { id: 105, category: "Beverages", name: "Teh Tarik", description: "Pulled milk tea.", price: 2.50, isAvailable: true, stock: 999 },
            { id: 106, category: "Beverages", name: "Milo Ais", description: "Iced chocolate malt drink.", price: 3.50, isAvailable: true, stock: 999 },
            { id: 107, category: "Beverages", name: "Kopi O Kosong", description: "Black coffee no sugar.", price: 2.00, isAvailable: false, stock: 0 }
        ],
        orders: [
            { id: "10024", time: "11:42 AM", ref: "Table 12", total: 17.00, status: "Pending", items: [{ name: "Nasi Lemak Ayam Berempah", qty: 1, price: 12.00 }, { name: "Milo Ais", qty: 1, price: 5.00 }] },
            { id: "10025", time: "11:45 AM", ref: "Takeaway", total: 7.50, status: "Pending", items: [{ name: "Teh Tarik", qty: 3, price: 2.50 }] },
            { id: "10022", time: "11:30 AM", ref: "Table 04", total: 8.50, status: "Preparing", items: [{ name: "Nasi Goreng Kampung", qty: 1, price: 8.50 }] },
            { id: "10023", time: "11:35 AM", ref: "Table 05", total: 15.00, status: "Preparing", items: [{ name: "Mee Goreng Mamak", qty: 2, price: 7.50 }] },
            { id: "10021", time: "11:25 AM", ref: "Takeaway", total: 5.00, status: "Ready", items: [{ name: "Nasi Lemak Biasa", qty: 1, price: 5.00 }] }
        ]
    },

    login: async function(username, password) {
        return new Promise((resolve, reject) => {
            setTimeout(() => {
                if (username === "vendor" && password === "demo") {
                    localStorage.setItem("mock_vendor_token", "logged_in");
                    resolve({ success: true });
                } else {
                    reject({ message: "Invalid demo credentials. Use vendor / demo" });
                }
            }, 300);
        });
    },

    logout: async function() {
        return new Promise((resolve) => {
            setTimeout(() => {
                localStorage.removeItem("mock_vendor_token");
                resolve({ success: true });
            }, 200);
        });
    },

    isAuthenticated: function() {
        return localStorage.getItem("mock_vendor_token") === "logged_in";
    },

    requireAuth: function() {
        if (!this.isAuthenticated()) {
            window.location.href = "/vendor/login.html";
        }
    },

    getDashboardStats: async function() {
        return new Promise((resolve) => {
            setTimeout(() => {
                let revenue = this.state.orders.reduce((sum, order) => sum + order.total, 0);
                resolve({
                    vendorName: this.state.vendorName,
                    totalOrders: this.state.orders.length,
                    pendingCount: this.state.orders.filter(o => o.status === "Pending").length,
                    preparingCount: this.state.orders.filter(o => o.status === "Preparing").length,
                    readyCount: this.state.orders.filter(o => o.status === "Ready").length,
                    todayRevenue: revenue
                });
            }, 100);
        });
    },

    getMenuItems: async function() {
        return new Promise((resolve) => setTimeout(() => resolve([...this.state.menuItems]), 100));
    },

    addMenuItem: async function(item) {
        return new Promise((resolve) => {
            setTimeout(() => {
                item.id = Math.max(...this.state.menuItems.map(m => m.id), 100) + 1;
                if(!item.category) item.category = "Mains";
                this.state.menuItems.push(item);
                resolve({ success: true, item });
            }, 200);
        });
    },

    toggleMenuItemAvailability: async function(id) {
        return new Promise((resolve) => {
            setTimeout(() => {
                const item = this.state.menuItems.find(m => m.id === id);
                if (item) item.isAvailable = !item.isAvailable;
                resolve({ success: true });
            }, 100);
        });
    },

    getOrders: async function() {
        return new Promise((resolve) => setTimeout(() => resolve([...this.state.orders]), 100));
    },

    updateOrderStatus: async function(orderId, newStatus) {
        return new Promise((resolve) => {
            setTimeout(() => {
                const order = this.state.orders.find(o => o.id === orderId);
                if (order) order.status = newStatus;
                resolve({ success: true });
            }, 200);
        });
    }
};
