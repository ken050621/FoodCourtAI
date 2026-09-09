// vendor-api-mock.js
// Prototype Mock API for Malaysian Food Court POS

const MockApi = {
    state: {
        vendorName: "Loading..."
    },

    login: async function(username, password) {
        const res = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username, password })
        });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Invalid credentials');
        }
        const data = await res.json();
        if (data.role !== "Vendor") {
            await fetch('/api/auth/logout', { method: 'POST' }); // clear the incorrect cookie
            throw new Error("Access Denied: Not a vendor account");
        }
        localStorage.setItem("mock_vendor_token", "logged_in");
        return data;
    },

    logout: async function() {
        await fetch('/api/auth/logout', { method: 'POST' });
        localStorage.removeItem("mock_vendor_token");
        return { success: true };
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
        let vName = this.state.vendorName;
        const authRes = await fetch('/api/auth/me');
        if (authRes.ok) {
            const authData = await authRes.json();
            if (authData.role !== 'Vendor') {
                this.logout();
                window.location.href = "/vendor/login.html";
                throw new Error("Not a vendor");
            }
            if (authData.vendorName) {
                vName = authData.vendorName;
                this.state.vendorName = vName; // cache it
            }
        } else {
            this.logout();
            window.location.href = "/vendor/login.html";
            throw new Error("Unauthenticated");
        }
        
        const orders = await this.getOrders();
        let revenue = orders.reduce((sum, order) => sum + order.total, 0);
        return {
            vendorName: vName,
            totalOrders: orders.length,
            pendingCount: orders.filter(o => o.status === "Pending").length,
            preparingCount: orders.filter(o => o.status === "Preparing").length,
            readyCount: orders.filter(o => o.status === "Ready").length,
            todayRevenue: revenue
        };
    },

    getMenuItems: async function() {
        const res = await fetch('/api/menuitem');
        if (res.ok) {
            return await res.json();
        }
        return [];
    },

    addMenuItem: async function(formData) {
        const res = await fetch('/api/menuitem', {
            method: 'POST',
            body: formData
        });
        return { success: res.ok };
    },

    updateMenuItem: async function(id, formData) {
        const res = await fetch(`/api/menuitem/${id}`, {
            method: 'PUT',
            body: formData
        });
        return { success: res.ok };
    },

    deleteMenuItem: async function(id) {
        const res = await fetch(`/api/menuitem/${id}`, {
            method: 'DELETE'
        });
        return { success: res.ok };
    },

    toggleMenuItemAvailability: async function(id) {
        const res = await fetch(`/api/menuitem/${id}/toggle`, { method: 'PUT' });
        if (res.ok) {
            return await res.json();
        }
        return { success: false };
    },

    getOrders: async function() {
        const res = await fetch('/api/order/vendor');
        if (res.ok) {
            return await res.json();
        }
        return [];
    },

    updateOrderStatus: async function(orderId, newStatus) {
        const res = await fetch(`/api/order/vendor/${orderId}/status`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ status: newStatus })
        });
        if (res.ok) {
            return await res.json();
        }
        return { success: false };
    }
};
