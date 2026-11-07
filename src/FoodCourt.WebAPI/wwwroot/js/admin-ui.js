// admin-ui.js
// Client-side logic for the System Administration Module

// HTML Escaping Helper to prevent XSS
function escapeHtml(str) {
    if (str === null || str === undefined) return '';
    return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}


// --- Generic Table Sorting Module ---
window.makeTableSortable = function(table) {
    if (!table) return;
    const headers = table.querySelectorAll('thead th');
    headers.forEach((th, index) => {
        if (th.classList.contains('sort-bound')) return;

        const txt = th.innerText.trim().toLowerCase();
        if (th.classList.contains('no-sort') || txt === 'actions' || txt === '' || txt === 'qr code') {
            th.classList.add('sort-bound');
            return;
        }

        th.classList.add('sort-bound');
        th.style.cursor = 'pointer';
        th.title = 'Click to sort';

        const textSpan = document.createElement('span');
        textSpan.innerHTML = th.innerHTML;
        th.innerHTML = '';
        th.appendChild(textSpan);

        const indicator = document.createElement('span');
        indicator.className = 'ms-1 sort-indicator text-muted';
        th.appendChild(indicator);

        th.addEventListener('click', () => {
            const tbody = table.querySelector('tbody');
            if(!tbody) return;

            headers.forEach(h => {
                if(h !== th) {
                    h.dataset.sortDir = '';
                    const ind = h.querySelector('.sort-indicator');
                    if(ind) ind.textContent = '';
                }
            });

            const isAsc = th.dataset.sortDir !== 'asc';
            th.dataset.sortDir = isAsc ? 'asc' : 'desc';
            indicator.textContent = isAsc ? '↑' : '↓';

            const rows = Array.from(tbody.querySelectorAll('tr:not(.search-no-result)'));
            if(rows.length <= 1) {
                const inner = rows[0] ? rows[0].innerText : '';
                if(inner.includes('No ') || inner.includes('Loading') || inner.includes('Generate') || inner.includes('Error')) return;
            }

            rows.sort((a, b) => {
                const cellA = a.querySelectorAll('td, th')[index];
                const cellB = b.querySelectorAll('td, th')[index];
                if (!cellA || !cellB) return 0;

                let valA = cellA.innerText.trim();
                let valB = cellB.innerText.trim();

                if(valA.startsWith('RM')) valA = valA.replace('RM', '').trim();
                if(valB.startsWith('RM')) valB = valB.replace('RM', '').trim();
                if(valA.startsWith('#')) valA = valA.replace('#', '').trim();
                if(valB.startsWith('#')) valB = valB.replace('#', '').trim();

                let cmp = 0;
                const nA = Number(valA);
                const nB = Number(valB);

                if (!isNaN(nA) && !isNaN(nB) && valA !== '' && valB !== '') {
                    cmp = nA - nB;
                } else {
                    const dA = Date.parse(valA);
                    const dB = Date.parse(valB);
                    if (!isNaN(dA) && !isNaN(dB) && isNaN(valA) && valA.length > 5) {
                        cmp = dA - dB;
                    } else {
                        cmp = valA.localeCompare(valB);
                    }
                }
                return isAsc ? cmp : -cmp;
            });

            rows.forEach(r => tbody.appendChild(r));
        });
    });
};

const tableObserver = new MutationObserver(() => {
    document.querySelectorAll('.table').forEach(table => {
        if(window.makeTableSortable) window.makeTableSortable(table);
    });
});
tableObserver.observe(document.body, { childList: true, subtree: true });

document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll('.table').forEach(table => window.makeTableSortable(table));
});
// ------------------------------------

