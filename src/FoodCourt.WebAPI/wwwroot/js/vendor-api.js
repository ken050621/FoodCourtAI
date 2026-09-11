// vendor-api.js
// Real API client for Vendor portal. Replaces the mock implementation used previously.

const VendorApi = {
    // Authentication helpers (same as existing auth endpoints)
    async login(username, password) {
        const resp = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username, password })
        });
        if (!resp.ok) {
            const err = await resp.json();
            throw new Error(err.message || 'Login failed');
        }
        const data = await resp.json();
        if (data.role !== 'Vendor') {
            await this.logout();
            throw new Error('Unauthorized role. Vendors only.');
        }
        return data;
    },
    async logout() {
        await fetch('/api/auth/logout', { method: 'POST' });
    },
    async requireAuth() {
        const resp = await fetch('/api/auth/me', { method: 'GET' });
        if (!resp.ok) {
            // Not authenticated at all → go to login
            window.location.href = '/vendor/login.html';
            return;
        }
        const data = await resp.json();
        if (data.role !== 'Vendor') {
            // Authenticated but wrong role (e.g. Admin) → access denied
            window.location.href = '/access-denied.html';
        }
    },
    async getDashboardStats() {
        // Simple stats: total orders, counts by status, today revenue, vendor name
        const ordersResp = await fetch('/api/vendor/orders');
        const orders = await ordersResp.json();
        const totalOrders = orders.length;
        const pending = orders.filter(o => o.status === 'Pending').length;
        const preparing = orders.filter(o => o.status === 'Preparing').length;
        const ready = orders.filter(o => o.status === 'Ready').length;
        // Revenue: sum of order items prices (requires extra API, simplified as 0)
        const revenue = 0; // Placeholder, could be computed server-side.
        const vendorName = 'Vendor'; // Could be fetched from a profile endpoint.
        return {
            totalOrders,
            pendingCount: pending,
            preparingCount: preparing,
            readyCount: ready,
            todayRevenue: revenue,
            vendorName
        };
    },
    async getMenuItems() {
        const resp = await fetch('/api/vendor/menu');
        if (!resp.ok) throw new Error('Failed to fetch menu');
        const items = await resp.json();
        return items;
    },
    async addMenuItem(formData) {
        const resp = await fetch('/api/vendor/menu', {
            method: 'POST',
            body: formData
        });
        if (!resp.ok) throw new Error('Failed to add item');
    },
    async updateMenuItem(id, formData) {
        const resp = await fetch(`/api/vendor/menu/${id}`, {
            method: 'PUT',
            body: formData
        });
        if (!resp.ok) throw new Error('Failed to update item');
    },
    async toggleMenuItemAvailability(id) {
        // Fetch current item, toggle isAvailable flag, then update via PUT
        const items = await this.getMenuItems();
        const item = items.find(i => i.id === id);
        if (!item) throw new Error('Item not found');
        const form = new FormData();
        form.append('Name', item.name);
        form.append('Description', item.description || '');
        form.append('Category', item.category);
        form.append('Price', item.price);
        form.append('Stock', item.stock);
        form.append('IsAvailable', (!item.isAvailable).toString());
        const resp = await fetch(`/api/vendor/menu/${id}`, {
            method: 'PUT',
            body: form
        });
        if (!resp.ok) throw new Error('Failed to toggle availability');
    },
    async deleteMenuItem(id) {
        const resp = await fetch(`/api/vendor/menu/${id}`, { method: 'DELETE' });
        if (!resp.ok) throw new Error('Failed to delete item');
    },
    async getOrders() {
        const resp = await fetch('/api/vendor/orders');
        if (!resp.ok) throw new Error('Failed to fetch orders');
        const orders = await resp.json();
        // Map to UI-friendly shape
        return orders.map(o => ({
            id: o.id,
            status: o.status,
            time: new Date(o.created).toLocaleString(),
            ref: o.id, // placeholder reference
            total: 0, // placeholder, can be computed server-side
            items: o.items
        }));
    },
    async updateOrderStatus(id, newStatus) {
        const resp = await fetch(`/api/vendor/orders/${id}/status`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ status: newStatus })
        });
        if (!resp.ok) throw new Error('Failed to update order status');
    }
};

window.MockApi = VendorApi;
