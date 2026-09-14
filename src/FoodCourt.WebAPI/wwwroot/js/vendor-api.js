const VendorApi = {
    // Auth
    login: async function(username, password) {
        const resp = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username, password })
        });
        if (!resp.ok) {
            const err = await resp.json().catch(() => ({}));
            throw new Error(err.message || 'Login failed');
        }
        return await resp.json();
    },
    logout: async function() {
        await fetch('/api/auth/logout', { method: 'POST' });
        window.location.href = '/vendor/login.html';
    },
    checkAuth: async function() {
        const resp = await fetch('/api/auth/me', { method: 'GET', cache: 'no-store' });
        if (!resp.ok) {
            window.location.href = '/vendor/login.html';
            return null;
        }
        const data = await resp.json();
        if (data.role !== 'Vendor') {
            window.location.href = data.role === 'Admin' ? '/admin/dashboard.html' : '/';
            return null;
        }
        return data;
    },

    // Dashboard
    getDashboardStats: async function() {
        const resp = await fetch('/api/vendor/orders/dashboard', { cache: 'no-store' });
        if (!resp.ok) throw new Error('Failed to fetch dashboard stats');
        return await resp.json();
    },

    // Menu
    getMenuItems: async function() {
        const resp = await fetch('/api/vendor/menu', { cache: 'no-store' });
        if (!resp.ok) throw new Error('Failed to fetch menu');
        return await resp.json();
    },
    addMenuItem: async function(formData) {
        const resp = await fetch('/api/vendor/menu', {
            method: 'POST',
            body: formData
        });
        if (!resp.ok) {
            const err = await resp.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to add item');
        }
    },
    updateMenuItem: async function(id, formData) {
        const resp = await fetch(/api/vendor/menu/, {
            method: 'PUT',
            body: formData
        });
        if (!resp.ok) {
            const err = await resp.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to update item');
        }
    },
    toggleMenuItemAvailability: async function(id) {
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
        
        const resp = await fetch(/api/vendor/menu/, {
            method: 'PUT',
            body: form
        });
        if (!resp.ok) throw new Error('Failed to toggle availability');
    },
    deleteMenuItem: async function(id) {
        const resp = await fetch(/api/vendor/menu/, { method: 'DELETE' });
        if (!resp.ok) throw new Error('Failed to delete item');
    },

    // Orders
    getOrders: async function(page = 1, pageSize = 20, search = '', status = '', sortBy = 'id', sortDesc = true) {
        const params = new URLSearchParams({ page, pageSize, sortDesc });
        if (search) params.append('search', search);
        if (status) params.append('status', status);
        if (sortBy) params.append('sortBy', sortBy);
        
        const resp = await fetch(/api/vendor/orders?, { cache: 'no-store' });
        if (!resp.ok) throw new Error('Failed to fetch orders');
        return await resp.json();
    },
    updateOrderStatus: async function(id, newStatus) {
        const resp = await fetch(/api/vendor/orders//status, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ status: newStatus })
        });
        if (!resp.ok) {
            const err = await resp.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to update order status');
        }
    }
};

window.MockApi = VendorApi;
window.VendorApi = VendorApi;