// --- Generic Table Search Module ---
window.bindTableSearch = function(input) {
    if (input.classList.contains('search-bound')) return;
    input.classList.add('search-bound');

    input.addEventListener('input', (e) => {
        const table = document.querySelector(input.getAttribute('data-table-target'));
        if (!table) return;

        const term = e.target.value.toLowerCase().trim();
        const tbody = table.querySelector('tbody');
        if (!tbody) return;

        let noResultRow = tbody.querySelector('.search-no-result');
        if (noResultRow) noResultRow.remove();

        const rows = Array.from(tbody.querySelectorAll('tr'));
        let visibleCount = 0;
        let dataRowCount = 0;

        rows.forEach(row => {
            const text = row.innerText.toLowerCase();
            // Skip placeholders
            if (row.classList.contains('search-no-result') || text.includes('loading') || (text.includes('no ') && row.children.length === 1)) {
                return;
            }
            dataRowCount++;
            if (term === '' || text.includes(term)) {
                row.style.display = '';
                visibleCount++;
            } else {
                row.style.display = 'none';
            }
        });

        if (visibleCount === 0 && dataRowCount > 0 && term !== '') {
            const cols = table.querySelectorAll('thead th').length || 1;
            const noResRow = document.createElement('tr');
            noResRow.className = 'search-no-result';
            const noResCell = document.createElement('td');
            noResCell.colSpan = cols;
            noResCell.className = 'text-center text-danger py-4';
            noResCell.textContent = `No matching results found for "${e.target.value}"`;
            noResRow.appendChild(noResCell);
            tbody.appendChild(noResRow);
        }
    });
};

const searchObserver = new MutationObserver(() => {
    document.querySelectorAll('.table-search-input').forEach(input => {
        if(window.bindTableSearch) window.bindTableSearch(input);
    });
});
searchObserver.observe(document.body, { childList: true, subtree: true });

document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll('.table-search-input').forEach(input => window.bindTableSearch(input));
});
// ------------------------------------

const AdminApi = {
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
        localStorage.setItem("admin_token", "logged_in");
        return data;
    },

    logout: async function() {
        await fetch('/api/auth/logout', { method: 'POST' });
        localStorage.removeItem("admin_token");
        window.location.href = "/admin/login.html";
    },

    checkAuth: async function() {

        const res = await fetch('/api/auth/me');
        if (res.ok) {
            const data = await res.json();
            if (data.role !== 'Admin') {
                if (data.role === 'Vendor') {
                    window.location.href = '/vendor/dashboard.html';
                } else {
                    window.location.href = '/';
                }
                return null;
            }
            return data;
        } else {
            // Not authenticated → go to login
            this.logout();
            window.location.href = "/admin/login.html";
            return null;
        }
    },

    getVendors: async function() {
        const res = await fetch('/api/admin/vendors');
        if (!res.ok) throw new Error('Failed to fetch vendors');
        return await res.json();
    },

    createVendor: async function(data) {
        const res = await fetch('/api/admin/vendors', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to create vendor');
        }
        return await res.json();
    },

    updateVendor: async function(id, data) {
        const res = await fetch(`/api/admin/vendors/${id}`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to update vendor');
        }
        return await res.json();
    },

    deleteVendor: async function(id) {
        const res = await fetch(`/api/admin/vendors/${id}`, { method: 'DELETE' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to delete vendor');
        }
        return await res.json();
    },

    getMenuItems: async function(params = {}) {
        const q = new URLSearchParams();
        if (params.page) q.append('page', params.page);
        if (params.pageSize) q.append('pageSize', params.pageSize);
        if (params.search) q.append('search', params.search);
        if (params.vendorId) q.append('vendorId', params.vendorId);
        if (params.category) q.append('category', params.category);
        if (params.isAvailable !== undefined && params.isAvailable !== null && params.isAvailable !== '') {
            q.append('isAvailable', params.isAvailable);
        }
        if (params.sortBy) q.append('sortBy', params.sortBy);
        if (params.sortDesc !== undefined) q.append('sortDesc', params.sortDesc);

        const res = await fetch(`/api/admin/menu-items?${q.toString()}`, { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch menu items');
        }
        return await res.json();
    },

    getMenuItemFilterOptions: async function() {
        const res = await fetch('/api/admin/menu-items/filters', { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch menu item filter options');
        }
        return await res.json();
    },

    getDailyReport: async function(startDate, endDate) {
        const params = new URLSearchParams();
        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);

        const res = await fetch(`/api/admin/reports/daily?${params.toString()}`, { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch daily report');
        }
        return await res.json();
    },

    getMonthlyReport: async function(startDate, endDate) {
        const params = new URLSearchParams();
        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);

        const res = await fetch(`/api/admin/reports/monthly?${params.toString()}`, { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch monthly report');
        }
        return await res.json();
    },

    getYearlyReport: async function(startDate, endDate) {
        const params = new URLSearchParams();
        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);

        const res = await fetch(`/api/admin/reports/yearly?${params.toString()}`, { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch yearly report');
        }
        return await res.json();
    },

    getVendorPerformanceReport: async function(startDate, endDate) {
        const params = new URLSearchParams();
        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);

        const res = await fetch(`/api/admin/reports/vendor-performance?${params.toString()}`, { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch vendor performance report');
        }
        return await res.json();
    },

    getTopItemsReport: async function(startDate, endDate) {
        const params = new URLSearchParams();
        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);

        const res = await fetch(`/api/admin/reports/top-items?${params.toString()}`, { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch top selling items report');
        }
        return await res.json();
    },

    getAssociationAnalytics: async function() {
        const res = await fetch('/api/admin/reports/association-analytics', { cache: 'no-store' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch AI association analytics');
        }
        return await res.json();
    },

    getTables: async function() {
        const res = await fetch('/api/table');
        if (!res.ok) throw new Error('Failed to fetch tables');
        return await res.json();
    },

    generateQr: async function(tableNumber) {
        const res = await fetch(`/api/table/${encodeURIComponent(tableNumber)}/generate-qr`, { method: 'POST' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to generate QR');
        }
        return await res.json();
    },

    regenerateAllQr: async function() {
        const res = await fetch('/api/table/regenerate-all-qr', { method: 'POST' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to regenerate all QR codes');
        }
        return await res.json();
    },

    getTableConfig: async function() {
        const res = await fetch('/api/table/config');
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || ('HTTP ' + res.status));
        }
        return await res.json();
    },

    updateTable: async function(id, data) {
        const res = await fetch(`/api/table/${id}`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to update table');
        }
        return await res.json();
    },

    deleteTable: async function(id) {
        const res = await fetch(`/api/table/${id}`, { method: 'DELETE' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to delete table');
        }
        return await res.json();
    },

    getAiRules: async function() {
        const res = await fetch('/api/admin/ai/rules');
        if (!res.ok) throw new Error('Failed to fetch AI rules');
        return await res.json();
    },

    runAiTraining: async function() {
        const res = await fetch('/api/admin/ai/train', { method: 'POST' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to run training');
        }
        return await res.json();
    },

    getMetrics: async function() {
        const res = await fetch('/api/admin/dashboard/metrics', { cache: 'no-store' });
        if (!res.ok) throw new Error('Failed to fetch metrics');
        return await res.json();
    },

    getOrders: async function(page = 1, pageSize = 20, search = '', paymentStatus = '', orderStatus = '', sortBy = 'date', sortDesc = true) {
        const params = new URLSearchParams({ page, pageSize, sortDesc });
        if (search) params.append('search', search);
        if (paymentStatus) params.append('paymentStatus', paymentStatus);
        if (orderStatus) params.append('orderStatus', orderStatus);
        if (sortBy) params.append('sortBy', sortBy);

        const res = await fetch(`/api/admin/orders?${params.toString()}`, { cache: 'no-store' });
        if (!res.ok) throw new Error('Failed to fetch orders');
        return await res.json();
    },

    getOrderDetails: async function(id) {
        const res = await fetch(`/api/admin/orders/${id}`);
        if (!res.ok) throw new Error('Failed to fetch order details');
        return await res.json();
    }
};

document.addEventListener('DOMContentLoaded', async () => {
    // 1. Login Form Handling
    const loginForm = document.getElementById("adminLoginForm");
    if (loginForm) {
        loginForm.addEventListener("submit", async (e) => {
            e.preventDefault();
            const btn = document.getElementById("btnLogin");
            const errBox = document.getElementById("loginError");
            btn.disabled = true;
            btn.textContent = "Authenticating...";
            errBox.classList.add("d-none");

            try {
                const data = await AdminApi.login(
                    document.getElementById("username").value,
                    document.getElementById("password").value
                );
                if (data.role === 'Admin') {
                    window.location.href = "/admin/dashboard.html";
                } else if (data.role === 'Vendor') {
                    window.location.href = "/vendor/dashboard.html";
                } else {
                    window.location.href = "/";
                }
            } catch (err) {
                errBox.textContent = err.message;
                errBox.classList.remove("d-none");
                btn.disabled = false;
                btn.textContent = "Login";
            }
        });
    }

    // 2. Dashboard Auth Protection & Profile Loading
    // We check auth globally for dashboard if metricVendors exists, or let inline scripts handle it
    const metricVendors = document.getElementById("metricVendors");
    if (metricVendors || document.getElementById("adminNameDisplay")) {
        const user = await AdminApi.checkAuth();
        const adminNameDisplay = document.getElementById("adminNameDisplay");
        if (user && adminNameDisplay) {
            adminNameDisplay.textContent = user.username;
        }

        // Fetch metrics if we are on dashboard
        if (metricVendors) {
            let isFirstLoad = true;
            const loadDashboardMetrics = async () => {
                try {
                    const metrics = await AdminApi.getMetrics();
                    metricVendors.textContent = metrics.totalVendors;
                    document.getElementById("metricTables").textContent = metrics.totalTables;
                    document.getElementById("metricAiRules").textContent = metrics.totalAiRules;
                    document.getElementById("metricRevenue").textContent = "RM " + metrics.totalRevenue.toFixed(2);

                    // Order Overview
                    if (metrics.orderOverview) {
                        const pendingEl = document.getElementById("overviewPending");
                        if (pendingEl) pendingEl.textContent = metrics.orderOverview.pending;

                        const preparingEl = document.getElementById("overviewPreparing");
                        if (preparingEl) preparingEl.textContent = metrics.orderOverview.preparing;

                        const readyEl = document.getElementById("overviewReady");
                        if (readyEl) readyEl.textContent = metrics.orderOverview.ready;

                        const completedEl = document.getElementById("overviewCompleted");
                        if (completedEl) completedEl.textContent = metrics.orderOverview.completed;
                    }

                    // Recent Orders
                    const recentOrdersTbody = document.getElementById("recentOrdersTbody");
                    if (recentOrdersTbody && metrics.recentOrders) {
                        if (metrics.recentOrders.length === 0) {
                            recentOrdersTbody.innerHTML = '<tr><td colspan="5" class="text-center text-muted py-4">No recent orders</td></tr>';
                        } else {
                            let html = '';
                            metrics.recentOrders.forEach(o => {
                                let statusBadge = 'bg-secondary';
                                if (o.status === 'Preparing') statusBadge = 'bg-info text-dark';
                                if (o.status === 'Ready') statusBadge = 'bg-success';
                                if (o.status === 'Completed') statusBadge = 'bg-dark';

                                html += `
                                    <tr>
                                        <td class="fw-bold">#${escapeHtml(o.id)}</td>
                                        <td><span class="badge ${statusBadge}">${escapeHtml(o.status)}</span></td>
                                        <td>${escapeHtml(o.paymentStatus)}</td>
                                        <td class="text-accent fw-bold">
                                            RM ${Number(o.customerPaid !== undefined ? o.customerPaid : o.total || 0).toFixed(2)}
                                            ${o.isMember ? '<span class="badge bg-warning text-dark ms-1" title="10% Member Discount" style="font-size:0.65rem">Member</span>' : ''}
                                        </td>
                                        <td class="text-muted small">${escapeHtml(o.date)}</td>
                                    </tr>
                                `;
                            });

                            if (recentOrdersTbody.innerHTML !== html) {
                                recentOrdersTbody.innerHTML = html;
                            }
                        }
                    }

                } catch (err) {
                    if (isFirstLoad) {
                        console.error("Could not load metrics", err);
                    }
                } finally {
                    isFirstLoad = false;
                }
            };

            await loadDashboardMetrics();
            // Poll every 8 seconds
            setInterval(loadDashboardMetrics, 8000);
        }

        // Handle Create Admin form if present
        const createAdminForm = document.getElementById("createAdminForm");
        if (createAdminForm) {
            createAdminForm.addEventListener("submit", async (e) => {
                e.preventDefault();

                const btn = document.getElementById("btnCreateAdmin");
                const errBox = document.getElementById("createAdminError");
                const sucBox = document.getElementById("createAdminSuccess");
                const u = document.getElementById("newAdminUsername").value.trim();
                const p = document.getElementById("newAdminPassword").value;

                btn.disabled = true;
                btn.textContent = "Creating...";
                errBox.classList.add("d-none");
                sucBox.classList.add("d-none");

                try {
                    const res = await fetch("/api/auth/create-admin", {
                        method: "POST",
                        headers: { "Content-Type": "application/json" },
                        body: JSON.stringify({ username: u, password: p })
                    });

                    if (!res.ok) {
                        const err = await res.json().catch(() => ({}));
                        throw new Error(err.message || "Failed to create admin");
                    }

                    sucBox.textContent = "Admin account created successfully.";
                    sucBox.classList.remove("d-none");
                    createAdminForm.reset();
                } catch (err) {
                    errBox.textContent = err.message;
                    errBox.classList.remove("d-none");
                } finally {
                    btn.disabled = false;
                    btn.textContent = "Create Admin";
                }
            });
        }
    }

    // 3. Logout Handling
    const logoutBtn = document.getElementById("btnLogout");
    if (logoutBtn) {
        logoutBtn.addEventListener('click', () => AdminApi.logout());
    }

    // 5. AI Engine Management
    const rulesTbody = document.getElementById("rulesTbody");
    if (rulesTbody) {
        const loadRules = async () => {
            try {
                const rules = await AdminApi.getAiRules();
                if (rules.length === 0) {
                    rulesTbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted">No rules generated yet. Run training to generate.</td></tr>';
                    return;
                }
                rulesTbody.innerHTML = rules.map(r => `
                    <tr>
                        <td>${escapeHtml(r.id)}</td>
                        <td class="fw-bold">${escapeHtml(r.antecedent)}</td>
                        <td><i class="bi bi-arrow-right text-muted"></i></td>
                        <td class="fw-bold">${escapeHtml(r.consequent)}</td>
                        <td><span class="badge bg-success">Lift: ${Number(r.lift || 0).toFixed(2)}</span></td>
                        <td>Conf: ${(Number(r.confidence || 0) * 100).toFixed(0)}%</td>
                    </tr>
                `).join('');
            } catch (err) {
                rulesTbody.innerHTML = `<tr><td colspan="6" class="text-danger">Error: ${escapeHtml(err.message)}</td></tr>`;
            }
        };

        await loadRules();

        const btnTrain = document.getElementById("btnRunTraining");
        const logBox = document.getElementById("trainingLog");
        if (btnTrain) {
            btnTrain.addEventListener('click', async () => {
                const orig = btnTrain.innerHTML;
                btnTrain.disabled = true;
                btnTrain.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Training...';
                logBox.classList.add("d-none");

                try {
                    const result = await AdminApi.runAiTraining();
                    logBox.textContent = result.log;
                    logBox.classList.remove("d-none", "alert-danger");
                    logBox.classList.add("alert-success");
                    await loadRules();
                } catch (err) {
                    logBox.textContent = err.message;
                    logBox.classList.remove("d-none", "alert-success");
                    logBox.classList.add("alert-danger");
                } finally {
                    btnTrain.disabled = false;
                    btnTrain.innerHTML = orig;
                }
            });
        }
    }
});

    // Password visibility toggle helper
    document.addEventListener('click', (e) => {
        const btn = e.target.closest('.btnTogglePassword');
        if (!btn) return;
        const targetSel = btn.getAttribute('data-target');
        const input = targetSel ? document.querySelector(targetSel) : null;
        if (!input) return;
        const isPassword = input.type === 'password';
        input.type = isPassword ? 'text' : 'password';
        const icon = btn.querySelector('i');
        if (icon) {
            icon.className = isPassword ? 'bi bi-eye-slash' : 'bi bi-eye';
        }
    });
